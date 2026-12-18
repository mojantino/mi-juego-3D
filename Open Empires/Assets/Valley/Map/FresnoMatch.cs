using OpenEmpires;
using UnityEngine;
using System.Collections.Generic;

public partial class ValleyPilot
{
    bool match;
    float FloorCoordinate(int index)
    {
        if(!match) return index*.25f-30;
        // Keep the pilot lattice intact, then extend the apron beyond camera bounds.
        int d=index-208;
        return Mathf.Abs(d)<=120?d*.25f:Mathf.Sign(d)*(30+(Mathf.Abs(d)-120)*.75f);
    }

    // Continue the same meadow, woodland and river into the opponent's half.
    void SouthValley()
    {
        var saved=Random.state;
        Random.InitState(739);
        Meadow(-30);
        Meadow(-60);
        Sward(-27);
        Sward(-54);
        for(int i=0;i<680;i++)
        {
            float x=Random.Range(-45f,35f),z=Random.Range(-69f,16f);
            if(Mathf.Abs(x)<20 && z>-17 || Bank(x,z)<1.1f || Noise(x*.21f,z*.21f)<.36f) continue;
            if(x<Channel(z) && x>-29 && z>-53 && z<4) continue;
            Tree(Point(x,z),Noise(x*.09f,z*.08f)>.49f?2:0,Random.Range(2.6f,5.3f));
        }
        for(float z=-19;z>-65;z-=Random.Range(2.4f,4.6f))
        {
            int side=Random.value<.5f?-1:1;
            ReedBed(z,side);
            for(int j=0;j<7;j++)
            {
                float t=z+Random.Range(-1.3f,1.3f);
                float r=Random.Range(.11f,.63f);
                Outcrop(Point(Channel(t)+side*(Width(t)+Random.Range(-.57f,.44f)),t),r,r*.83f);
            }
        }
        Random.state=saved;
    }

    public static void BuildMatch(MapRenderer renderer,MapData map,Transform parent,ValleyMapProfile profile)
    {
        const int Origin=FresnoTerrain.Origin;
        var scene=parent.gameObject.AddComponent<ValleyPilot>();
        scene.enabled=false; // Never run the standalone camera, input, or Start.
        scene.match=true;
        scene.refined=true;
        scene.detail=(Detail)(int)profile;
        scene.Map=map;
        scene.surface=Resources.Load<Shader>("Shaders/Vale");
        scene.water=Resources.Load<Shader>("Shaders/Current");
        scene.air=Resources.Load<Shader>("Shaders/Air");
        if(!scene.surface||!scene.water||!scene.air) throw new System.InvalidOperationException("Missing Valley shader");
        var saved=Random.state;
        try
        {
            Random.InitState(map.Valley.ArtSeed);
            foreach(var node in map.GetAllResourceNodes())
            {
                var p=node.Position.ToVector3()-new Vector3(Origin,0,Origin);
                scene.Shadow(p,node.Type==ResourceType.Wood?2.36f:1.72f,.81f);
            }
            foreach(var b in map.BasePositions) scene.Shadow(new Vector3(b.x+2-Origin,0,b.y+2-Origin),5.2f,.85f);
            scene.BuildLandscape();
        }
        finally { Random.state=saved; }
        parent.localPosition=new Vector3(Origin,0,Origin);
        var mats=new HashSet<Material>();
        foreach(var r in parent.GetComponentsInChildren<MeshRenderer>(true))
        {
            var m=r.sharedMaterial;
            if(m && m.shader==scene.surface && mats.Add(m))
            {
                m.SetFloat("_ValeOrigin",Origin);
                m.SetVector("_RiverProfile",map.Valley.Profile);
            }
        }
        renderer.RegisterEnvironmentMaterials(mats);
        Debug.Log($"[Fresno] Pilot terrain + Current + Talus, {mats.Count} surface materials, {map.Width} tiles");
    }
}
