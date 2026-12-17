using System.Collections.Generic;
using UnityEngine;

// Central runtime catalogue for the map environment. It names every model,
// texture, shader and material family used by both the lab and real matches.
// Per-map data (ground masks / water depth) is passed in by the overlay.
public sealed class ValleyMapArtCatalog
{
    public ValleyMapProfileSettings Profile;
    public Texture2D GroundMask, WaterDepth, ContactShade;

    public Texture2D GroundGrass, GroundDirt, GroundLoam;
    public Texture2D Cobble, Moss, RockDetail, RockNormal, NormalTile, FlowNormals;
    public Texture2D TalusRelief, TalusOchre, TalusLichen;
    public Texture2D BroadleafCard, FirCard, PineCard, FernCard, SedgeCard, BarkTex;
    public Mesh[] TalusBeds;

    public Material Terrain, Water, Rock, Bark;
    public Material LeafBroadleaf, LeafFir, LeafPine, Fern, Sedge, Blade, Litter, Ore;

    public readonly List<Material> FogMaterials = new List<Material>();

    public static ValleyMapArtCatalog Load(ValleyMapMasks masks, float heightScale, float waterY, ValleyMapProfileSettings profile)
    {
        var c = new ValleyMapArtCatalog
        {
            Profile = profile,
            GroundMask = masks.GroundMask,
            WaterDepth = masks.WaterDepth,
            ContactShade = masks.ContactShade,
        };
        // Shaders live under Resources so Android builds always include them, even
        // when no scene material references them yet.
        var surface = Resources.Load<Shader>("Shaders/Vale") ?? Shader.Find("Vale/Surface");
        var water = Resources.Load<Shader>("Shaders/ValleyMapWater") ?? Shader.Find("Vale/MapWater");
        if (surface == null) Debug.LogError("[ValleyMap] Vale/Surface shader not found");
        if (water == null) Debug.LogError("[ValleyMap] Vale/MapWater shader not found");
        c.GroundGrass = Tex("GroundTiles/Tile_Grass_2");
        c.GroundDirt = Tex("GroundTiles/Tile_RockyDirt_1");
        c.GroundLoam = Tex("GroundTiles/Tile_ForestFloor_4");
        c.Cobble = Tex("Valley/Cobble");
        c.Moss = Tex("Valley/Moss");
        c.RockDetail = Tex("Valley/RockDetail");
        c.RockNormal = Tex("Valley/RockNormal");
        c.BroadleafCard = Tex("Valley/CanopyBroadleaf");
        c.FirCard = Tex("Valley/CanopyFir");
        c.PineCard = Tex("Valley/CanopyPine");
        c.FernCard = Tex("Valley/FernFrond");
        c.SedgeCard = Tex("Valley/SedgeSpray");
        c.BarkTex = Tex("Valley/Bark");
        c.TalusRelief = Tex("Talus/Relief");
        c.TalusOchre = Tex("Talus/Ochre");
        c.TalusLichen = Tex("Talus/Lichen");
        c.NormalTile = ValleyPilot.NormalTile();
        c.FlowNormals = ValleyPilot.FlowNormals();
        if (c.TalusRelief == null) c.TalusRelief = c.RockNormal;
        if (c.TalusOchre == null) c.TalusOchre = c.RockDetail;
        if (c.TalusLichen == null) c.TalusLichen = c.Moss;
        c.TalusBeds = new Mesh[24];
        for (int i = 0; i < 12; i++)
        {
            for (int lod = 0; lod < 2; lod++)
            {
                var prefab = Resources.Load<GameObject>($"Talus/Bed{i}_{lod}");
                var mf = prefab != null ? prefab.GetComponentInChildren<MeshFilter>() : null;
                c.TalusBeds[i * 2 + lod] = mf != null ? mf.sharedMesh : null;
            }
        }
        if (surface == null) return c;

        c.Terrain = c.Surface(surface, "Valley terrain", 0);
        c.Terrain.SetTexture("_MainTex", c.GroundGrass);
        c.Terrain.SetTexture("_Stone", c.GroundDirt);
        c.Terrain.SetTexture("_Loam", c.GroundLoam);
        c.Terrain.SetTexture("_NormalTile", c.FlowNormals);
        c.Terrain.SetTexture("_GroundMask", c.GroundMask);
        c.Terrain.SetTexture("_Shade", c.ContactShade);
        c.Terrain.SetTexture("_Moss", c.TalusLichen);
        c.Terrain.SetTexture("_RockDetail", c.TalusOchre);
        c.Terrain.SetTexture("_RockNormal", c.TalusRelief);
        c.Terrain.SetTexture("_Cobble", c.Cobble);
        c.Terrain.SetFloat("_Quarry", 1f);
        c.Terrain.SetFloat("_MapSize", masks.MapSize);
        c.Terrain.SetFloat("_WaterLevel", waterY);
        c.FogMaterials.Add(c.Terrain);

        c.Rock = c.Surface(surface, "Valley rock", 4);
        c.Rock.SetTexture("_MainTex", c.GroundDirt);
        c.Rock.SetTexture("_Stone", c.GroundDirt);
        c.Rock.SetTexture("_Loam", c.GroundLoam);
        c.Rock.SetTexture("_NormalTile", c.FlowNormals);
        c.Rock.SetTexture("_Moss", c.TalusLichen);
        c.Rock.SetTexture("_RockDetail", c.TalusOchre);
        c.Rock.SetTexture("_RockNormal", c.TalusRelief);
        c.Rock.SetFloat("_Quarry", 1f);
        c.Rock.SetFloat("_MapSize", masks.MapSize);
        c.Rock.SetFloat("_WaterLevel", waterY);
        c.Rock.enableInstancing = true;
        c.FogMaterials.Add(c.Rock);

        c.LeafBroadleaf = c.Card(surface, "Valley broadleaf", c.BroadleafCard, 2, masks, waterY);
        c.LeafFir = c.Card(surface, "Valley fir", c.FirCard, 7, masks, waterY);
        c.LeafPine = c.Card(surface, "Valley pine", c.PineCard, 7, masks, waterY);
        c.Bark = c.Card(surface, "Valley bark", c.BarkTex, 6, masks, waterY);
        c.Fern = c.Card(surface, "Valley fern", c.FernCard, 2, masks, waterY);
        c.Sedge = c.Card(surface, "Valley sedge", c.SedgeCard, 2, masks, waterY);
        c.Blade = c.Card(surface, "Valley blades", Texture2D.whiteTexture, 5, masks, waterY);
        c.Litter = c.Card(surface, "Valley litter", Texture2D.whiteTexture, 1, masks, waterY);
        c.Ore = c.Card(surface, "Valley ore and fruit", Texture2D.whiteTexture, 8, masks, waterY);
        c.Ore.enableInstancing = true;

        if (water != null)
        {
            c.Water = new Material(water) { name = "Valley map water" };
            c.Water.SetTexture("_Wave", c.FlowNormals);
            c.Water.SetTexture("_WaterDepth", c.WaterDepth);
            c.Water.SetFloat("_Detail", (int)profile.Profile);
            c.Water.SetFloat("_MapSize", masks.MapSize);
            c.Water.SetFloat("_FogActive", 0f);
            c.FogMaterials.Add(c.Water);
        }

        c.LeafBroadleaf.enableInstancing = true;
        c.LeafFir.enableInstancing = true;
        c.LeafPine.enableInstancing = true;
        c.Fern.enableInstancing = true;
        c.Sedge.enableInstancing = true;
        c.Blade.enableInstancing = true;
        c.Bark.enableInstancing = true;
        Debug.Log($"[ValleyMap] Catalogue loaded {c.FogMaterials.Count} materials, {(c.TalusBeds[0] != null ? "talus present" : "talus missing")}");
        return c;
    }

