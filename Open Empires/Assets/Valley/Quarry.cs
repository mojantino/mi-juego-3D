using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

public partial class ValleyPilot
{
    public bool laboratory;
    bool QuarryEnabled => refined;
    readonly Mesh[,] slabs=new Mesh[12,2];
    Mesh Slab(int i,int lod)
    {
        if(!slabs[i,lod])
            slabs[i,lod]=Resources.Load<GameObject>($"Talus/Bed{i}_{lod}").GetComponentInChildren<MeshFilter>().sharedMesh;
        return slabs[i,lod];
    }
    void Mineral(Material m)
    {
        m.SetTexture("_RockDetail",Resources.Load<Texture2D>("Talus/Ochre"));
        m.SetTexture("_RockNormal",Resources.Load<Texture2D>("Talus/Relief"));
        m.SetTexture("_Moss",Resources.Load<Texture2D>("Talus/Lichen"));
        m.SetFloat("_Quarry",1);
    }
    void Faults()
    {
        var old=state;
        InitState(473);
        for(float x=-26;x<26;)
        {
            float span=Range(1.03f,2.78f);
            float mid=x+span*.5f;
            x+=span;
            float lip=EdgeZ(mid);
            if(Bank(mid,lip)<.85f) continue;
            float foot=H(mid,lip-1.66f)-.15f;
            float crest=H(mid,lip+1.12f);
            float height=Max(1,crest-foot+Range(-.44f,.56f));
            var p=new Vector3(mid,foot,lip-.11f+Range(-.25f,.2f));
            var block=Show(Slab(Range(0,6),detail==Detail.Low?1:0),StoneMaterial());
            block.transform.SetPositionAndRotation(p,Quaternion.Euler(Range(-7f,6f),Range(-19f,19f),Range(-9f,10f)));
            block.transform.localScale=new Vector3(span*.63f,height,Range(1.24f,1.66f));
            Shadow(Point(mid,lip-1.42f),span*1.22f,.86f);
            // Lower benches bridge the gap to the slope without a row of boulders.
            if(value<.77f)
            {
                var bench=Show(Slab(Range(0,6),1),StoneMaterial());
                bench.transform.SetPositionAndRotation(p+new Vector3(span*.24f,-.21f,-.75f),Quaternion.Euler(0,Range(-22f,22f),0));
                bench.transform.localScale=new Vector3(span*Range(.23f,.58f),height*Range(.32f,.74f),.86f);
            }
            var saved=state;
            for(int j=0;j<7;j++)
            {
                var root=p+new Vector3(Range(-.39f,.39f)*span,height*.925f,-1.03f);
                var dir=Vector3.back*.39f-Up*Range(.21f,.85f);
                if(j%3==0)
                {
                    for(int t=0;t<4;t++)
                    {
                        var shoot=Radial(t*1.73f+j);
                        brush.Card(root-Up*.16f,Radial(t*1.73f+j+PI*.5f)*.38f,
                            shoot*.48f+Up*.57f,Tint(j==3?"bfa33b":"809735"));
                    }
                }
                for(int s=0;s<11;s++)
                {
                    float t=s*.091f;
                    var a=root+dir*t+Radial(s)*.062f;
                    var leaf=Color.Lerp(Tint("526a19"),Tint("b0ae29"),value);
                    understory.Bow(a,a+Radial(s*2.3f)*.16f+Up*.11f,Radial(s*2.3f+PI*.5f)*.086f,leaf);
                }
            }
            state=saved;
            for(int j=0;j<5;j++)
            {
                var a=p+new Vector3(Range(-.38f,.38f)*span,height*.95f,-.92f);
                for(int k=0;k<8;k++)
                    understory.Blade(a,a+Radial(k)*.19f+Up*Range(.08f,.30f),Radial(k+PI*.5f)*.045f,Tint("95a537"));
            }
        }
        state=old;
    }
    void ArtStudy()
    {
        Faults();
        for(int i=0;i<6;i++) Outcrop(Point(i*1.54f-6,3),.68f,.78f);
        Tree(Point(-9,-4),0,4.7f);
        Tree(Point(-6,-4),2,3.7f);
        Meadow();
        Sward();
        RiverGarden();
        ShowHabitats();
        River();
    }
}
