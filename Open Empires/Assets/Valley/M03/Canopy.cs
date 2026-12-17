using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

public partial class ValleyPilot
{
    public bool refined;
    [Range(48,85)] public float shadowRange=60;
    readonly Dictionary<int,Mesh[]> treeLibrary=new();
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

    Mesh[] Sapling(int variant,bool cheap)
    {
        int key=variant+(cheap?16:0);
        if(treeLibrary.TryGetValue(key,out var meshes)) return meshes;
        var saved=state;
        InitState(1931+variant);
        int species=variant%4;
        bool fir=species==2;
        bool pine=species==3;
        bool broadleaf=species<2;
        Color leaf=Tint(new[]{"7fa847","c78f38","73944c","92a64c"}[species])*Range(.88f,1.14f);
        Color trunk=Tint("b99b76");
        var stems=new ValleyBatch();
        var crown=new ValleyBatch();

        Color Shade(Color c,float amount)
        {
            c.r*=amount;c.g*=amount;c.b*=amount;c.a=1f;return c;
        }

        void RootFlare(int sides)
        {
            for(int j=0;j<sides;j++)
            {
                float a=j*2.399f+variant*1.7f+Range(-.32f,.32f);
                Vector3 outwards=Radial(a);
                stems.Limb(Up*Range(.04f,.11f),outwards*Range(.11f,.19f)-Up*Range(.03f,.07f),
                    .026f,.005f,Shade(trunk,Range(.68f,.86f)),5,.18f);
            }
        }

        void Cluster(Vector3 center,float size,float brightness,float yaw)
        {
            int cards=cheap?2:3;
            for(int k=0;k<cards;k++)
            {
                float a=yaw+k*(2*PI/cards)+Range(-.28f,.28f);
                Vector3 outwards=Radial(a);
                Vector3 riseDir=(Up*Range(.62f,.90f)+outwards*Range(.55f,.90f)).normalized;
                float len=size*Range(.86f,1.14f);
                Vector3 rise=riseDir*len;
                Vector3 sideBase=Vector3.Cross(Up,outwards).normalized;
                Vector3 side=Quaternion.AngleAxis(Range(-30f,30f),riseDir)*(sideBase*(len*Range(.30f,.40f)));
                crown.Card(center-rise*.36f,side,rise,Shade(leaf,brightness*Range(.88f,1.12f)));
            }
        }

        void Bough(Vector3 root,float angle,float length,float droop,float roll,float brightness)
        {
            Vector3 outwards=Radial(angle);
            Vector3 riseDir=(outwards+Up*droop).normalized;
            Vector3 rise=riseDir*length*1.14f;
            Vector3 sideBase=Vector3.Cross(Up,outwards).normalized;
            Vector3 side=Quaternion.AngleAxis(roll,riseDir)*(sideBase*(length*Range(.55f,.74f)));
            crown.Card(root,side,rise,Shade(leaf,brightness));
        }

        if(broadleaf)
        {
            Vector3 mid=Up*.17f+Radial(variant*.8f+Range(-.4f,.4f))*Range(.018f,.032f);
            Vector3 fork=Up*.33f+Radial(variant*.9f+Range(-.4f,.4f))*Range(.035f,.058f);
            stems.Limb(-Up*.04f,mid,.058f,.043f,trunk,7,.14f);
            stems.Limb(mid,fork,.043f,.028f,trunk,6,.14f);
            RootFlare(cheap?3:5);

            int limbs=cheap?3:4;
            int clustersPerLimb=cheap?2:4;
            for(int l=0;l<limbs;l++)
            {
                float a=l*(2*PI/limbs)+variant*.9f+Range(-.35f,.35f);
                Vector3 outwards=Radial(a);
                Vector3 limbEnd=Up*Range(.74f,.91f)+outwards*Range(.25f,.38f)+Radial(Range(0f,6f))*.025f;
                Vector3 limbMid=Vector3.Lerp(fork,limbEnd,.53f)+outwards*Range(-.03f,.05f)+Up*Range(-.04f,.06f);
                stems.Limb(fork,limbMid,.026f,.014f,trunk,5,.16f);
                stems.Limb(limbMid,limbEnd,.014f,.004f,Shade(trunk,.92f),4,.18f);

                for(int c=0;c<clustersPerLimb;c++)
                {
                    float t=clustersPerLimb==1?1f:Lerp(.56f,1.02f,c/(float)(clustersPerLimb-1))+Range(-.05f,.05f);
                    Vector3 center=Vector3.Lerp(limbMid,limbEnd,t)+outwards*Range(-.02f,.08f)
                        +Radial(a+PI/2)*Range(-.10f,.10f)+Up*Range(-.05f,.06f);
                    Cluster(center,Range(.30f,.39f),Range(.86f,1.08f),Range(0f,6.283f));
                }
            }

            int fillClusters=cheap?5:11;
            for(int j=0;j<fillClusters;j++)
            {
                float h=Range(.48f,.99f);
                float envelope=Sin(InverseLerp(.42f,1.02f,h)*PI);
                float maxRadius=.34f*envelope;
                float radius=maxRadius*Sqrt(value)*Range(.55f,1.05f);
                float a=Range(0f,2*PI);
                Cluster(Up*h+Radial(a)*radius,Range(.26f,.35f),Range(.82f,1.06f),Range(0f,6.283f));
            }
            if(!cheap)
            for(int j=0;j<3;j++)
            {
                float a=j*2.09f+.4f;
                Cluster(Up*Range(.86f,.95f)+Radial(a)*Range(.06f,.16f),Range(.24f,.30f),Range(.9f,1.1f),Range(0f,6.283f));
            }
        }
        else
        {
            Vector3 mid=Up*Range(.34f,.42f)+Radial(variant*.7f+Range(-.3f,.3f))*Range(.015f,.03f);
            Vector3 top=Up*Range(.92f,.96f)+Radial(variant*.5f+Range(-.3f,.3f))*Range(.02f,.04f);
            stems.Limb(-Up*.04f,mid,.055f,.034f,trunk,7,.13f);
            stems.Limb(mid,Vector3.Lerp(mid,top,.87f),.029f,.005f,trunk,6,.13f);
            RootFlare(cheap?3:5);
            if(!cheap)
            for(int j=0;j<4;j++)
            {
                float a=j*2.4f+Range(-.4f,.4f);
                float h=Range(.10f,.34f);
                stems.Limb(Up*h,Up*h+Radial(a)*Range(.07f,.15f)-Up*Range(.02f,.05f),
                    .011f,.0015f,Shade(trunk,.8f),4,.22f);
            }

            if(fir)
            {
                int levels=cheap?6:10;
                for(int l=0;l<levels;l++)
                {
                    float t=(l+.5f)/levels;
                    float rootH=Lerp(.19f,.925f,t)+Range(-.018f,.018f);
                    float len=(.36f*(1f-.86f*t)+.067f)*Range(.84f,1.13f);
                    int boughs=cheap?4:(t<.70f?6:4);
                    float offset=l*2.399f+Range(-.32f,.32f);
                    for(int b=0;b<boughs;b++)
                    {
                        float a=offset+b*2*PI/boughs+Range(-.20f,.20f);
                        Vector3 outwards=Radial(a);
                        float droop=Lerp(-.28f,.10f,t)+Range(-.07f,.07f);
                        float blen=len*Range(.86f,1.13f);
                        float bright=Lerp(.73f,1.41f,t)*Range(.86f,1.14f);
                        Bough(Up*rootH+outwards*.02f,a,blen,droop,Range(-24f,24f),bright);
                        if(!cheap&&t<.85f&&b%2==0)
                            Bough(Up*rootH+outwards*.02f,a,blen*.78f,droop,64f+Range(-16f,16f),bright*.86f);
                    }
                    if(!cheap)
                    {
                        float a=offset+Range(0f,2*PI);
                        Bough(Up*rootH,a,len*.52f,Lerp(-.18f,.15f,t),Range(-45f,45f),Lerp(.38f,.62f,t));
                    }
                }
                int spire=cheap?2:4;
                for(int j=0;j<spire;j++)
                {
                    float a=j*2*PI/spire+Range(-.4f,.4f);
                    Vector3 outwards=Radial(a);
                    Vector3 dir=(Up*Range(.88f,1.10f)+outwards*Range(.18f,.35f)).normalized;
                    float len=Range(.17f,.24f);
                    Vector3 rise=dir*len;
                    Vector3 side=Vector3.Cross(Up,outwards).normalized*(len*Range(.34f,.45f));
                    crown.Card(Up*(top.y-Range(.02f,.07f)),side,rise,Shade(leaf,Range(.9f,1.1f)));
                }
            }
            else if(pine)
            {
                int levels=cheap?4:8;
                for(int l=0;l<levels;l++)
                {
                    float t=(l+.5f)/levels;
                    float rootH=Lerp(.31f,.96f,t)+Range(-.025f,.025f);
                    float cone=1f-.66f*t;
                    float len=(.35f*cone+.068f)*Range(.80f,1.25f);
                    int boughs=cheap?3:(value<.35f?5:4);
                    float offset=l*2.1f+variant*.6f+Range(-.5f,.5f);
                    for(int b=0;b<boughs;b++)
                    {
                        if(value<.08f) continue;
                        float a=offset+b*2*PI/boughs+Range(-.32f,.32f);
                        Vector3 outwards=Radial(a);
                        float droop=Lerp(-.12f,.12f,t)+Range(-.10f,.10f);
                        float blen=len*Range(.82f,1.22f);
                        float bright=Lerp(.72f,1.36f,t)*Range(.86f,1.14f);
                        Bough(Up*rootH+outwards*.025f,a,blen,droop,Range(-30f,30f),bright);
                        if(!cheap&&value<.45f)
                            Bough(Up*rootH+outwards*.025f,a+Range(-.3f,.3f),blen*.72f,droop+.12f,
                                60f+Range(-20f,20f),bright*.86f);
                    }
                }
                int spire=cheap?2:5;
                for(int j=0;j<spire;j++)
                {
                    float a=j*2*PI/spire+Range(-.5f,.5f);
                    Vector3 outwards=Radial(a);
                    Vector3 dir=(Up*Range(.70f,.95f)+outwards*Range(.35f,.60f)).normalized;
                    float len=Range(.15f,.22f);
                    Vector3 side=Vector3.Cross(Up,outwards).normalized*(len*Range(.38f,.46f));
                    crown.Card(Up*(top.y-Range(.03f,.10f)),side,dir*len,Shade(leaf,Range(.86f,1.08f)));
                }
            }
        }

        state=saved;
        return treeLibrary[key]=new[]{stems.Bake("Heartwood"),crown.Bake(fir?"Boughs":pine?"Needles":"Canopy")};
    }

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
        h*=species<2?.83f:1.04f;
        Shadow(p,h*.53f,.68f);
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
    }
}
