using System.Collections.Generic;
using UnityEngine;
using OpenEmpires;

// Bakes the world-space masks used by the map surface/water shaders and by
// decorative scatter. Everything here is derived from MapData, the seed and the
// generated bases; no gameplay state is modified.
public sealed class ValleyMapMasks
{
    public const int Resolution = 512;
    public const float DepthScale = 1.4f;

    public readonly MapData Map;
    public readonly int Width;
    public readonly int Height;
    public readonly float MapSize;
    public readonly float Cell;
    public readonly float HeightScale;
    public readonly float WaterY;
    public readonly float[] Path;
    public readonly float[] Forest;
    public readonly float[] Shore;
    public readonly float[] Cobble;
    public readonly float[] Contact;

    public static ValleyMapMasks Last { get; private set; }
    public Texture2D GroundMask { get; private set; }
    public Texture2D WaterDepth { get; private set; }
    public Texture2D ContactShade { get; private set; }

    int[,] waterDistance;

    ValleyMapMasks(MapData map, int seed, float heightScale, float waterY)
    {
        Map = map;
        Width = map.Width;
        Height = map.Height;
        MapSize = map.Width;
        Cell = MapSize / Resolution;
        HeightScale = heightScale;
        WaterY = waterY;
        if(map.IsFresno) return;
        int n = Resolution * Resolution;
        Path = new float[n];
        Forest = new float[n];
        Shore = new float[n];
        Cobble = new float[n];
        Contact = new float[n];
    }

    public static ValleyMapMasks Build(MapData map, Vector2Int[] bases, int seed, float heightScale, float waterY)
    {
        var masks = new ValleyMapMasks(map, seed, heightScale, waterY);
        if(map.IsFresno) return masks; // Terrain, river and AO come directly from the pilot.
        masks.BuildWaterDistance();
        masks.BuildPaths(bases, seed);
        masks.BuildFields(seed);
        masks.BuildContact(map);
        masks.BakeTextures();
        Last = masks;
        int waterTiles = 0;
        float minDepth = float.MaxValue, maxDepth = 0f, sumDepth = 0f;
        for (int z = 0; z < map.Height; z++)
            for (int x = 0; x < map.Width; x++)
            {
                if (map.Tiles[x, z] != TileType.Water) continue;
                float h = map.SampleHeight(x + 0.5f, z + 0.5f) * heightScale;
                float d = Mathf.Clamp01((waterY - h) / DepthScale);
                waterTiles++;
                minDepth = Mathf.Min(minDepth, d); maxDepth = Mathf.Max(maxDepth, d); sumDepth += d;
            }
        Debug.Log($"[ValleyMap] Masks ready 512², paths generated, water bodies={CountWaterTiles(map)} " +
                  $"depth[min={minDepth:F2} avg={(waterTiles > 0 ? sumDepth / waterTiles : 0):F2} max={maxDepth:F2}]");
        return masks;
    }

    public float Sample(float[] field, float worldX, float worldZ)
    {
        float fx = Mathf.Clamp(worldX / Cell - 0.5f, 0f, Resolution - 1f);
        float fz = Mathf.Clamp(worldZ / Cell - 0.5f, 0f, Resolution - 1f);
        int x0 = Mathf.FloorToInt(fx), z0 = Mathf.FloorToInt(fz);
        int x1 = Mathf.Min(x0 + 1, Resolution - 1), z1 = Mathf.Min(z0 + 1, Resolution - 1);
        float tx = fx - x0, tz = fz - z0;
        float a = Mathf.Lerp(field[z0 * Resolution + x0], field[z0 * Resolution + x1], tx);
        float b = Mathf.Lerp(field[z1 * Resolution + x0], field[z1 * Resolution + x1], tx);
        return Mathf.Lerp(a, b, tz);
    }

    public float PathAt(float x, float z) => Sample(Path, x, z);
    public float ForestAt(float x, float z) => Sample(Forest, x, z);
    public float ShoreAt(float x, float z) => Sample(Shore, x, z);
    public float ContactAt(float x, float z) => Sample(Contact, x, z);