    static Texture2D Tex(string path)
    {
        var t = Resources.Load<Texture2D>(path);
        if (t == null) Debug.LogWarning($"[ValleyMap] Missing texture Resources/{path}");
        return t;
    }

    Material Surface(Shader shader, string name, int kind)
    {
        var m = new Material(shader) { name = name };
        m.SetFloat("_Kind", kind);
        m.SetFloat("_MapMode", 1f);
        m.SetFloat("_FogActive", 0f);
        m.SetFloat("_MapSize", WaterDepth != null && GroundMask != null ? GroundMask.width : 256f);
        m.SetFloat("_WaterLevel", 2.4f);
        m.SetColor("_Color", Color.white);
        m.SetColor("_BaseColor", Color.white);
        m.SetColor("_FlashColor", Color.white);
        m.SetFloat("_FlashAmount", 0f);
        m.SetFloat("_Surface", 0f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", 1f);
        m.SetFloat("_DstBlend", 0f);
        m.SetFloat("_ZWrite", 1f);
        return m;
    }

    Material Card(Shader shader, string name, Texture tex, int kind, ValleyMapMasks masks, float waterY)
    {
        var m = Surface(shader, name, kind);
        m.mainTexture = tex != null ? tex : Texture2D.whiteTexture;
        m.SetTexture("_NormalTile", NormalTile);
        m.SetTexture("_Moss", Moss);
        m.SetTexture("_RockDetail", RockDetail);
        m.SetTexture("_RockNormal", RockNormal);
        m.SetTexture("_Cobble", Cobble);
        m.SetFloat("_MapSize", masks.MapSize);
        m.SetFloat("_WaterLevel", waterY);
        FogMaterials.Add(m);
        return m;
    }

    public Mesh Talus(int index, int lod)
    {
        if (TalusBeds == null) return null;
        int k = (index % 12) * 2 + Mathf.Clamp(lod, 0, 1);
        return TalusBeds[k];
    }
}
