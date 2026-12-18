using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using OpenEmpires;

// Art review harness for the real map environment. It uses the production
// MapRenderer + ValleyMapOverlay pipeline on a generated 256x256 map, without
// building units or modifying the game scene. Final gameplay validation is done
// on the Android APK; this is only the fast visual iteration surface.
public static class ValleyMapPreview
{
    const int ShotW = 1600, ShotH = 900;
    const float HeightScale = 8f;
    const float WaterThreshold = 0.30f;

    [MenuItem("OpenEmpires/Valley/Render generated map")]
    public static void Render()
    {
        try
        {
            RenderInternal();
        }
        catch (System.Exception e)
        {
            Debug.LogError("Valley map preview failed: " + e);
            EditorApplication.Exit(1);
        }
    }

    static int EnvInt(string name, int fallback)
    {
        string v = System.Environment.GetEnvironmentVariable(name);
        return int.TryParse(v, out int n) ? n : fallback;
    }

    static string Env(string name, string fallback)
    {
        string v = System.Environment.GetEnvironmentVariable(name);
        return string.IsNullOrEmpty(v) ? fallback : v;
    }

    static void RenderInternal()
    {
        int seed = EnvInt("VALE_MAP_SEED", 42);
        int profileIndex = Mathf.Clamp(EnvInt("VALE_MAP_PROFILE", 2), 0, 2);
        int players = Mathf.Clamp(EnvInt("VALE_MAP_PLAYERS", 2), 2, 8);
        string tag = Env("VALE_MAP_OUT", "map");
        var profile = (ValleyMapProfile)profileIndex;
        var settings = ValleyMapProfileSettings.For(profile);
        var logs = Path.GetFullPath(Path.Combine(Application.dataPath, "../../logs"));
        Directory.CreateDirectory(logs);

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = CreateCamera();
        CreateSun();

        bool fresno=tag.StartsWith("fresno");
        bool generated=tag.StartsWith("fresno-seed");
        int mapSize = fresno?FresnoTerrain.Size:SimulationConfig.GetMapSize(players);
        var teams = new int[players];
        for (int i = 0; i < players; i++) teams[i] = i < Mathf.CeilToInt(players / 2f) ? 0 : 1;
        var cfg=ScriptableObject.CreateInstance<SimulationConfig>();
        cfg.MapSeed=seed;
        cfg.MapType=generated?MapType.FresnoGenerated:fresno?MapType.Fresno:MapType.AlbionLowlands;
        var sim=new GameSimulation(cfg,players,teams);
        var map=sim.MapData;

        var rendererGo = new GameObject("MapRenderer");
        var mapRenderer = rendererGo.AddComponent<MapRenderer>();
        var so = new SerializedObject(mapRenderer);
        so.FindProperty("heightScale").floatValue = HeightScale;
        so.FindProperty("goldMinePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Map/ResourceNode_GoldMine.prefab");
        so.FindProperty("stoneMinePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Map/ResourceNode_StoneMine.prefab");
        so.FindProperty("berryBushPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Map/ResourceNode_BerryBush.prefab");
        so.ApplyModifiedPropertiesWithoutUndo();

        var mapSw = System.Diagnostics.Stopwatch.StartNew();
        mapRenderer.Initialize(map, map.BasePositions, seed);
        mapSw.Stop();
        ValleyMapOverlay.BuildForPreview(mapRenderer, map, map.BasePositions, seed, profile);

        if(fresno)
        {
            for(int p=0;p<2;p++)
            {
                var b=map.BasePositions[p];
                for(int x=0;x<4;x++) for(int z=0;z<4;z++)
                    if(!map.IsWalkable(b.x+x,b.y+z)) throw new InvalidDataException($"TC {p} blocked {x},{z}");
                for(int x=-2;x<=7;x++) for(int z=-3;z<=-2;z++)
                    if(!map.IsWalkable(b.x+x,b.y+z)) throw new InvalidDataException($"Spawn {p} blocked {x},{z}");
                sim.CreateBuilding(p,BuildingType.TownCenter,b.x,b.y,false,true);
            }
            map.ComputeHoleMap();
            var route=GridPathfinder.FindPath(map,map.BasePositions[0]+Vector2Int.down,map.BasePositions[1]+Vector2Int.up*4);
            if(route==null||route.Count==0||route[route.Count-1]!=map.BasePositions[1]+Vector2Int.up*4) throw new InvalidDataException("Disconnected starting bases");
            int hazards=0;
            for(int x=0;x<map.Width;x++) for(int z=0;z<map.Height;z++)
            {
                if(map.Tiles[x,z]!=TileType.Cliff&&map.Tiles[x,z]!=TileType.River) continue;
                if(map.IsWalkable(x,z)||map.IsBuildable(x,z)||map.IsBuildableForFarm(x,z))
                    throw new InvalidDataException("Unprotected hazard");
                hazards++;
            }
            Debug.Log($"[Fresno] {route.Count} path waypoints, {hazards} hazards, bases and spawns clear");
        }
        // Match the serialized AtmosphereController values from SampleScene. The
        // real scene drives these globals every frame; the headless harness sets
        // them directly so the map review is not artificially flat.
        Shader.SetGlobalVector("_AerialFogColor", new Vector4(0.45f, 0.55f, 0.78f, 1f));
        Shader.SetGlobalVector("_AerialFogParams", new Vector4(10f, 1f / 70f, 0.6f, 0.3f));
        Shader.SetGlobalVector("_CloudParams", new Vector4(0.06f, 3f, 0.4f, 0.52f));
        Shader.SetGlobalVector("_CloudParams2", new Vector4(0.15f, 0.3f, 0f, 0f));
        Shader.SetGlobalVector("_CloudDirection", new Vector4(0.9284767f, 0.3713907f, 0f, 0f));

        if (EnvInt("VALE_MAP_NOPOST", 0) == 1)
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;

        var rt = RenderTexture.GetTemporary(ShotW, ShotH, 24);
        var shot = new Texture2D(ShotW, ShotH, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        var viewSw = System.Diagnostics.Stopwatch.StartNew();
        Vector3 basePivot = new Vector3(map.BasePositions[0].x, 0f, map.BasePositions[0].y);
        Vector3 mapCentre = new Vector3(map.Width * 0.5f, 0f, map.Height * 0.5f);
        // First render warms the URP camera/volume/shadow state. Without it the
        // very first readback can catch an unlit dark frame in batch mode.
        Aim(cam, mapCentre, 32f);
        cam.Render();
        cam.Render();
        Save(cam, rt, shot, logs, tag, "base", fresno?11.4f:15f, fresno?mapCentre:basePivot);
        Save(cam, rt, shot, logs, tag, "base-close", 8f, basePivot + new Vector3(1.5f, 0f, 1.5f));
        if(fresno) Save(cam,rt,shot,logs,tag,"south",11.4f,mapCentre+Vector3.back*43);
        Save(cam, rt, shot, logs, tag, "wide", 32f, mapCentre);
        Save(cam, rt, shot, logs, tag, "max", 40f, mapCentre);

        var forest = FindResourceFocus(map, ResourceType.Wood, mapCentre);
        if (forest.HasValue) Save(cam, rt, shot, logs, tag, "forest", 6f, forest.Value);
        var water = FindTileFocus(map, mapCentre, t => t == TileType.Water || t == TileType.River, 60);
        if (water.HasValue) Save(cam, rt, shot, logs, tag, "water", 7f, water.Value);
        var cliff = FindTileFocus(map, mapCentre, t => t == TileType.Cliff, 110);
        if (!cliff.HasValue) cliff = FindTileFocus(map, mapCentre, t => t == TileType.Rock, 110);
        if (cliff.HasValue) Save(cam, rt, shot, logs, tag, "cliff", 8f, cliff.Value);

        if (EnvInt("VALE_MAP_DEBUG", 0) == 1 && ValleyMapMasks.Last != null)
        {
            var m = ValleyMapMasks.Last;
            File.WriteAllBytes(Path.Combine(logs, tag + "-groundmask.png"), m.GroundMask.EncodeToPNG());
            File.WriteAllBytes(Path.Combine(logs, tag + "-waterdepth.png"), m.WaterDepth.EncodeToPNG());
            File.WriteAllBytes(Path.Combine(logs, tag + "-contact.png"), m.ContactShade.EncodeToPNG());
        }

        viewSw.Stop();
        cam.targetTexture = null;
        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt);
        Object.DestroyImmediate(shot);

        int wood = 0, food = 0, gold = 0, stone = 0;
        foreach (var node in map.GetAllResourceNodes())
        {
            if (node.Type == ResourceType.Wood) wood++;
            else if (node.Type == ResourceType.Food) food++;
            else if (node.Type == ResourceType.Gold) gold++;
            else if (node.Type == ResourceType.Stone) stone++;
        }
        int cliffTiles = 0, rockTiles = 0, waterTiles = 0;
        for (int z = 0; z < map.Height; z++)
            for (int x = 0; x < map.Width; x++)
            {
                if (map.Tiles[x, z] == TileType.Cliff) cliffTiles++;
                else if (map.Tiles[x, z] == TileType.Rock) rockTiles++;
                else if (map.Tiles[x, z] == TileType.Water || map.Tiles[x,z]==TileType.River) waterTiles++;
            }
        string summary = $"map preview seed={seed} map={mapSize} players={players} profile={profile} " +
                         $"mapInit={mapSw.ElapsedMilliseconds}ms views={viewSw.ElapsedMilliseconds}ms " +
                         $"resources wood={wood} food={food} gold={gold} stone={stone} " +
                         $"tiles cliff={cliffTiles} rock={rockTiles} water={waterTiles}\n";
        File.AppendAllText(Path.Combine(logs, tag + "-summary.txt"), summary);
        Debug.Log("[ValleyMapPreview] " + summary.Trim());
    }

