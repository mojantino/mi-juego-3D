using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

public partial class ValleyPilot
{
    public bool refined;
    [Range(48,85)] public float shadowRange=60;
    Material leaves, needles, pineNeedles, bark;

    static Texture2D ValleyTexture(string file)
    {
        return Resources.Load<Texture2D>("Valley/" + file);
    }

    // Fallback card spray for checkouts without the rendered Resources textures.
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

    Mesh[] Sapling(int variant,bool cheap) => ValleyTreeFactory.Build(variant,cheap);

    void Plant(Vector3 p,int species,float h)
    {
        if(!leaves)
        {
            var saved=state;
            // The 1024px cards are rendered offline by tools/render-foliage.py.
            // BranchTexture remains the fallback for checkouts without the Resources.
            leaves=Paint(ValleyTexture("CanopyBroadleaf") ?? BranchTexture(false),2);
            needles=Paint(ValleyTexture("CanopyFir") ?? BranchTexture(true),7);
            pineNeedles=Paint(ValleyTexture("CanopyPine") ?? BranchTexture(true),7);
            bark=Paint(ValleyTexture("Bark") ?? ground.GetTexture("_Loam"),6);
            leaves.enableInstancing=needles.enableInstancing=pineNeedles.enableInstancing=bark.enableInstancing=true;
            state=saved;
        }
        int variant=species+4*Range(0,3);
        h*=species<2?.83f:1.09f;
        Shadow(p,h*.45f,.86f);
        Shadow(p+new Vector3(.9f,0,.8f),h*.68f,.4f);
        var group=new GameObject("Woodland").AddComponent<LODGroup>();
        group.transform.SetParent(transform,false);
        Renderer[] Level(bool cheap)
        {
            var pair=Sapling(variant,cheap);
            var stem=Show(pair[0],bark);
            var foliage=Show(pair[1],species==2?needles:species==3?pineNeedles:leaves);
            stem.transform.SetParent(group.transform,false);
            foliage.transform.SetParent(group.transform,false);
            return new Renderer[]{stem.GetComponent<Renderer>(),foliage.GetComponent<Renderer>()};
        }
        // The improved LOD0 now stays in use through the maximum RTS zoom for
        // medium/high quality; the low profile keeps the cheaper far LOD.
        group.SetLODs(new[]{new LOD(detail==Detail.Low?.31f:.15f,Level(false)),new LOD(.034f,Level(true))});
        group.RecalculateBounds();
        group.transform.SetPositionAndRotation(p,Quaternion.Euler(Range(-6f,6f),Range(0,360),Range(-5f,5f)));
        group.transform.localScale=Vector3.one*h;
        if(match && p.x<Channel(p.z) && p.z<5 && p.x>-29 && p.z>-53)
        {
            var tile=Map.Tiles[FloorToInt(p.x)+Origin,FloorToInt(p.z)+Origin];
            if(tile!=OpenEmpires.TileType.Cliff && tile!=OpenEmpires.TileType.River)
                group.gameObject.SetActive(false);
        }
    }
}
