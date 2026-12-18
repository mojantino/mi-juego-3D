using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using OpenEmpires;
using static UnityEngine.Mathf;

public partial class ValleyPilot : MonoBehaviour
{
    public enum Detail { Low, Medium, High }
    public Detail detail = Detail.Medium;
    public Shader surface, water, air;
    public GameObject villager;
    public MapData Map {get; private set;}
    int Origin => match?FresnoTerrain.Origin:48;
    Camera eye;
    Vector3 focus;
    float zoom=11.4f;
    Material ground;
    static float Noise(float x,float z) => FresnoTerrain.Noise(x,z);
    static float S(float a,float b,float v) => FresnoTerrain.S(a,b,v);
    static float Channel(float z) => FresnoTerrain.Channel(z);
    static float Width(float z) => FresnoTerrain.Width(z);
    static float Bank(float x,float z) => FresnoTerrain.Bank(x,z);
    static float Shelf(float x,float z) => FresnoTerrain.Shelf(x,z);
    static float Road(float x,float z) => FresnoTerrain.Road(x,z);
    static float Forest(float x,float z) => FresnoTerrain.Forest(x,z);
    static float Relief(float x,float z) => FresnoTerrain.Relief(x,z);
    static float Littoral(float x,float z) => FresnoTerrain.Littoral(x,z);
    float H(float x,float z) => Map.SampleHeight(x+Origin,z+Origin)*8;
    Vector3 Point(float x,float z) => new(x,H(x,z),z);
    static Color Tint(string hex) {ColorUtility.TryParseHtmlString("#"+hex,out var c); return c.linear;}
    void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
        using var intent=activity.Call<AndroidJavaObject>("getIntent");
        detail=(Detail)Clamp(intent.Call<int>("getIntExtra","detail",(int)detail),0,2);
#endif
        if(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset source)
        {
            var pipeline=Instantiate(source);
            pipeline.mainLightShadowmapResolution=1024 << (int)detail;
            pipeline.shadowDistance=refined?shadowRange:64;
            pipeline.renderScale=detail==Detail.Low?.78f:1;
            QualitySettings.renderPipeline=pipeline;
        }
        Application.targetFrameRate=60;
        Generate();
        Debug.Log($"Valley ready {detail} {Screen.width}x{Screen.height}");
    }
    public Camera Generate()
    {
        var state=Random.state;
        Random.InitState(743);
        eye=new GameObject("RTS").AddComponent<Camera>();
        eye.orthographic=true;
        eye.transform.rotation=Quaternion.Euler(39,0,0);
        Aim();
        var sun=new GameObject("Afternoon").AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.Euler(refined?42f:48f,refined?41f:38f,0);
        sun.color=refined?new Color(1f,.84f,.64f):new Color(1,.89f,.72f);
        sun.intensity=refined?1.63f:1.35f;
        sun.shadows=detail==Detail.Low?LightShadows.Hard:LightShadows.Soft;
        sun.shadowStrength=refined?.80f:.68f;
        sun.shadowBias=.04f;
        sun.shadowNormalBias=.24f;
        RenderSettings.sun=sun;
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.64f,.69f,.8f);
        // Vale/Surface uses a two-colour hemisphere fill so undersides stay warm
        // while upward faces pick up cooler sky light.
        Shader.SetGlobalColor("_ValleyAmbientSky",new Color(.24f,.30f,.39f,1f));
        Shader.SetGlobalColor("_ValleyAmbientGround",new Color(.135f,.119f,.112f,1f));
        var volume=eye.gameObject.AddComponent<Volume>();
        volume.isGlobal=true;
        var profile=ScriptableObject.CreateInstance<VolumeProfile>();
        volume.sharedProfile=profile;
        var grade=profile.Add<ColorAdjustments>();
        grade.contrast.Override(refined?16:6);
        grade.saturation.Override(refined?-3:-7);
        if(refined)
        {
            grade.postExposure.Override(-.06f);
            var tone=profile.Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);
            var white=profile.Add<WhiteBalance>();
            white.temperature.Override(4f);
            white.tint.Override(1f);
            var split=profile.Add<SplitToning>();
            split.shadows.Override(new Color(.84f,.92f,1.00f));
            split.highlights.Override(new Color(1.00f,.95f,.86f));
            split.balance.Override(4f);
            var vignette=profile.Add<Vignette>();
            vignette.intensity.Override(.15f);
            vignette.smoothness.Override(.42f);
        }
        var glow=profile.Add<Bloom>();
        glow.intensity.Override(refined?(detail==Detail.High?.16f:.10f):(detail==Detail.High?.14f:.08f));
        glow.threshold.Override(refined?.98f:1.05f);
        eye.GetUniversalAdditionalCameraData().renderPostProcessing=detail!=Detail.Low;
        RenderSettings.fog=true;
        RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogStartDistance=44;
        RenderSettings.fogEndDistance=168;
        RenderSettings.fogColor=new Color(.68f,.72f,.77f);
        BuildLandscape();
        Random.state=state;
        return eye;
    }
    void BuildLandscape()
    {
        ground=new Material(surface);
        ground.SetTexture("_NormalTile",refined?FlowNormals():NormalTile());
        ground.mainTexture=Resources.Load<Texture2D>("GroundTiles/Tile_Grass_2");
        ground.SetTexture("_Stone",Resources.Load<Texture2D>("GroundTiles/Tile_RockyDirt_1"));
        ground.SetTexture("_Loam",Resources.Load<Texture2D>("GroundTiles/Tile_ForestFloor_4"));
        if(refined)
        {
            ground.SetTexture("_Moss",ValleyTexture("Moss"));
            ground.SetTexture("_RockDetail",ValleyTexture("RockDetail"));
            ground.SetTexture("_Cobble",ValleyTexture("Cobble"));
        }
        if(QuarryEnabled) Mineral(ground);
        TerrainMesh();
        if(laboratory) ArtStudy(); else Populate();
        Atmosphere();
    }
    partial void Populate();
    void TerrainMesh()
    {
        if (!match) Map=new MapData(96,96);
        if (!match)
        for(int i=0;i<96;i++)
        for(int j=0;j<96;j++)
        {
            float x=i-Origin+.5f,z=j-Origin+.5f;
            Map.Heights[i,j]=(refined?Littoral(x,z):Relief(x,z))/8;
            Map.Tiles[i,j]=Bank(x,z)<.65f?TileType.River:
                Abs(Relief(x,z+.5f)-Relief(x,z-.5f))>.8f ||
                Abs(Relief(x+.5f,z)-Relief(x-.5f,z))>.8f?TileType.Cliff:TileType.Grass;
        }
        int n=match?417:241;
        var mesh=new Mesh{name="Valley floor"};
        if(match) mesh.indexFormat=IndexFormat.UInt32;
        var positions=new Vector3[n*n];
        var colors=new Color[n*n];
        var uv=new Vector2[n*n];
        var tris=new int[(n-1)*(n-1)*6];
        int t=0;
        for(int j=0;j<n;j++)
        for(int i=0;i<n;i++)
        {
            int k=j*n+i;
            float x=FloorCoordinate(i),z=FloorCoordinate(j);
            positions[k]=Point(x,z);
            float grit=Noise(2*x,2*z), bank=Bank(x,z);
            float path=S(refined?1.32f:1.1f,refined?.25f:.42f,Road(x,z)+S(3,6,x)+Shelf(x,z)+(refined?.83f:.45f)*(grit-.5f));
            colors[k]=new Color(path,Forest(x,z),S(1.65f,0,bank),S(2,0,Abs(z+2))*path);
            uv[k]=new Vector2(x,z);
            if(i==0||j==0) continue;
            tris[t++]=k-n-1;tris[t++]=k-1;tris[t++]=k;
            tris[t++]=k;tris[t++]=k-n;tris[t++]=k-n-1;
        }
        mesh.vertices=positions; mesh.colors=colors;mesh.uv=uv;mesh.triangles=tris;
        mesh.RecalculateNormals();
        var floor=Show(mesh,ground);
        floor.AddComponent<MeshCollider>().sharedMesh=mesh;
        if(match) { floor.tag="Ground"; floor.layer=LayerMask.NameToLayer("Ground"); }
    }
    GameObject Show(Mesh mesh,Material mat)
    {
        var go=new GameObject(mesh.name);
        go.transform.SetParent(transform,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial=mat;
        return go;
    }
    void Aim()
    {
        focus.x=Clamp(focus.x,-6,6);focus.z=Clamp(focus.z,-6,6);
        eye.orthographicSize=zoom=Clamp(zoom,5,Min(13,29/eye.aspect));
        eye.transform.position=focus-eye.transform.forward*42;
    }
    void Update()
    {
        Vector2 delta=default;
        var touch=Touchscreen.current;
        if(touch!=null && touch.touches[1].press.isPressed && touch.touches[0].press.isPressed)
        {
            var a=touch.touches[0];var b=touch.touches[1];
            var d=a.position.ReadValue()-b.position.ReadValue();
            delta=(a.delta.ReadValue()+b.delta.ReadValue())*.5f;
            zoom*=Clamp((d-a.delta.ReadValue()+b.delta.ReadValue()).magnitude/Max(1,d.magnitude),.9f,1.1f);
        }
        else if(!Application.isMobilePlatform && Mouse.current is Mouse mouse)
        {
            if(mouse.middleButton.isPressed) delta=mouse.delta.ReadValue();
            zoom-=mouse.scroll.ReadValue().y*.005f;
        }
        focus-=new Vector3(delta.x,0,delta.y/.629f)*(2*zoom/Screen.height);
        Aim();
    }
}