    static Camera CreateCamera()
    {
        var go = new GameObject("PreviewCamera");
        go.tag = "MainCamera";
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 15f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.035f, 0.045f, 0.055f, 1f);
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 1200f;
        cam.allowHDR = true;
        cam.allowMSAA = true;
        cam.enabled = true;
        go.AddComponent<UniversalAdditionalCameraData>();
        return cam;
    }

    static void CreateSun()
    {
        var go = new GameObject("PreviewSun");
        var sun = go.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(42f, 41f, 0f);
        sun.color = new Color(1f, 0.84f, 0.64f);
        sun.intensity = 1.63f;
        sun.shadows = LightShadows.Soft;
        RenderSettings.sun = sun;
    }

    static Vector3? FindResourceFocus(MapData map, ResourceType type, Vector3 near)
    {
        float best = float.MaxValue;
        Vector3? result = null;
        foreach (var node in map.GetAllResourceNodes())
        {
            if (node.Type != type) continue;
            Vector3 p = node.Position.ToVector3();
            float d = (p.x - near.x) * (p.x - near.x) + (p.z - near.z) * (p.z - near.z);
            if (d >= best) continue;
            best = d;
            result = new Vector3(p.x, 0f, p.z);
        }
        return result;
    }

    static Vector3? FindTileFocus(MapData map, Vector3 near, System.Func<TileType, bool> predicate, int maxRadius)
    {
        int cx = Mathf.FloorToInt(near.x), cz = Mathf.FloorToInt(near.z);
        float best = float.MaxValue;
        Vector3? result = null;
        for (int z = 0; z < map.Height; z++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                if (!predicate(map.Tiles[x, z])) continue;
                float dx = x + 0.5f - cx, dz = z + 0.5f - cz;
                float d = dx * dx + dz * dz;
                if (d >= best || d > maxRadius * maxRadius) continue;
                best = d;
                result = new Vector3(x + 0.5f, 0f, z + 0.5f);
            }
        }
        return result;
    }

    static void Save(Camera cam, RenderTexture rt, Texture2D shot, string logs, string tag,
        string name, float size, Vector3 focus)
    {
        Aim(cam, focus, size);
        cam.Render();
        RenderTexture.active = rt;
        shot.ReadPixels(new Rect(0, 0, ShotW, ShotH), 0, 0);
        shot.Apply();
        File.WriteAllBytes(Path.Combine(logs, tag + "-" + name + ".png"), shot.EncodeToPNG());
    }

    static void Aim(Camera cam, Vector3 focus, float size)
    {
        cam.orthographicSize = size;
        cam.transform.rotation = Env("VALE_MAP_OUT","map").StartsWith("fresno")?Quaternion.Euler(39,0,0):Quaternion.Euler(30f,45f,0f);
        cam.transform.position = focus - cam.transform.forward * 55f;
        Vector3 fwd = cam.transform.forward;
        Vector2 xz = new Vector2(fwd.x, fwd.z).normalized;
        Shader.SetGlobalVector("_CameraFocusXZ", new Vector4(focus.x, focus.z, 0f, 0f));
        Shader.SetGlobalVector("_CameraFogDir", new Vector4(xz.x, xz.y, 0f, 0f));
    }
}
