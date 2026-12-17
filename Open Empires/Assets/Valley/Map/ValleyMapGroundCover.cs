using System.Collections.Generic;
using UnityEngine;
using OpenEmpires;

// Procedural, non-interactive ground cover for the real map. Everything is
// batched into a handful of meshes and registered as fog-of-war materials. No
// colliders or tile writes are created, so pathfinding, placement and selection
// are unaffected.
public static class ValleyMapGroundCover
{
    const float HeightScale = 8f;
    static Vector3 Up => Vector3.up;
    static Vector3 Radial(float a) => new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));

    static bool NearWater(ValleyMapMasks masks, float x, float z, float maxDistance)
    {
        return masks.WaterDistanceAt(x, z) <= maxDistance;
    }

    static bool Plantable(MapData map, ValleyMapMasks masks, float x, float z, float pathLimit)
    {
        if (x < 1f || z < 1f || x > map.Width - 1f || z > map.Height - 1f) return false;
        int tx = Mathf.FloorToInt(x), tz = Mathf.FloorToInt(z);
        if (map.IsOutsideCircle(tx, tz)) return false;
        var t = map.Tiles[tx, tz];
        if (t != TileType.Grass && t != TileType.Sand) return false;
        if (masks.PathAt(x, z) > pathLimit) return false;
        return true;
    }

    static float NearestBaseDistance(Vector2[] bases, float x, float z)
    {
        float best = float.MaxValue;
        for (int i = 0; i < bases.Length; i++)
        {
            float dx = x - bases[i].x, dz = z - bases[i].y;
            float d = dx * dx + dz * dz;
            if (d < best) best = d;
        }
        return Mathf.Sqrt(best);
    }

    public static void Build(ValleyMapArtCatalog art, ValleyMapProfileSettings profile, MapData map,
        ValleyMapMasks masks, Vector2Int[] basePositions, float waterY, int seed, Transform parent)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var rng = new System.Random(seed ^ 0x2F6E2B1);
        var bases = new Vector2[basePositions.Length];
        for (int i = 0; i < bases.Length; i++) bases[i] = new Vector2(basePositions[i].x + 2f, basePositions[i].y + 2f);

        var grass = new ValleyBatch();
        var sward = new ValleyBatch();
        var flowers = new ValleyBatch();
        var ferns = new ValleyBatch();
        var shrubs = new ValleyBatch();
        var reeds = new ValleyBatch();
        var pads = new ValleyBatch();
        var snags = new ValleyBatch();
        var caps = new ValleyBatch();
        int grassCount = 0, swardCount = 0, flowerCount = 0, fernCount = 0, shrubCount = 0, reedCount = 0, padCount = 0, dryCount = 0, logCount = 0, stumpCount = 0;

        // ------------------------------------------------------------ grass (base meadows + wild)
        float baseRadius = profile.BaseMeadowRadius;
        int baseGrassAttempts = Mathf.RoundToInt(Mathf.PI * baseRadius * baseRadius * 0.72f * profile.GrassDensity);
        for (int b = 0; b < bases.Length; b++)
        {
            for (int i = 0; i < baseGrassAttempts; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Sqrt((float)rng.NextDouble()) * baseRadius;
                float x = bases[b].x + Mathf.Cos(a) * r, z = bases[b].y + Mathf.Sin(a) * r;
                if ((x - bases[b].x) * (x - bases[b].x) + (z - bases[b].y) * (z - bases[b].y) < 9f) continue;
                if (!Plantable(map, masks, x, z, 0.40f)) continue;
                if (NearestBaseDistance(bases, x, z) < r - 0.75f) continue;
                int cards = profile.Profile == ValleyMapProfile.High ? 3 : 2;
                AddGrass(grass, map, x, z, cards, 1.15f, rng);
                grassCount++;
            }
        }
        int wildGrassAttempts = Mathf.RoundToInt(map.Width * map.Height * 0.115f * profile.GrassDensity);
        for (int i = 0; i < wildGrassAttempts; i++)
        {
            float x = 1f + (float)rng.NextDouble() * (map.Width - 2f);
            float z = 1f + (float)rng.NextDouble() * (map.Height - 2f);
            if (NearestBaseDistance(bases, x, z) < baseRadius) continue;
            if (!Plantable(map, masks, x, z, 0.40f)) continue;
            float forest = masks.ForestAt(x, z);
            if (forest > 0.55f && (float)rng.NextDouble() < Mathf.Clamp01((forest - 0.55f) * 1.6f)) continue;
            int cards = profile.Profile == ValleyMapProfile.Low ? 1 : 2;
            AddGrass(grass, map, x, z, cards, 0.90f, rng);
            grassCount++;
        }

        // Blade geometry fills the immediate view around every starting base.
        // This mirrors the laboratory sward while remaining one batched draw.
        int swardAttempts = Mathf.RoundToInt(Mathf.PI * 14f * 14f * 1.75f * profile.GrassDensity);
        bool bowBlades = profile.Profile != ValleyMapProfile.Low;
        for (int b = 0; b < bases.Length; b++)
        {
            for (int i = 0; i < swardAttempts; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Sqrt((float)rng.NextDouble()) * 14f;
                float x = bases[b].x + Mathf.Cos(a) * r, z = bases[b].y + Mathf.Sin(a) * r;
                if (r < 2.8f) continue;
                if (!Plantable(map, masks, x, z, 0.42f)) continue;
                AddSward(sward, map, x, z, bowBlades, rng);
                swardCount++;
            }
        }

        // ------------------------------------------------------------ wildflowers
        int baseFlowerAttempts = Mathf.RoundToInt(Mathf.PI * baseRadius * baseRadius * 0.20f * profile.FlowerDensity);
        for (int b = 0; b < bases.Length; b++)
        {
            for (int i = 0; i < baseFlowerAttempts; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Sqrt((float)rng.NextDouble()) * baseRadius;
                float x = bases[b].x + Mathf.Cos(a) * r, z = bases[b].y + Mathf.Sin(a) * r;
                if (!Plantable(map, masks, x, z, 0.45f)) continue;
                if (masks.ForestAt(x, z) > 0.75f) continue;
                AddFlower(flowers, map, x, z, rng);
                flowerCount++;
            }
        }
        int wildFlowerAttempts = Mathf.RoundToInt(map.Width * map.Height * 0.022f * profile.FlowerDensity);
        for (int i = 0; i < wildFlowerAttempts; i++)
        {
            float x = 1f + (float)rng.NextDouble() * (map.Width - 2f);
            float z = 1f + (float)rng.NextDouble() * (map.Height - 2f);
            if (NearestBaseDistance(bases, x, z) < baseRadius * 0.8f) continue;
            if (!Plantable(map, masks, x, z, 0.45f)) continue;
            if (masks.ForestAt(x, z) > 0.72f) continue;
            AddFlower(flowers, map, x, z, rng);
            flowerCount++;
        }

        // ------------------------------------------------------------ ferns and shrubs at forest edges
        int fernAttempts = Mathf.RoundToInt(map.Width * map.Height * 0.060f * profile.FernDensity);
        for (int i = 0; i < fernAttempts; i++)
        {
            float x = 1f + (float)rng.NextDouble() * (map.Width - 2f);
            float z = 1f + (float)rng.NextDouble() * (map.Height - 2f);
            float forest = masks.ForestAt(x, z);
            if (forest < 0.18f || forest > 0.88f) continue;
            if (!Plantable(map, masks, x, z, 0.36f)) continue;
            if (NearestWater(masks, x, z, 1.2f)) continue;
            AddFern(ferns, map, x, z, rng);
            fernCount++;
        }
        int shrubAttempts = Mathf.RoundToInt(map.Width * map.Height * 0.030f * profile.ShrubDensity);
        for (int i = 0; i < shrubAttempts; i++)
        {
            float x = 1f + (float)rng.NextDouble() * (map.Width - 2f);
            float z = 1f + (float)rng.NextDouble() * (map.Height - 2f);
            float forest = masks.ForestAt(x, z);
            if (forest < 0.22f || forest > 0.84f) continue;
            if (!Plantable(map, masks, x, z, 0.35f)) continue;
            AddShrub(shrubs, map, x, z, rng);
            shrubCount++;
        }

        // Undergrowth around actual wood resources. This gives each forest patch
        // shade-tolerant ferns and small shrubs without changing the harvest nodes.
        foreach (var node in map.GetAllResourceNodes())
        {
            if (node.Type != ResourceType.Wood) continue;
            Vector3 np = node.Position.ToVector3();
            if (rng.NextDouble() < 0.46)
            {
                int tries = rng.Next(1, 3);
                for (int q = 0; q < tries; q++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    float r = Mathf.Lerp(1.05f, 2.05f, (float)rng.NextDouble());
                    float x = np.x + Mathf.Cos(a) * r, z = np.z + Mathf.Sin(a) * r;
                    if (!Plantable(map, masks, x, z, 0.40f)) continue;
                    if (NearestWater(masks, x, z, 1.0f)) continue;
                    AddFern(ferns, map, x, z, rng);
                    fernCount++;
                }
            }
            if (rng.NextDouble() < 0.18)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Lerp(1.15f, 2.2f, (float)rng.NextDouble());
                float x = np.x + Mathf.Cos(a) * r, z = np.z + Mathf.Sin(a) * r;
                if (Plantable(map, masks, x, z, 0.38f))
                {
                    AddShrub(shrubs, map, x, z, rng);
                    shrubCount++;
                }
            }
        }

        // ------------------------------------------------------------ riparian reeds and lily pads
        // Shore-targeted reeds. Random points over the whole map almost never
        // land in the narrow littoral band, so walk the actual bank tiles and
        // grow clusters toward their nearest water neighbour.
        for (int tz = 0; tz < map.Height; tz++)
        {
            for (int tx = 0; tx < map.Width; tx++)
            {
                var tile = map.Tiles[tx, tz];
                if (tile != TileType.Grass && tile != TileType.Sand) continue;
                if (map.IsOutsideCircle(tx, tz)) continue;
                int wdx = 0, wdz = 0;
                bool waterNear = false;
                for (int dz = -1; dz <= 1 && !waterNear; dz++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int nx = tx + dx, nz = tz + dz;
                        if (!map.IsInBounds(nx, nz)) continue;
                        if (map.Tiles[nx, nz] == TileType.Water) { wdx = dx; wdz = dz; waterNear = true; break; }
                    }
                }
                if (!waterNear) continue;
                if ((float)rng.NextDouble() > 0.44f * profile.ReedDensity) continue;
                int clusters = (float)rng.NextDouble() < 0.32f ? 2 : 1;
                for (int c = 0; c < clusters; c++)
                {
                    float x = tx + 0.5f + wdx * 0.31f + ((float)rng.NextDouble() - 0.5f) * 0.55f;
                    float z = tz + 0.5f + wdz * 0.31f + ((float)rng.NextDouble() - 0.5f) * 0.55f;
                    if (!Plantable(map, masks, x, z, 0.45f)) continue;
                    int cards = profile.Profile == ValleyMapProfile.Low ? 2 : 3;
                    for (int k = 0; k < cards; k++)
                    {
                        float a = k * Mathf.PI / cards + (float)rng.NextDouble() * 0.5f;
                        Vector3 dir = Radial(a);
                        float hh = Mathf.Lerp(0.62f, 1.38f, (float)rng.NextDouble());
                        Vector3 p = Point(map, x + Mathf.Cos(a) * 0.12f, z + Mathf.Sin(a) * 0.12f) - Up * 0.03f;
                        Vector3 side = Vector3.Cross(Up, dir).normalized * hh * 0.22f;
                        Vector3 rise = (Up * Mathf.Lerp(0.75f, 0.98f, (float)rng.NextDouble()) + dir * 0.28f) * hh;
                        Color rc = ValleyTreeFactory.Tint(k % 2 == 0 ? "87943c" : "a39945") * Mathf.Lerp(0.86f, 1.06f, (float)rng.NextDouble());
                        reeds.Card(p, side, rise, rc);
                    }
                    reedCount++;
                }
            }
        }
        for (int tz = 0; tz < map.Height; tz++)
        {
            for (int tx = 0; tx < map.Width; tx++)
            {
                if (map.Tiles[tx, tz] != TileType.Water) continue;
                if ((float)rng.NextDouble() > 0.10f * profile.ReedDensity) continue;
                bool shore = false;
                for (int dz = -1; dz <= 1 && !shore; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = tx + dx, nz = tz + dz;
                        if (!map.IsInBounds(nx, nz)) continue;
                        if (map.Tiles[nx, nz] != TileType.Water) { shore = true; break; }
                    }
                if (!shore) continue;
                int padsHere = rng.Next(2, 6);
                for (int j = 0; j < padsHere; j++)
                {
                    float x = tx + 0.15f + (float)rng.NextDouble() * 0.7f;
                    float z = tz + 0.15f + (float)rng.NextDouble() * 0.7f;
                    if (map.Tiles[Mathf.FloorToInt(x), Mathf.FloorToInt(z)] != TileType.Water) continue;
                    float y = waterY;
                    float rr = Mathf.Lerp(0.08f, 0.24f, (float)rng.NextDouble());
                    Vector3 p = new Vector3(x, y + 0.012f, z);
                    Color c = ValleyTreeFactory.Tint(j % 2 == 0 ? "6f8b39" : "90a348") * Mathf.Lerp(0.85f, 1.1f, (float)rng.NextDouble());
                    pads.Limb(p, p + Up * 0.010f, rr, rr * 0.95f, c, 10, 0.28f);
                    padCount++;
                    if (j == 0 && (float)rng.NextDouble() < 0.35f)
                        AddWaterBlossom(flowers, p + Up * 0.04f, rng);
                }
            }
        }

        // ------------------------------------------------------------ dry trees, fallen logs and stumps
        int baseWoodAttempts = 16;
        for (int b = 0; b < bases.Length; b++)
        {
            for (int i = 0; i < baseWoodAttempts; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                // Keep the buildable starting clearing free of large deadwood;
                // place it in the transitional ring just outside the base.
                float r = 17f + Mathf.Sqrt((float)rng.NextDouble()) * 13f;
                float x = bases[b].x + Mathf.Cos(a) * r, z = bases[b].y + Mathf.Sin(a) * r;
                if (!Plantable(map, masks, x, z, 0.55f)) continue;
                int kindRoll = (int)(rng.NextDouble() * 3f);
                Vector3 p = Point(map, x, z);
                AddWoodDebris(kindRoll == 0 ? 0 : kindRoll == 1 ? 1 : 2, snags, caps, map, x, z, p, rng);
                if (kindRoll == 0) dryCount++; else if (kindRoll == 1) logCount++; else stumpCount++;
            }
        }
        int wildWoodAttempts = 64;
        for (int i = 0; i < wildWoodAttempts; i++)
        {
            float x = 1f + (float)rng.NextDouble() * (map.Width - 2f);
            float z = 1f + (float)rng.NextDouble() * (map.Height - 2f);
            if (NearestBaseDistance(bases, x, z) < baseRadius * 0.8f) continue;
            if (!Plantable(map, masks, x, z, 0.5f)) continue;
            float forest = masks.ForestAt(x, z);
            if (forest < 0.22f || forest > 0.85f) continue;
            int kindRoll = (int)(rng.NextDouble() * 3f);
            Vector3 p = Point(map, x, z);
            AddWoodDebris(kindRoll == 0 ? 0 : kindRoll == 1 ? 1 : 2, snags, caps, map, x, z, p, rng);
            if (kindRoll == 0) dryCount++; else if (kindRoll == 1) logCount++; else stumpCount++;
        }

        // ------------------------------------------------------------ bake one mesh per material family
        AddBatch(parent, "ValleyGrass", grass, art.Sedge, false);
        AddBatch(parent, "ValleySward", sward, art.Blade, false);
        AddBatch(parent, "ValleyFlowers", flowers, art.Blade, false);
        AddBatch(parent, "ValleyFerns", ferns, art.Fern, false);
        AddBatch(parent, "ValleyShrubs", shrubs, art.LeafBroadleaf, false);
        AddBatch(parent, "ValleyReeds", reeds, art.Sedge, false);
        AddBatch(parent, "ValleyLilies", pads, art.Ore, false);
        AddBatch(parent, "ValleySnags", snags, art.Bark, true);
        AddBatch(parent, "ValleyCaps", caps, art.Litter, false);

        sw.Stop();
        Debug.Log($"[ValleyMap] Ground cover grass={grassCount} sward={swardCount} flowers={flowerCount} ferns={fernCount} shrubs={shrubCount} " +
                  $"reeds={reedCount} pads={padCount} dryTrees={dryCount} logs={logCount} stumps={stumpCount} time={sw.ElapsedMilliseconds}ms");
    }

    static bool NearestWater(ValleyMapMasks masks, float x, float z, float maxDistance)
    {
        return masks.WaterDistanceAt(x, z) <= maxDistance;
    }

    static Vector3 Point(MapData map, float x, float z)
    {
        return new Vector3(x, map.SampleHeight(x, z) * HeightScale, z);
    }

    static void AddGrass(ValleyBatch batch, MapData map, float x, float z, int cards, float scale, System.Random rng)
    {
        float yaw = (float)rng.NextDouble() * Mathf.PI * 2f;
        float h = Mathf.Lerp(0.34f, 0.66f, (float)rng.NextDouble()) * scale;
        float w = Mathf.Lerp(0.38f, 0.64f, (float)rng.NextDouble()) * scale;
        Vector3 p = Point(map, x, z) - Up * 0.035f;
        string[] palette = { "7fae45", "92bd53", "a4c65c", "b6c260", "6f9b3e", "c2b566" };
        Color color = ValleyTreeFactory.Tint(palette[rng.Next(palette.Length)]) * Mathf.Lerp(0.90f, 1.12f, (float)rng.NextDouble());
        for (int k = 0; k < cards; k++)
        {
            float a = yaw + k * Mathf.PI / cards;
            Vector3 dir = Radial(a);
            Vector3 side = Vector3.Cross(Up, dir).normalized * (w * Mathf.Lerp(0.34f, 0.47f, (float)rng.NextDouble()));
            Vector3 rise = (Up * Mathf.Lerp(0.72f, 0.94f, (float)rng.NextDouble()) + dir * 0.22f) * h;
            batch.Card(p + dir * 0.04f, side, rise, color * Mathf.Lerp(0.88f, 1.1f, (float)rng.NextDouble()));
        }
    }

    static void AddFlower(ValleyBatch batch, MapData map, float x, float z, System.Random rng)
    {
        float h = Mathf.Lerp(0.18f, 0.42f, (float)rng.NextDouble());
        Vector3 basePos = Point(map, x, z) - Up * 0.015f;
        Vector3 top = basePos + Up * h + Radial((float)rng.NextDouble() * 6.28f) * 0.03f;
        Color stem = ValleyTreeFactory.Tint("5f7e35");
        batch.Blade(basePos, top, Vector3.right * 0.010f, stem);
        Color petal = rng.Next(6) switch
        {
            0 => ValleyTreeFactory.Tint("fff4d0"),
            1 => ValleyTreeFactory.Tint("ffc24a"),
            2 => ValleyTreeFactory.Tint("ff7f3c"),
            3 => ValleyTreeFactory.Tint("b889e2"),
            4 => ValleyTreeFactory.Tint("f3dd6a"),
            _ => ValleyTreeFactory.Tint("f8f2e7"),
        };
        petal *= 1.36f;
        float size = Mathf.Lerp(0.065f, 0.12f, (float)rng.NextDouble());
        float yaw = (float)rng.NextDouble() * 6.28f;
        for (int k = 0; k < 5; k++)
        {
            float a = yaw + k * 1.2566f;
            Vector3 dir = Radial(a);
            Vector3 petalTip = top + dir * size + Up * size * 0.35f;
            batch.Blade(top, petalTip, Vector3.Cross(Up, dir).normalized * size * 0.46f, petal);
        }
    }

    static void AddWaterBlossom(ValleyBatch batch, Vector3 top, System.Random rng)
    {
        Color petal = ValleyTreeFactory.Tint(rng.Next(2) == 0 ? "f4a8c6" : "f7edf0") * 1.15f;
        float yaw = (float)rng.NextDouble() * 6.28f;
        for (int k = 0; k < 6; k++)
        {
            Vector3 dir = Radial(yaw + k * 1.047f);
            Vector3 tip = top + dir * 0.10f + Up * 0.08f;
            batch.Blade(top + Up * 0.02f, tip, Vector3.Cross(Up, dir).normalized * 0.045f, petal);
        }
    }

    static void AddFern(ValleyBatch batch, MapData map, float x, float z, System.Random rng)
    {
        Vector3 basePos = Point(map, x, z) - Up * 0.025f;
        int cards = rng.Next(5, 8);
        for (int k = 0; k < cards; k++)
        {
            float a = k * (6.283f / cards) + (float)rng.NextDouble() * 0.35f;
            Vector3 dir = Radial(a);
            float length = Mathf.Lerp(0.42f, 0.88f, (float)rng.NextDouble());
            Vector3 rise = (Up * 0.70f + dir * 0.73f).normalized * length;
            Vector3 side = Vector3.Cross(Up, dir).normalized * length * Mathf.Lerp(0.14f, 0.22f, (float)rng.NextDouble());
            Color c = ValleyTreeFactory.Tint(k % 3 == 0 ? "6b9540" : "7aa247") * Mathf.Lerp(0.82f, 1.08f, (float)rng.NextDouble());
            batch.Card(basePos + dir * 0.04f, side, rise, c);
        }
    }

    static void AddShrub(ValleyBatch batch, MapData map, float x, float z, System.Random rng)
    {
        Vector3 basePos = Point(map, x, z) - Up * 0.04f;
        int cards = rng.Next(4, 7);
        for (int k = 0; k < cards; k++)
        {
            float a = k * 2.4f + (float)rng.NextDouble() * 0.5f;
            Vector3 dir = Radial(a);
            float size = Mathf.Lerp(0.55f, 1.12f, (float)rng.NextDouble());
            Vector3 rise = (Up * 0.86f + dir * 0.42f).normalized * size;
            Vector3 side = Vector3.Cross(Up, dir).normalized * size * Mathf.Lerp(0.34f, 0.52f, (float)rng.NextDouble());
            Color c = ValleyTreeFactory.Tint(k % 2 == 0 ? "6f9a42" : "82aa4c") * Mathf.Lerp(0.82f, 1.06f, (float)rng.NextDouble());
            batch.Card(basePos + dir * 0.08f, side, rise, c);
        }
    }

    static void AddWoodDebris(int kind, ValleyBatch snags, ValleyBatch caps, MapData map, float x, float z, Vector3 p, System.Random rng)
    {
        Color wood = ValleyTreeFactory.Tint(kind == 0 ? "b6a089" : "bb9167") * Mathf.Lerp(0.82f, 1.05f, (float)rng.NextDouble());
        Color cut = ValleyTreeFactory.Tint("c8a97e");
        if (kind == 0)
        {
            float h = Mathf.Lerp(2.5f, 4.2f, (float)rng.NextDouble());
            DryTree(snags, p, h, wood, rng);
        }
        else if (kind == 1)
        {
            float a = (float)rng.NextDouble() * 6.28f;
            float len = Mathf.Lerp(1.3f, 2.8f, (float)rng.NextDouble());
            float r = Mathf.Lerp(0.12f, 0.24f, (float)rng.NextDouble());
            Vector3 dir = Radial(a);
            Vector3 mid = Point(map, x, z) + Up * r * 0.8f;
            Vector3 aEnd = mid - dir * len * 0.5f;
            Vector3 bEnd = mid + dir * len * 0.5f;
            aEnd.y = map.SampleHeight(aEnd.x, aEnd.z) * HeightScale + r * 0.65f;
            bEnd.y = map.SampleHeight(bEnd.x, bEnd.z) * HeightScale + r * 0.65f;
            snags.Limb(aEnd, bEnd, r, r * 0.78f, wood, 9, 0.17f);
            snags.Limb(bEnd, bEnd + dir * 0.21f, r * 0.72f, r * 0.58f, wood * 0.9f, 8, 0.2f);
            caps.Limb(bEnd + dir * 0.21f, bEnd + dir * 0.213f, r * 0.57f, r * 0.55f, cut, 9, 0.2f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 q = Vector3.Lerp(aEnd, bEnd, Mathf.Lerp(0.2f, 0.8f, (float)rng.NextDouble()));
                Vector3 bend = Radial((float)rng.NextDouble() * 6.28f);
                snags.Limb(q, q + bend * 0.26f + Up * 0.28f, r * 0.22f, 0.012f, wood * 0.86f, 5, 0.2f);
            }
        }
        else
        {
            float h = Mathf.Lerp(0.30f, 0.68f, (float)rng.NextDouble());
            float r = Mathf.Lerp(0.23f, 0.43f, (float)rng.NextDouble());
            Vector3 top = p + Up * h;
            snags.Limb(p - Up * 0.08f, top, r, r * 0.86f, wood, 9, 0.18f);
            caps.Limb(top, top + Up * 0.008f, r * 0.84f, r * 0.82f, cut, 10, 0.18f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 dir = Radial(i * 1.57f + (float)rng.NextDouble() * 0.5f);
                snags.Limb(p + dir * r * 0.4f - Up * 0.05f, p + dir * r * 1.55f - Up * 0.12f,
                    r * 0.35f, 0.018f, wood * 0.8f, 5, 0.2f);
            }
        }
    }

    static void DryTree(ValleyBatch batch, Vector3 p, float h, Color wood, System.Random rng)
    {
        Vector3 fork = p + Up * h * 0.36f + Radial((float)rng.NextDouble() * 6.28f) * h * 0.04f;
        batch.Limb(p - Up * 0.16f, fork, h * 0.068f, h * 0.037f, wood, 8, 0.16f);
        for (int i = 0; i < 5; i++)
        {
            Vector3 dir = Radial(i * 1.2566f + (float)rng.NextDouble() * 0.4f);
            batch.Limb(p + dir * h * 0.05f - Up * 0.04f, p + dir * h * 0.14f - Up * 0.08f,
                h * 0.020f, 0.004f, wood * 0.82f, 5, 0.18f);
        }
        void Branch(Vector3 origin, Vector3 dir, float length, float radius, int depth)
        {
            Vector3 end = origin + dir * length;
            batch.Limb(origin, end, radius, radius * 0.58f, wood, 5, 0.18f);
            if (depth <= 0) return;
            for (int j = 0; j < 2; j++)
            {
                Vector3 childDir = (dir + Radial((float)rng.NextDouble() * 6.28f) * 0.42f
                    + Up * 0.24f + Vector3.right * (j == 0 ? -0.35f : 0.35f)).normalized;
                if (depth == 1 && rng.NextDouble() < 0.22) continue;
                Branch(end, childDir, length * Mathf.Lerp(0.52f, 0.8f, (float)rng.NextDouble()), radius * 0.61f, depth - 1);
            }
        }
        for (int k = 0; k < 5; k++)
        {
            Vector3 dir = (Radial(k * 1.2566f + (float)rng.NextDouble() * 0.4f) * Mathf.Lerp(0.18f, 0.5f, k / 5f) + Up * 0.82f).normalized;
            Branch(fork, dir, h * Mathf.Lerp(0.18f, 0.30f, (float)rng.NextDouble()), h * 0.024f, 2);
        }
    }

    static void AddSward(ValleyBatch batch, MapData map, float x, float z, bool bow, System.Random rng)
    {
        Vector3 p = Point(map, x, z) - Up * 0.026f;
        int blades = rng.Next(5, 9);
        string[] palette = { "829334", "95a93e", "aeb847", "c9b85a", "6f8a31" };
        Color baseColor = ValleyTreeFactory.Tint(palette[rng.Next(palette.Length)]);
        for (int k = 0; k < blades; k++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            Vector3 dir = Radial(a);
            Vector3 root = p + dir * Mathf.Lerp(0.01f, 0.14f, (float)rng.NextDouble());
            float hh = Mathf.Lerp(0.13f, 0.34f, (float)rng.NextDouble());
            Vector3 tip = root + Up * hh * Mathf.Lerp(0.60f, 1.35f, (float)rng.NextDouble()) + dir * hh * Mathf.Lerp(0.30f, 0.68f, (float)rng.NextDouble());
            Vector3 width = Radial(a + 1.5708f) * Mathf.Lerp(0.011f, 0.027f, (float)rng.NextDouble());
            Color c = baseColor * Mathf.Lerp(0.80f, 1.10f, (float)rng.NextDouble());
            if (bow) batch.Bow(root, tip, width, c);
            else batch.Blade(root, tip, width, c);
        }
    }

    static void AddBatch(Transform parent, string name, ValleyBatch batch, Material material, bool castShadows)
    {
        if (batch == null || material == null) return;
        var mesh = batch.Bake(name);
        if (mesh == null || mesh.vertexCount == 0) return;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = true;
    }
}