    public float HeightAt(float x, float z) => Map.SampleHeight(x, z) * HeightScale;

    // ---------------------------------------------------------------- utilities
    static int CountWaterTiles(MapData map)
    {
        int count = 0;
        for (int z = 0; z < map.Height; z++)
            for (int x = 0; x < map.Width; x++)
                if (map.Tiles[x, z] == TileType.Water) count++;
        return count;
    }

    static float Bilinear(float[,] f, int w, int h, float x, float z)
    {
        float fx = Mathf.Clamp(x - 0.5f, 0f, w - 1f);
        float fz = Mathf.Clamp(z - 0.5f, 0f, h - 1f);
        int x0 = Mathf.FloorToInt(fx), z0 = Mathf.FloorToInt(fz);
        int x1 = Mathf.Min(x0 + 1, w - 1), z1 = Mathf.Min(z0 + 1, h - 1);
        float tx = fx - x0, tz = fz - z0;
        float a = Mathf.Lerp(f[x0, z0], f[x1, z0], tx);
        float b = Mathf.Lerp(f[x0, z1], f[x1, z1], tx);
        return Mathf.Lerp(a, b, tz);
    }

    static float Noise(float x, float z, int seed)
    {
        float ox = (seed & 0xffff) * 0.0173f + 37.1f;
        float oz = ((seed >> 16) & 0xffff) * 0.0139f + 91.7f;
        return Mathf.PerlinNoise(x * 0.13f + ox, z * 0.13f + oz);
    }

