using UnityEngine;
using OpenEmpires;

// Adds detailed Talus rock outcrops to the procedural map. Rocks are only placed
// on non-walkable Rock/Cliff tiles (plus a few in deep water), so the visual
// relief never contradicts pathfinding or building placement. No colliders are
// created; the rocks are pure environment art.
public static class ValleyMapRocks
{
    const float HeightScale = 8f;

    static bool IsLandRock(MapData map, int tx, int tz)
    {
        if (!map.IsInBounds(tx, tz)) return false;
        var t = map.Tiles[tx, tz];
        return t == TileType.Rock || t == TileType.Cliff;
    }

    public static void Build(ValleyMapArtCatalog art, ValleyMapProfileSettings profile, MapData map,
        int seed, float waterY, Transform parent)
    {
        if (art == null || art.TalusBeds == null || art.Rock == null) return;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var rng = new System.Random(seed ^ 0x51A7BEEF);
        var rocksRoot = new GameObject("ValleyRocks").transform;
        rocksRoot.SetParent(parent, false);
        bool high = profile.Profile != ValleyMapProfile.Low;
        int lod = high ? 0 : 1;
        int budget = Mathf.CeilToInt(profile.MaxTalus * 0.6f);
        int attempts = Mathf.Max(120, budget * 25);
        int placed = 0, waterPlaced = 0;
        float baseScale = profile.Profile == ValleyMapProfile.Low ? 0.27f : profile.Profile == ValleyMapProfile.Medium ? 0.34f : 0.42f;

        // Land outcrops on the existing Rock/Cliff masks.
        for (int attempt = 0; attempt < attempts && placed < budget; attempt++)
        {
            int tx = rng.Next(0, map.Width);
            int tz = rng.Next(0, map.Height);
            if (!IsLandRock(map, tx, tz)) continue;
            var mesh = art.TalusBeds[(rng.Next(0, 12) * 2) + lod];
            if (mesh == null) continue;
            float x = tx + 0.15f + (float)rng.NextDouble() * 0.7f;
            float z = tz + 0.15f + (float)rng.NextDouble() * 0.7f;
            bool big = rng.NextDouble() < 0.20;
            float sx = Mathf.Lerp(0.80f, 1.65f, (float)rng.NextDouble()) * baseScale * (big ? 1.4f : 1f);
            float sy = Mathf.Lerp(0.65f, 1.75f, (float)rng.NextDouble()) * baseScale * (big ? 1.25f : 1f);
            float sz = Mathf.Lerp(0.80f, 1.65f, (float)rng.NextDouble()) * baseScale * (big ? 1.4f : 1f);
            float y = map.SampleHeight(x, z) * HeightScale - sy * 0.30f;
            var go = new GameObject("ValleyRock");
            go.transform.SetParent(rocksRoot, false);
            go.transform.position = new Vector3(x, y, z);
            go.transform.rotation = Quaternion.Euler(
                Mathf.Lerp(-6f, 6f, (float)rng.NextDouble()),
                (float)rng.NextDouble() * 360f,
                Mathf.Lerp(-6f, 6f, (float)rng.NextDouble()));
            go.transform.localScale = new Vector3(sx, sy, sz);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = art.Rock;
            mr.shadowCastingMode = high ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            placed++;
        }

        // A handful of half-submerged rocks along lake edges. Water is already
        // unwalkable, so these cannot mislead the player or block construction.
        int waterTarget = Mathf.Max(4, budget / 8);
        int waterAttempts = waterTarget * 90;
        for (int attempt = 0; attempt < waterAttempts && waterPlaced < waterTarget; attempt++)
        {
            int tx = rng.Next(0, map.Width);
            int tz = rng.Next(0, map.Height);
            if (!map.IsInBounds(tx, tz) || map.Tiles[tx, tz] != TileType.Water) continue;
            bool nearLand = false;
            for (int dz = -1; dz <= 1 && !nearLand; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue;
                    int nx = tx + dx, nz = tz + dz;
                    if (map.IsInBounds(nx, nz) && map.Tiles[nx, nz] != TileType.Water) { nearLand = true; break; }
                }
            if (!nearLand) continue;
            var mesh = art.TalusBeds[(rng.Next(0, 12) * 2) + lod];
            if (mesh == null) continue;
            float x = tx + 0.15f + (float)rng.NextDouble() * 0.7f;
            float z = tz + 0.15f + (float)rng.NextDouble() * 0.7f;
            float sx = Mathf.Lerp(0.45f, 1.05f, (float)rng.NextDouble()) * baseScale;
            float sy = Mathf.Lerp(0.45f, 1.15f, (float)rng.NextDouble()) * baseScale;
            float sz = Mathf.Lerp(0.45f, 1.05f, (float)rng.NextDouble()) * baseScale;
            float y = waterY - sy * 0.56f;
            var go = new GameObject("ValleyWaterRock");
            go.transform.SetParent(rocksRoot, false);
            go.transform.position = new Vector3(x, y, z);
            go.transform.rotation = Quaternion.Euler(
                Mathf.Lerp(-16f, 16f, (float)rng.NextDouble()),
                (float)rng.NextDouble() * 360f,
                Mathf.Lerp(-16f, 16f, (float)rng.NextDouble()));
            go.transform.localScale = new Vector3(sx, sy, sz);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = art.Rock;
            mr.shadowCastingMode = high ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            waterPlaced++;
        }
        sw.Stop();
        Debug.Log($"[ValleyMap] Rocks outcrops={placed} water={waterPlaced} time={sw.ElapsedMilliseconds}ms");
    }
}
