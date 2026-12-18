using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

public partial class ValleyPilot
{
    readonly Color32[] shade=new Color32[512*512];
    void Shadow(Vector3 p,float radius,float strength)
    {
        int x=RoundToInt(256+p.x*8),z=RoundToInt(256+p.z*8),r=CeilToInt(radius*8);
        for(int j=Max(0,z-r);j<=Min(511,z+r);j++)
        for(int i=Max(0,x-r);i<=Min(511,x+r);i++)
        {
            float weight=1-Clamp01(((i-x)*(i-x)+(j-z)*(j-z))/(float)(r*r));
            int k=j*512+i;
            shade[k].r=(byte)Max(shade[k].r,255*weight*weight*strength);
        }
    }
    void Atmosphere()
    {
        var mask=new Texture2D(512,512,TextureFormat.RGBA32,false,true);
        if(match) mask.wrapMode=TextureWrapMode.Clamp;
        mask.SetPixels32(shade);mask.Apply(false,true);
        ground.SetTexture("_Shade",mask);
        if(detail==Detail.Low) return;
        var motes=new ValleyBatch();
        int scale=(int)detail;
        // Alpha selects the motion in Air.shader. All billboards share a draw call.
        void Particle(Vector3 p,float size,Color c,int kind)
        {
            c.a=kind;
            motes.Card(p,Vector3.right*size,new Vector3(0,1.5f,1.1f)*size,c);
        }
        for(int j=0;j<52*scale;j++)
        {
            float z=Range(6.7f,7.6f);
            Particle(new Vector3(Channel(z)+Range(-1.3f,1.3f),-.38f,z),j%3==0?.42f:.067f,Color.white,j%3==0?1:2);
            float x=Range(-14f,14f);
            z=Range(-9f,8f);
            if(Forest(x,z)>.4f) Particle(Point(x,z),.075f,Tint("e6ad3e"),3);
            if(j%4==0) Particle(Point(x*.37f,-2-.7f*Sin(.52f*x*.37f)),.19f,Tint("ebc78a"),4);
            Particle(Point(Channel(z)-Width(z)-.66f,z)+Up*.46f,.022f,Tint("fffaba"),5);
            if(j%9==0) Particle(Point(x*.36f,z)+Up*.56f,.095f,Tint("ffac38"),6);
        }
        // A wider, slower plume of mist billows out of the plunge pool.
        for(int j=0;j<7*scale;j++)
        {
            float z=Range(6.80f,7.55f);
            Particle(new Vector3(Channel(z)+Range(-1.45f,1.45f),-.34f+Range(0f,.50f),z),
                Range(.22f,.46f),new Color(.82f,.90f,.98f),1);
        }
        for(int j=0;j<3;j++) Particle(new Vector3(j*1.5f,6,j*.64f),.34f,Tint("36303a"),7);
        Show(motes.Bake("Wildlife and spray"),new Material(air)).GetComponent<MeshRenderer>()
            .shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
