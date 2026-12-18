using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using OpenEmpires;

// Runtime bridge between the simulation's MapRenderer and the Valley art
// library. It installs itself for normal matches, listens for each generated
// map, and swaps only the presentation layer. The pilot scene never contains a
// MapRenderer, so the laboratory keeps working untouched.
public sealed class ValleyMapOverlay : MonoBehaviour
{
    static ValleyMapOverlay instance;
    MapRenderer hooked;
    GameObject environmentRoot;
    VolumeProfile runtimeProfile;
    UniversalRenderPipelineAsset pipelineClone;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (instance != null) return;
        if (Object.FindFirstObjectByType<ValleyPilot>() != null) return;
        var go = new GameObject("ValleyMapOverlay");
        DontDestroyOnLoad(go);
        go.AddComponent<ValleyMapOverlay>();
    }

    private void Awake()
    {
        instance = this;
        SceneManager.sceneLoaded += OnSceneLoaded;
        HookRenderer();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Unhook();
        if (instance == this) instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        HookRenderer();
    }

    private void HookRenderer()
    {
        var r = Object.FindFirstObjectByType<MapRenderer>();
        if (r == hooked) return;
        Unhook();
        hooked = r;
        if (hooked != null)
        {
            hooked.MapInitialized += OnMapInitialized;
            // The overlay normally subscribes before the user starts a match. The
            // fallback covers a scene that was already initialised when installed.
            if (hooked.MapData != null && hooked.ResourceNodeViews != null && hooked.ResourceNodeViews.Count > 0)
                OnMapInitialized(hooked, hooked.MapData, hooked.PlayerBases, hooked.MapSeed);
        }
    }

    private void Unhook()
    {
        if (hooked != null) hooked.MapInitialized -= OnMapInitialized;
        hooked = null;
    }

    private void OnMapInitialized(MapRenderer renderer, MapData map, Vector2Int[] bases, int seed)
    {
        BuildInternal(renderer, map, bases, seed, null);
    }

    // Used by the editor preview tool. In EditMode Awake is not called; production
    // matches always enter through the RuntimeInitialize installer above.
    public static void BuildForPreview(MapRenderer renderer, MapData map, Vector2Int[] bases, int seed, ValleyMapProfile profile)
    {
        var go = new GameObject("ValleyMapOverlayPreview");
        var overlay = go.AddComponent<ValleyMapOverlay>();
        overlay.BuildInternal(renderer, map, bases, seed, profile);
    }

    ValleyMapProfile ResolveProfile()
    {
        var profile = Application.isMobilePlatform ? ValleyMapProfile.Medium : ValleyMapProfile.High;
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var intent = activity.Call<AndroidJavaObject>("getIntent");
            profile = (ValleyMapProfile)Mathf.Clamp(intent.Call<int>("getIntExtra", "detail", (int)profile), 0, 2);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[ValleyMap] detail intent unavailable: " + e.Message);
        }
