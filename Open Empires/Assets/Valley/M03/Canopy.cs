using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

public partial class ValleyPilot
{
    public bool refined;
    [Range(48,85)] public float shadowRange=60;
    readonly Dictionary<int,Mesh[]> treeLibrary=new();
    Material leaves, needles, bark;

    // Each texture is a whole spray. Small tapered strokes overlap along lateral twigs.
    static Texture2D BranchTexture(bool fir)
    {
        const int n=256;
        var pixels=new Color32[n*n];
        void Stroke(Vector2 a,Vector2 b,float radius,float shade)
        {
            Vector2 d=b-a;
            int steps=CeilToInt(d.magnitude);
            if(steps==0) return;
            Vector2 side=new Vector2(-d.y,d.x).normalized;
            for(int j=0;j<=steps;j++)
            {
                float t=j/(float)steps;
                float r=radius*Sqrt(4*t*(1-t));
                for(float k=-r;k<=r;k+=.75f)
                {
                    Vector2 q=a+d*t+side*k;
                    if(q.x<1||q.y<1||q.x>=255||q.y>=255) continue;
                    float l=shade*(k<0?.77f:1)*(.78f+.22f*t);
                    pixels[(int)q.y*n+(int)q.x]=new Color(l,l,l,1);
                }
            }
        }
        var start=new Vector2(128,8);
        for(int j=0;j<36;j++)
        {
            float t=j/36f;
            Vector2 a=start+new Vector2(8*Sin(t*4),t*200);
            Vector2 b=a+new Vector2((j%2==0?1:-1)*Range(68f,109f)*(fir?1-t*.88f:Sin(.45f+t*2.52f)),Range(21f,52f));
            Stroke(a,b,1.9f,.42f);
            for(int m=0;m<36;m++)
            {
                Vector2 c=Vector2.Lerp(a,b,value)+insideUnitCircle*(fir?4:17);
                float angle=Range(-1.6f,1.6f);
                Vector2 end=c+new Vector2(Sin(angle),Cos(angle))*Range(8f,23f);
                Stroke(c,end,fir?2.2f:5.2f,Range(.46f,1.16f));
            }
        }
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,true){wrapMode=TextureWrapMode.Clamp};
        tex.SetPixels32(pixels);tex.Apply(true,true);return tex;
    }

    Mesh[] Sapling(int variant,bool cheap)
    {
        int key=variant+(cheap?16:0);
        if(treeLibrary.TryGetValue(key,out var meshes)) return meshes;
        var saved=state;
        InitState(1931+variant);
        int species=variant%4;
        bool fir=species>=2;
        Color leaf=Tint(new[]{"93bc51","d4a044","55866c","749745"}[species])*Range(.9f,1.32f);
        Color trunk=Tint("ac8053");
        var stems=new ValleyBatch();
        var crown=new ValleyBatch();
        Vector3 fork=Up*.34f+Radial(variant)*.038f;
        stems.Limb(-Up*.04f,fork,.065f,.038f,trunk);
        stems.Limb(fork,Up*(fir?.88f:.76f),.039f,.006f,trunk);
        if(!cheap) for(int j=0;j<6;j++)
            stems.Limb(Up*.11f,Radial(j*2.4f)*Range(.13f,.24f)-Up*.027f,.036f,.009f,trunk,5);
        int count=fir?45:23;
        for(int j=0;j<count;j++)
        {
            float t=(float)j/count;
            float a=j*2.4f+Range(-.21f,.21f);
            Vector3 outwards=Radial(a), side=Radial(a+PI/2);
            float spread=Range(.8f,1.12f);
            if(fir)
            {
                float width=(species==2?.29f:.36f)*(1-.91f*t)*spread;
                Vector3 root=Up*Lerp(species==2?.24f:.41f,1,t);
                Vector3 tip=outwards*width+Up*(.11f*t-.088f);
                if(cheap && j%3==0) continue;
                crown.Card(root,side*(width*.66f+.022f),tip*1.12f,leaf*(.61f+.69f*t));
                if(!cheap) crown.Card(root+tip*.24f,side*(width*.41f+.016f),tip*.82f+Up*.089f,leaf*(.72f+.74f*t));
            }
            else
            {
                float w=(species==0?.32f:.24f)*spread*S(1,.48f,t);
                var center=Up*(.425f+.51f*t)+outwards*w;
                if(cheap && j%3==0) continue;
                if(!cheap) stems.Limb(fork,center,.018f,.004f,trunk,4);
                for(int k=0;k<(cheap?2:4);k++)
                {
                    float phi=a+k*1.57f+.31f*Sin(5*j+variant);
                    var slope=(Up*(.57f+.24f*Sin(j+k))+Radial(phi)*.86f)*(cheap?.37f:.35f);
                    crown.Card(center-slope*.39f,Radial(phi+PI*.5f)*(cheap?.224f:.19f),slope,leaf*(.52f+.79f*t));
                }
            }
        }
        state=saved;
        return treeLibrary[key]=new[]{stems.Bake("Heartwood"),crown.Bake(fir?"Boughs":"Canopy")};
    }

    void Plant(Vector3 p,int species,float h)
    {
        if(!leaves)
        {
            var saved=state;
            leaves=Paint(BranchTexture(false),2);
            needles=Paint(BranchTexture(true),2);
            bark=Paint(ground.GetTexture("_Loam"),1);
            leaves.enableInstancing=needles.enableInstancing=bark.enableInstancing=true;
            state=saved;
        }
        int variant=species+4*Range(0,3);
        h*=species<2?.83f:1.04f;
        Shadow(p,h*.53f,.68f);
        Shadow(p+new Vector3(.9f,0,.8f),h*.68f,.4f);
        var group=new GameObject("Woodland").AddComponent<LODGroup>();
        group.transform.SetParent(transform,false);
        Renderer[] Level(bool cheap)
        {
            var pair=Sapling(variant,cheap);
            var stem=Show(pair[0],bark);
            var foliage=Show(pair[1],species>=2?needles:leaves);
            stem.transform.SetParent(group.transform,false);
            foliage.transform.SetParent(group.transform,false);
            return new Renderer[]{stem.GetComponent<Renderer>(),foliage.GetComponent<Renderer>()};
        }
        group.SetLODs(new[]{new LOD(detail==Detail.Low?.31f:.171f,Level(false)),new LOD(.034f,Level(true))});
        group.RecalculateBounds();
        group.transform.SetPositionAndRotation(p,Quaternion.Euler(Range(-6f,6f),Range(0,360),Range(-5f,5f)));
        group.transform.localScale=Vector3.one*h;
    }
}
