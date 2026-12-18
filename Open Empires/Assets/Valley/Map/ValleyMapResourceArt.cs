using System.Collections.Generic;
using UnityEngine;
using OpenEmpires;

// Replaces the billboard representation of resource nodes with the lab's 3D
// assets. Only visuals and their materials are replaced; ResourceNode data,
// collider, harvesting, fog and selection stay intact.
public static class ValleyMapResourceArt
{
    public static void ReplaceResources(ValleyMapArtCatalog art, MapRenderer renderer, MapData map,
        ValleyMapProfileSettings profile, int mapSeed)
    {
        int replaced = 0, failed = 0;
        foreach (var kv in renderer.ResourceNodeViews)
        {
            var view = kv.Value;
            if (view == null) continue;
            var data = view.GetNodeData() ?? map.GetResourceNode(kv.Key);
            if (data == null || data.IsDepleted) continue;
            var rng = new System.Random(HashSeed(mapSeed, data.Id));
            GameObject visual = null;
            switch (data.Type)
            {
                case ResourceType.Wood: visual = Tree(art, profile, map, data, rng, mapSeed); break;
                case ResourceType.Food: visual = BerryBush(art, rng); break;
                case ResourceType.Gold: visual = Mine(art, profile, data, rng, true, map.IsFresno); break;
                case ResourceType.Stone: visual = Mine(art, profile, data, rng, false, map.IsFresno); break;
            }
            if (visual == null)
            {
                failed++;
                continue;
            }
            view.AttachArtVisual(visual);
            // Gold/stone/berry prefab roots keep a 1.5x/2x authoring scale from
            // the old billboard path. Compensate on the child so the new model
            // has the intended world size while the collider footprint stays intact.
            Vector3 parentScale = view.transform.localScale;
            if (Mathf.Abs(parentScale.x) > 0.001f && Mathf.Abs(parentScale.y) > 0.001f && Mathf.Abs(parentScale.z) > 0.001f)
                visual.transform.localScale = new Vector3(
                    visual.transform.localScale.x / parentScale.x,
                    visual.transform.localScale.y / parentScale.y,
                    visual.transform.localScale.z / parentScale.z);
            // ResourceNode caches its renderers before the fog-initialisation pass.
            // Trees use optional real shadows; rocks cast only outside Low.
            bool castShadows = data.Type == ResourceType.Wood
                ? profile.TreeShadows
                : data.Type != ResourceType.Food && profile.Profile != ValleyMapProfile.Low;
            SetShadowCasting(visual, castShadows);
            replaced++;
        }
        Debug.Log($"[ValleyMap] Resource art: replaced {replaced}, failed {failed} of {renderer.ResourceNodeViews.Count}");
    }

    static int HashSeed(int seed, int id)
    {
        unchecked
        {
            int h = seed * 486187739 ^ id * 19349663 ^ 83492791;
            return h == 0 ? 1 : h;
        }
    }