    // ---------------------------------------------------------------- water mask
    void BuildWaterDistance()
    {
        waterDistance = new int[Width, Height];
        var queue = new Queue<int>();
        const int far = 9999;
        for (int z = 0; z < Height; z++)
        {
            for (int x = 0; x < Width; x++)
            {
                bool water = Map.Tiles[x, z] == TileType.Water;
                waterDistance[x, z] = water ? 0 : far;
                if (water) queue.Enqueue(z * Width + x);
            }
        }
        // Eight-connected multi-source BFS. This is only a shoreline mask; the
        // shader and decoration use it to place wet ground, reeds and pebbles.
        while (queue.Count > 0)
        {
            int id = queue.Dequeue();
            int x = id % Width, z = id / Width;
            int d = waterDistance[x, z];
            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue;
                    int nx = x + dx, nz = z + dz;
                    if (nx < 0 || nx >= Width || nz < 0 || nz >= Height) continue;
                    if (waterDistance[nx, nz] <= d + 1) continue;
                    waterDistance[nx, nz] = d + 1;
                    queue.Enqueue(nz * Width + nx);
                }
            }
        }
    }

    public int WaterDistanceAt(float x, float z)
    {
        int tx = Mathf.Clamp(Mathf.FloorToInt(x), 0, Width - 1);
        int tz = Mathf.Clamp(Mathf.FloorToInt(z), 0, Height - 1);
        return waterDistance[tx, tz];
    }

    // ---------------------------------------------------------------- paths
    static bool FlowTile(MapData map, int x, int z)
    {
        if (!map.IsInBounds(x, z) || map.IsOutsideCircle(x, z)) return false;
        var t = map.Tiles[x, z];
        return t == TileType.Grass || t == TileType.Sand || t == TileType.Farm;
    }

    static Vector2Int NearestFlowTile(MapData map, int cx, int cz)
    {
        if (FlowTile(map, cx, cz)) return new Vector2Int(cx, cz);
        for (int r = 1; r <= 12; r++)
        {
            for (int dz = -r; dz <= r; dz++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Mathf.Abs(dx) != r && Mathf.Abs(dz) != r) continue;
                    int x = cx + dx, z = cz + dz;
                    if (FlowTile(map, x, z)) return new Vector2Int(x, z);
                }
            }
        }
        return new Vector2Int(cx, cz);
    }

    void BuildPaths(Vector2Int[] bases, int seed)
    {
        int w = Width, h = Height;
        int n = w * h;
        float[] extra = new float[n];
        for (int z = 0; z < h; z++)
        {
            for (int x = 0; x < w; x++)
            {
                int id = z * w + x;
                if (!FlowTile(Map, x, z))
                {
                    extra[id] = float.PositiveInfinity;
                    continue;
                }
                float forest = Map.ForestDensity[x, z];
                float slope = 0f;
                if (x > 0 && x < w - 1) slope = Mathf.Max(slope, Mathf.Abs(Map.Heights[x + 1, z] - Map.Heights[x - 1, z]));
                if (z > 0 && z < h - 1) slope = Mathf.Max(slope, Mathf.Abs(Map.Heights[x, z + 1] - Map.Heights[x, z - 1]));
                float cost = forest * 7f + Mathf.Max(0f, slope - 0.006f) * 220f;
                if (Map.Tiles[x, z] == TileType.Sand) cost += 0.35f;
                extra[id] = cost;
            }
        }
        int centerTileX = w / 2, centerTileZ = h / 2;
        var center = NearestFlowTile(Map, centerTileX, centerTileZ);
        var pathRng = new System.Random(seed ^ 0x51A7);
        for (int b = 0; b < bases.Length; b++)
        {
            int bx = bases[b].x + 2, bz = bases[b].y + 2;
            var start = NearestFlowTile(Map, bx, bz);
            var path = FindPath(start, center, extra, w, h);
            if (path != null && path.Count > 1)
            {
                float width = 0.92f + (float)pathRng.NextDouble() * 0.16f;
                StampRoad(path, width, 0.0f, 0.82f, 0.58f, (float)pathRng.NextDouble() * 20f);
            }
            // A worn apron around the future town centre. The building footprint
            // hides its middle, leaving a broken ring of paving around the base.
            float ringRadius = 4.15f;
            float ringWidth = 1.15f;
            float ringStrength = 0.96f;
            float ringCentreX = bases[b].x + 2f, ringCentreZ = bases[b].y + 2f;
            int pr = Mathf.CeilToInt((ringRadius + ringWidth) / Cell) + 2;
            int px0 = Mathf.FloorToInt(ringCentreX / Cell), pz0 = Mathf.FloorToInt(ringCentreZ / Cell);
            for (int pz = Mathf.Max(0, pz0 - pr); pz <= Mathf.Min(Resolution - 1, pz0 + pr); pz++)
            {
                for (int px = Mathf.Max(0, px0 - pr); px <= Mathf.Min(Resolution - 1, px0 + pr); px++)
                {
                    float wx = (px + 0.5f) * Cell, wz = (pz + 0.5f) * Cell;
                    float actual = ringRadius + (Noise(wx * 0.8f, wz * 0.8f, seed + b * 17) - 0.5f) * 0.55f;
                    float d = Mathf.Abs(Vector2.Distance(new Vector2(wx, wz), new Vector2(ringCentreX, ringCentreZ)) - actual);
                    float ring = 1f - Mathf.SmoothStep(0f, 1f, d / ringWidth);
                    if (ring <= 0.001f) continue;
                    int id = pz * Resolution + px;
                    float amount = ring * ringStrength;
                    if (amount > Path[id]) Path[id] = amount;
                    if (amount > Cobble[id]) Cobble[id] = amount;
                }
            }
        }
        // Trim any accidental spill onto water, cliff, rock or building tiles.
        for (int pz = 0; pz < Resolution; pz++)
        {
            for (int px = 0; px < Resolution; px++)
            {
                float wx = (px + 0.5f) * Cell, wz = (pz + 0.5f) * Cell;
                int tx = Mathf.FloorToInt(wx), tz = Mathf.FloorToInt(wz);
                if (!FlowTile(Map, tx, tz))
                {
                    int id = pz * Resolution + px;
                    Path[id] = 0f;
                    Cobble[id] = 0f;
                }
            }
        }
    }

    void StampRoad(List<Vector2Int> path, float radius, float lateral, float mainStrength, float cobbleStrength, float noiseSeed)
    {
        var pts = new List<Vector2>(path.Count);
        for (int i = 0; i < path.Count; i++)
            pts.Add(new Vector2(path[i].x + 0.5f, path[i].y + 0.5f));
        // Chaikin corner cutting keeps the curve inside the original tile polygon,
        // so a path never cuts across a water or rock corner.
        for (int it = 0; it < 2; it++)
        {
            var next = new List<Vector2>(pts.Count * 2);
            next.Add(pts[0]);
            for (int i = 0; i < pts.Count - 1; i++)
            {
                next.Add(Vector2.Lerp(pts[i], pts[i + 1], 0.25f));
                next.Add(Vector2.Lerp(pts[i], pts[i + 1], 0.75f));
            }
            next.Add(pts[pts.Count - 1]);
            pts = next;
        }
        for (int i = 0; i < pts.Count - 1; i++)
        {
            Vector2 a = pts[i], b = pts[i + 1];
            float len = Vector2.Distance(a, b);
            int steps = Mathf.Max(1, Mathf.CeilToInt(len / Cell));
            Vector2 dir = len > 0.0001f ? (b - a) / len : Vector2.up;
            Vector2 side = new Vector2(-dir.y, dir.x);
            for (int k = 0; k < steps; k++)
            {
                float t = (k + 0.5f) / steps;
                Vector2 p = Vector2.Lerp(a, b, t);
                if (lateral > 0f)
                    p += side * ((Mathf.PerlinNoise(p.x * 0.19f + noiseSeed, p.y * 0.23f + 11f) - 0.5f) * lateral);
                float rr = radius * (0.88f + 0.26f * Mathf.PerlinNoise(p.x * 0.35f + 4.1f, p.y * 0.31f + noiseSeed));
                StampDisc(p.x, p.y, rr, mainStrength, cobbleStrength);
            }
        }
    }

    void StampDisc(float x, float z, float radius, float strength, float cobbleStrength)
    {
        int px0 = Mathf.FloorToInt((x - radius) / Cell), px1 = Mathf.CeilToInt((x + radius) / Cell);
        int pz0 = Mathf.FloorToInt((z - radius) / Cell), pz1 = Mathf.CeilToInt((z + radius) / Cell);
        for (int pz = Mathf.Max(0, pz0); pz <= Mathf.Min(Resolution - 1, pz1); pz++)
        {
            for (int px = Mathf.Max(0, px0); px <= Mathf.Min(Resolution - 1, px1); px++)
            {
                float wx = (px + 0.5f) * Cell, wz = (pz + 0.5f) * Cell;
                float d = Mathf.Sqrt((wx - x) * (wx - x) + (wz - z) * (wz - z));
                if (d >= radius) continue;
                float f = 1f - d / radius;
                f = f * f * (3f - 2f * f);
                int id = pz * Resolution + px;
                if (f * strength > Path[id]) Path[id] = f * strength;
                if (cobbleStrength > 0f && f * cobbleStrength > Cobble[id]) Cobble[id] = f * cobbleStrength;
            }
        }
    }

    // A* on the tile grid. The road is visual only, but routing it around water,
    // cliffs, rocks and resource footprints keeps it plausible and avoids
    // painting a trail up a mountain face.
    List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal, float[] extra, int w, int h)
    {
        if (start == goal) return new List<Vector2Int> { start };
        int n = w * h;
        float[] g = new float[n];
        int[] came = new int[n];
        bool[] closed = new bool[n];
        for (int i = 0; i < n; i++) { g[i] = float.PositiveInfinity; came[i] = -1; }
        var heap = new MinHeap();
        int startId = start.y * w + start.x;
        int goalId = goal.y * w + goal.x;
        g[startId] = 0f;
        heap.Push(Heuristic(start.x, start.y, goal.x, goal.y), startId);
        int[] dxs = { 1, -1, 0, 0, 1, -1, 1, -1 };
        int[] dzs = { 0, 0, 1, -1, 1, 1, -1, -1 };
        while (heap.Count > 0)
        {
            heap.Pop(out float f, out int id);
            if (closed[id]) continue;
            closed[id] = true;
            if (id == goalId) break;
            int x = id % w, z = id / w;
            for (int k = 0; k < 8; k++)
            {
                int nx = x + dxs[k], nz = z + dzs[k];
                if (nx < 0 || nx >= w || nz < 0 || nz >= h) continue;
                int nid = nz * w + nx;
                if (closed[nid] || float.IsPositiveInfinity(extra[nid])) continue;
                if (k >= 4 && (float.IsPositiveInfinity(extra[z * w + nx]) || float.IsPositiveInfinity(extra[nz * w + x]))) continue;
                float step = (k >= 4 ? 1.41421356f : 1f) + extra[nid] + extra[id] * 0.20f;
                float nd = g[id] + step;
                if (nd >= g[nid]) continue;
                g[nid] = nd;
                came[nid] = id;
                heap.Push(nd + Heuristic(nx, nz, goal.x, goal.y), nid);
            }
        }
        if (came[goalId] < 0) return null;
        var rev = new List<Vector2Int>();
        int cur = goalId;
        while (cur >= 0)
        {
            rev.Add(new Vector2Int(cur % w, cur / w));
            if (cur == startId) break;
            cur = came[cur];
        }
        rev.Reverse();
        return rev;
    }

    static float Heuristic(int x, int z, int gx, int gz)
    {
        int dx = Mathf.Abs(x - gx), dz = Mathf.Abs(z - gz);
        int min = Mathf.Min(dx, dz), max = Mathf.Max(dx, dz);
        return max + (1.41421356f - 1f) * min;
    }

    // ---------------------------------------------------------------- fields + textures
    void BuildFields(int seed)
    {
        for (int pz = 0; pz < Resolution; pz++)
        {
            float wz = (pz + 0.5f) * Cell;
            int tz = Mathf.Clamp(Mathf.FloorToInt(wz), 0, Height - 1);
            for (int px = 0; px < Resolution; px++)
            {
                float wx = (px + 0.5f) * Cell;
                int tx = Mathf.Clamp(Mathf.FloorToInt(wx), 0, Width - 1);
                int id = pz * Resolution + px;
                var tile = Map.Tiles[tx, tz];
                float forest = Bilinear(Map.ForestDensity, Width, Height, wx, wz);
                float n = Noise(wx, wz, seed);
                if (tile == TileType.Water || tile == TileType.Rock || tile == TileType.Cliff ||
                    tile == TileType.Building || tile == TileType.BuildingTemplate)
                    forest = 0f;
                Forest[id] = Mathf.Clamp01(forest);
                float dist = WaterDistanceAt(wx, wz);
                float wet = Mathf.Clamp01(1f - Mathf.SmoothStep(0.15f, 3.2f, dist + (n - 0.5f) * 0.9f));
                float shore;
                if (tile == TileType.Water) shore = 1f;
                else if (tile == TileType.Rock || tile == TileType.Cliff) shore = 1f;
                else if (tile == TileType.Sand) shore = Mathf.Clamp01(0.42f + wet * 0.58f + (n - 0.5f) * 0.12f);
                else shore = Mathf.Clamp01(wet * 0.68f + (n - 0.5f) * 0.08f);
                Shore[id] = shore;
            }
        }
        // Ground path alpha is the same as path strength except that the stone
        // apron around bases is allowed to be more strongly paved.
        for (int i = 0; i < Cobble.Length; i++)
            Cobble[i] = Mathf.Clamp01(Cobble[i]);
    }

    void BuildContact(MapData map)
    {
        // Dense tree blobs under every wood resource node. Real-time tree shadows
        // are optional by profile, so this baked contact shade is what keeps
        // woodland floors from looking like flat grass.
        foreach (var node in map.GetAllResourceNodes())
        {
            if (node.Type != ResourceType.Wood) continue;
            Vector3 p = node.Position.ToVector3();
            float r = 1.05f + 0.22f * Mathf.PerlinNoise(p.x * 0.31f, p.z * 0.27f);
            AddBlob(p.x, p.z, r, 0.54f + 0.2f * Mathf.PerlinNoise(p.z * 0.17f, p.x * 0.19f));
        }
    }

    void AddBlob(float x, float z, float radius, float strength)
    {
        int px0 = Mathf.FloorToInt((x - radius) / Cell), px1 = Mathf.CeilToInt((x + radius) / Cell);
        int pz0 = Mathf.FloorToInt((z - radius) / Cell), pz1 = Mathf.CeilToInt((z + radius) / Cell);
        for (int pz = Mathf.Max(0, pz0); pz <= Mathf.Min(Resolution - 1, pz1); pz++)
        {
            for (int px = Mathf.Max(0, px0); px <= Mathf.Min(Resolution - 1, px1); px++)
            {
                float wx = (px + 0.5f) * Cell, wz = (pz + 0.5f) * Cell;
                float d = Mathf.Sqrt((wx - x) * (wx - x) + (wz - z) * (wz - z)) / radius;
                if (d >= 1f) continue;
                float f = 1f - d;
                float v = f * f * (3f - 2f * f) * strength;
                int id = pz * Resolution + px;
                if (v > Contact[id]) Contact[id] = v;
            }
        }
    }

    void BakeTextures()
    {
        var ground = new Color32[Resolution * Resolution];
        var depth = new Color32[Resolution * Resolution];
        var contact = new Color32[Resolution * Resolution];
        for (int pz = 0; pz < Resolution; pz++)
        {
            float wz = (pz + 0.5f) * Cell;
            for (int px = 0; px < Resolution; px++)
            {
                float wx = (px + 0.5f) * Cell;
                int id = pz * Resolution + px;
                ground[id] = new Color32(
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(Path[id]) * 255f),
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(Forest[id]) * 255f),
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(Shore[id]) * 255f),
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(Cobble[id]) * 255f));
                float worldY = Map.SampleHeight(wx, wz) * HeightScale;
                float d = Mathf.Clamp01((WaterY - worldY) / DepthScale);
                byte dv = (byte)Mathf.RoundToInt(d * 255f);
                depth[id] = new Color32(dv, 0, 0, 255);
                byte cv = (byte)Mathf.RoundToInt(Mathf.Clamp01(Contact[id]) * 255f);
                contact[id] = new Color32(cv, 0, 0, 255);
            }
        }
        GroundMask = MakeTexture("ValleyGroundMask", ground);
        WaterDepth = MakeTexture("ValleyWaterDepth", depth);
        ContactShade = MakeTexture("ValleyContactShade", contact);
    }

    static Texture2D MakeTexture(string name, Color32[] pixels)
    {
        var tex = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false, true)
        {
            name = name,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            anisoLevel = 2,
        };
        tex.SetPixels32(pixels);
        tex.Apply(false, false);
        return tex;
    }

    sealed class MinHeap
    {
        readonly List<float> f = new List<float>();
        readonly List<int> id = new List<int>();
        public int Count => f.Count;
        public void Push(float score, int value)
        {
            f.Add(score); id.Add(value);
            int i = f.Count - 1;
            while (i > 0)
            {
                int p = (i - 1) >> 1;
                if (f[p] <= f[i]) break;
                (f[i], f[p]) = (f[p], f[i]);
                (id[i], id[p]) = (id[p], id[i]);
                i = p;
            }
        }
        public void Pop(out float score, out int value)
        {
            score = f[0]; value = id[0];
            int last = f.Count - 1;
            f[0] = f[last]; id[0] = id[last];
            f.RemoveAt(last); id.RemoveAt(last);
            int i = 0;
            while (true)
            {
                int l = i * 2 + 1, r = l + 1, best = i;
                if (l < f.Count && f[l] < f[best]) best = l;
                if (r < f.Count && f[r] < f[best]) best = r;
                if (best == i) break;
                (f[i], f[best]) = (f[best], f[i]);
                (id[i], id[best]) = (id[best], id[i]);
                i = best;
            }
        }
    }
}