#endif
        return profile;
    }

    private void BuildInternal(MapRenderer renderer, MapData map, Vector2Int[] bases, int seed, ValleyMapProfile? forcedProfile)
    {
        if (renderer == null || map == null) return;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        ValleyMapProfile profile = forcedProfile ?? ResolveProfile();
        var settings = ValleyMapProfileSettings.For(profile);

        if (environmentRoot != null) Destroy(environmentRoot);
        environmentRoot = new GameObject("ValleyMapEnvironment");
        environmentRoot.transform.SetParent(renderer.transform, false);

        float waterThreshold = 0.30f;
        var boot = GameBootstrapper.Instance;
        if (boot != null && boot.Simulation != null && boot.Simulation.Config != null)
            waterThreshold = boot.Simulation.Config.WaterThreshold;
        float waterY = waterThreshold * renderer.HeightScale;

        var masks = ValleyMapMasks.Build(map, bases, seed, renderer.HeightScale, waterY);
        var art = ValleyMapArtCatalog.Load(masks, renderer.HeightScale, waterY, settings);
        renderer.RegisterEnvironmentMaterials(art.FogMaterials);

        if(map.IsFresno)
        {
            ValleyPilot.BuildMatch(renderer,map,environmentRoot.transform,profile);
            settings.ShadowDistance=60;
            settings.TreeShadows=true;
        }
        else
        {
            ReplaceTerrain(renderer, art, environmentRoot.transform);
            ReplaceWater(renderer, art, settings, waterY);
        }

        // The old billboard layer must be visibly gone before the new resources
        // are attached; ResourceNode still uses the same colliders and data.
        ValleyMapResourceArt.ReplaceResources(art, renderer, map, settings, seed);
        if (renderer.BillboardContainer != null)
            renderer.BillboardContainer.gameObject.SetActive(false);

        if(!map.IsFresno)
        {
            ValleyMapGroundCover.Build(art, settings, map, masks, bases, waterY, seed, environmentRoot.transform);
            ValleyMapRocks.Build(art, settings, map, seed, waterY, environmentRoot.transform);
        }

        ApplyLighting(renderer, seed, settings, environmentRoot.transform);
        sw.Stop();
        Debug.Log($"[ValleyMap] Environment built profile={profile} seed={seed} map={map.Width}x{map.Height} " +
                  $"resources={renderer.ResourceNodeViews.Count} time={sw.ElapsedMilliseconds}ms");
    }

    private void ReplaceTerrain(MapRenderer renderer, ValleyMapArtCatalog art, Transform parent)
    {
        var old = renderer.transform.Find("Terrain");
        if (old == null)
        {
            var ground = GameObject.FindWithTag("Ground");
            if (ground != null) old = ground.transform;
        }
        Mesh mesh = null;
        int layer = LayerMask.NameToLayer("Ground");
        if (old != null)
        {
            var mf = old.GetComponent<MeshFilter>();
            if (mf != null) mesh = mf.sharedMesh;
            layer = old.gameObject.layer;
        }
        if (mesh == null)
        {
            Debug.LogError("[ValleyMap] No terrain mesh to replace");
            return;
        }
        var go = new GameObject("ValleyTerrain");
        go.transform.SetParent(parent, false);
        if (old != null)
        {
            go.transform.position = old.position;
            go.transform.rotation = old.rotation;
            go.transform.localScale = old.localScale;
        }
        go.layer = layer;
        go.tag = "Ground";
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = art.Terrain;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = true;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
        if (old != null) old.gameObject.SetActive(false);
    }

    private void ReplaceWater(MapRenderer renderer, ValleyMapArtCatalog art, ValleyMapProfileSettings settings, float waterY)
    {
        var go = renderer.transform.Find("Water");
        if (go == null)
        {
            var found = GameObject.Find("Water");
            if (found != null) go = found.transform;
        }
        if (go == null)
        {
            go = new GameObject("Water").transform;
            go.SetParent(renderer.transform, false);
        }
        go.gameObject.SetActive(true);
        go.position = new Vector3(0f, waterY, 0f);
        go.rotation = Quaternion.identity;
        go.localScale = Vector3.one;
        var mf = go.GetComponent<MeshFilter>();
        if (mf == null) mf = go.gameObject.AddComponent<MeshFilter>();
        var mr = go.GetComponent<MeshRenderer>();
        if (mr == null) mr = go.gameObject.AddComponent<MeshRenderer>();
        if (art.Water == null)
        {
            mr.enabled = false;
            return;
        }
        int res = settings.Profile == ValleyMapProfile.Low ? 64 : 128;
        mf.sharedMesh = BuildWaterMesh(mf.sharedMesh, renderer.MapData, res);
        mr.sharedMaterial = art.Water;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        Debug.Log($"[ValleyMap] Water object={go.name} active={go.gameObject.activeInHierarchy} meshVerts={mf.sharedMesh.vertexCount} " +
                  $"shader={art.Water.shader.name} depthTex={(art.Water.GetTexture("_WaterDepth") != null)} " +
                  $"map={art.Water.GetFloat("_MapSize")}");
    }

    static Mesh BuildWaterMesh(Mesh reuse, MapData map, int res)
    {
        var mesh = reuse != null ? reuse : new Mesh();
        mesh.Clear();
        mesh.name = "ValleyWaterMesh";
        mesh.indexFormat = IndexFormat.UInt16;
        int side = res + 1;
        var vertices = new Vector3[side * side];
        var uvs = new Vector2[side * side];
        for (int z = 0; z < side; z++)
        {
            for (int x = 0; x < side; x++)
            {
                int i = z * side + x;
                float fx = (float)x / res, fz = (float)z / res;
                vertices[i] = new Vector3(fx * map.Width, 0f, fz * map.Height);
                uvs[i] = new Vector2(fx, fz);
            }
        }
        var tris = new int[res * res * 6];
        int t = 0;
        for (int z = 0; z < res; z++)
        {
            for (int x = 0; x < res; x++)
            {
                int bl = z * side + x;
                int br = bl + 1;
                int tl = bl + side;
                int tr = tl + 1;
                tris[t++] = bl; tris[t++] = tl; tris[t++] = br;
                tris[t++] = br; tris[t++] = tl; tris[t++] = tr;
            }
        }
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateBounds();
        return mesh;
    }

    private void ApplyLighting(MapRenderer renderer, int seed, ValleyMapProfileSettings settings, Transform parent)
    {
        Light sun = RenderSettings.sun;
        if (sun == null)
        {
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional) { sun = l; break; }
            }
        }
        if (sun != null)
        {
            sun.transform.rotation = Quaternion.Euler(42f, 41f, 0f);
            sun.color = new Color(1f, 0.84f, 0.64f);
            sun.intensity = 1.63f;
            sun.shadows = ShadowSettings.Enabled
                ? (settings.Profile == ValleyMapProfile.Low ? LightShadows.Hard : LightShadows.Soft)
                : LightShadows.None;
            sun.shadowStrength = 0.80f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.24f;
            RenderSettings.sun = sun;
        }
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.64f, 0.69f, 0.8f);
        Shader.SetGlobalColor("_ValleyAmbientSky", new Color(0.24f, 0.30f, 0.39f, 1f));
        Shader.SetGlobalColor("_ValleyAmbientGround", new Color(0.135f, 0.119f, 0.112f, 1f));

        Camera cam = Camera.main;
        if (cam != null)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = settings.PostFx;
        }

        if (Application.isPlaying && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset source)
        {
            var pipeline = Object.Instantiate(source);
            pipeline.name = "ValleyProfile_" + settings.Profile;
            pipeline.mainLightShadowmapResolution = settings.ShadowResolution;
            pipeline.shadowDistance = settings.ShadowDistance;
            pipeline.renderScale = settings.RenderScale;
            pipeline.shadowCascadeCount = settings.ShadowCascades;
            QualitySettings.renderPipeline = pipeline;
            if (pipelineClone != null) Destroy(pipelineClone);
            pipelineClone = pipeline;
        }

        if (settings.PostFx && parent != null)
        {
            var volumeGo = new GameObject("ValleyPost");
            volumeGo.transform.SetParent(parent, false);
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            runtimeProfile.name = "ValleyMapProfile";
            runtimeProfile.hideFlags = HideFlags.DontSave;
            var grade = runtimeProfile.Add<ColorAdjustments>();
            grade.contrast.Override(16f);
            grade.saturation.Override(-3f);
            grade.postExposure.Override(-0.06f);
            var tone = runtimeProfile.Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);
            var white = runtimeProfile.Add<WhiteBalance>();
            white.temperature.Override(4f);
            white.tint.Override(1f);
            var split = runtimeProfile.Add<SplitToning>();
            split.shadows.Override(new Color(0.84f, 0.92f, 1.00f));
            split.highlights.Override(new Color(1.00f, 0.95f, 0.86f));
            split.balance.Override(4f);
            var vignette = runtimeProfile.Add<Vignette>();
            vignette.intensity.Override(0.15f);
            vignette.smoothness.Override(0.42f);
            var glow = runtimeProfile.Add<Bloom>();
            glow.intensity.Override(settings.Profile == ValleyMapProfile.High ? 0.16f : 0.10f);
            glow.threshold.Override(0.98f);
            volume.sharedProfile = runtimeProfile;
        }
    }
}