    static void SetShadowCasting(GameObject root, bool cast)
    {
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            r.shadowCastingMode = cast
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = true;
        }
    }

    static GameObject RendererChild(Transform parent, string name, Mesh mesh, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = true;
        return go;
    }

    static GameObject Tree(ValleyMapArtCatalog art, ValleyMapProfileSettings profile, MapData map,
        ResourceNodeData data, System.Random rng, int mapSeed)
    {
        Vector3 p = data.Position.ToVector3();
        bool coniferPatch = Mathf.PerlinNoise(p.x * 0.083f + (mapSeed % 97) * 0.31f,
            p.z * 0.083f + (mapSeed % 53) * 0.27f) > 0.56f;
        int species = coniferPatch ? 2 + rng.Next(2) : (rng.Next(10) < 8 ? 0 : 1);
        int variant = species + 4 * rng.Next(3);
        float h = Mathf.Lerp(2.9f, 5.0f, (float)rng.NextDouble());
        h *= species < 2 ? 0.85f : 1.09f;
        int tx = Mathf.Clamp(Mathf.FloorToInt(p.x), 0, map.Width - 1);
        int tz = Mathf.Clamp(Mathf.FloorToInt(p.z), 0, map.Height - 1);
        float density = map.ForestDensity[tx, tz];
        if (density < 0.75f) h *= Mathf.Lerp(0.68f, 0.9f, Mathf.InverseLerp(0.4f, 0.75f, density));

        var root = new GameObject("ValleyTree");
        root.layer = 0;
        var group = root.AddComponent<LODGroup>();
        Material leaf = species == 2 ? art.LeafFir : species == 3 ? art.LeafPine : art.LeafBroadleaf;
        Renderer[] Level(bool cheap)
        {
            var pair = ValleyTreeFactory.Build(variant, cheap);
            if (pair == null || pair.Length < 2) return new Renderer[0];
            var stem = RendererChild(root.transform, "Stem", pair[0], art.Bark);
            var crown = RendererChild(root.transform, "Crown", pair[1], leaf);
            return new[] { stem.GetComponent<Renderer>(), crown.GetComponent<Renderer>() };
        }
        group.SetLODs(new[]
        {
            new LOD(profile.TreeLod0, Level(false)),
            new LOD(profile.TreeLod1, Level(true)),
        });
        group.RecalculateBounds();
        root.transform.localScale = Vector3.one * h;
        return root;
    }

    static GameObject BerryBush(ValleyMapArtCatalog art, System.Random rng)
    {
        var crown = new ValleyBatch();
        var fruit = new ValleyBatch();
        int clumps = 7;
        for (int j = 0; j < clumps; j++)
        {
            float a = j * 2.4f + (float)rng.NextDouble() * 0.5f;
            Vector3 outwards = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            Vector3 baseRoot = outwards * Mathf.Lerp(0.08f, 0.42f, (float)rng.NextDouble());
            baseRoot.y = 0.02f;
            float size = Mathf.Lerp(0.55f, 1.05f, (float)rng.NextDouble());
            for (int k = 0; k < 3; k++)
            {
                float cardA = a + k * 2.094f + (float)rng.NextDouble() * 0.3f;
                Vector3 dir = new Vector3(Mathf.Cos(cardA), 0, Mathf.Sin(cardA));
                Vector3 rise = (Vector3.up * Mathf.Lerp(0.62f, 0.95f, (float)rng.NextDouble()) +
                    dir * Mathf.Lerp(0.25f, 0.65f, (float)rng.NextDouble())) * size;
                Vector3 side = Vector3.Cross(Vector3.up, dir).normalized * size * Mathf.Lerp(0.30f, 0.48f, (float)rng.NextDouble());
                Color c = ValleyTreeFactory.Tint(j % 3 == 0 ? "6f9d42" : "7eae45") * Mathf.Lerp(0.82f, 1.06f, (float)rng.NextDouble());
                crown.Card(baseRoot - Vector3.up * 0.04f, side, rise, c);
            }
        }
        Color berry = ValleyTreeFactory.Tint("c83235") * 1.35f;
        Color berry2 = ValleyTreeFactory.Tint("e35a40") * 1.25f;
        for (int j = 0; j < 21; j++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            float r = Mathf.Lerp(0.15f, 0.72f, (float)rng.NextDouble());
            Vector3 p = new Vector3(Mathf.Cos(a) * r, Mathf.Lerp(0.35f, 1.15f, (float)rng.NextDouble()), Mathf.Sin(a) * r);
            float rad = Mathf.Lerp(0.035f, 0.065f, (float)rng.NextDouble());
            fruit.Limb(p, p + Vector3.up * 0.025f, rad, rad, j % 2 == 0 ? berry : berry2, 7, 0.22f);
        }
        var root = new GameObject("ValleyBerryBush");
        RendererChild(root.transform, "Leaves", crown.Bake("Berry foliage"), art.LeafBroadleaf);
        RendererChild(root.transform, "Fruit", fruit.Bake("Berries"), art.Ore);
        root.transform.localScale = Vector3.one * 1.25f;
        return root;
    }

    static GameObject Mine(ValleyMapArtCatalog art, ValleyMapProfileSettings profile, ResourceNodeData data,
        System.Random rng, bool gold, bool valley)
    {
        int count = gold ? 4 : 5;
        var root = new GameObject(gold ? "ValleyGoldMine" : "ValleyStoneMine");
        for (int i = 0; i < count; i++)
        {
            Mesh mesh = art.Talus(valley ? 6+i : i * 2 + (i % 5), profile.Profile == ValleyMapProfile.Low ? 1 : 0);
            if (mesh == null) continue;
            float a = i * (Mathf.PI * 2f / count) + (float)rng.NextDouble() * 0.6f;
            float r = i == 0 ? 0f : Mathf.Lerp(0.45f, 1.0f, (float)rng.NextDouble());
            float radius = i == 0 ? Mathf.Lerp(0.95f, 1.25f, (float)rng.NextDouble())
                : Mathf.Lerp(0.55f, 0.95f, (float)rng.NextDouble());
            float height = radius * Mathf.Lerp(0.85f, 1.35f, (float)rng.NextDouble());
            var rock = RendererChild(root.transform, gold ? "GoldRock" : "StoneRock", mesh, art.Rock);
            rock.transform.localPosition = new Vector3(Mathf.Cos(a) * r, -0.08f, Mathf.Sin(a) * r);
            rock.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * 14f - 7f,
                (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 12f - 6f);
            rock.transform.localScale = new Vector3(radius, height, radius * Mathf.Lerp(0.8f, 1.25f, (float)rng.NextDouble()));
        }
        if (gold)
        {
            var ore = new ValleyBatch();
            Color goldA = ValleyTreeFactory.Tint("e8b83e") * 1.65f;
            Color goldB = ValleyTreeFactory.Tint("ffd96a") * 1.45f;
            for (int j = 0; j < 16; j++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Lerp(0.1f, 0.8f, (float)rng.NextDouble());
                Vector3 basePos = new Vector3(Mathf.Cos(a) * r, Mathf.Lerp(0.35f, 1.15f, (float)rng.NextDouble()), Mathf.Sin(a) * r);
                Vector3 dir = (Vector3.up * Mathf.Lerp(0.55f, 0.95f, (float)rng.NextDouble()) +
                    new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Mathf.Lerp(0.15f, 0.5f, (float)rng.NextDouble())).normalized;
                if(valley) basePos = new Vector3(Mathf.Cos(a)*.74f,.85f+.14f*Mathf.Sin(3*a),Mathf.Sin(a)*.74f);
                float len = Mathf.Lerp(0.10f, 0.30f, (float)rng.NextDouble());
                float rad = Mathf.Lerp(0.035f, 0.085f, (float)rng.NextDouble());
                if(valley) { rad*=2.6f; len+=.32f; }
                ore.Limb(basePos, basePos + dir * len, rad, rad * 0.35f, j % 2 == 0 ? goldA : goldB, 5, 0.30f);
            }
            RendererChild(root.transform, "Ore", ore.Bake("Gold veins"), art.Ore);
        }
        root.transform.localScale = Vector3.one * 1.1f;
        return root;
    }
}
