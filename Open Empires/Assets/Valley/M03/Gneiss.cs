using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

public partial class ValleyPilot
{
    public Mesh[] crags;
    Material stone;
    readonly Color32[] contacts=new Color32[256*256];

    void Outcrop(Vector3 p,float radius,float height)
    {
        if(!stone)
        {
            stone=Paint(ground.GetTexture("_Stone"),4);
            stone.SetTexture("_NormalTile",ground.GetTexture("_NormalTile"));
            stone.SetTexture("_Loam",ground.mainTexture);
            stone.enableInstancing=true;
        }
        var model=crags[Range(0,crags.Length)];
        var go=Show(model,stone);
        go.transform.SetPositionAndRotation(p,Quaternion.Euler(Range(-12f,12f),Range(0,360),Range(-9f,9f)));
        go.transform.localScale=new Vector3(radius,height,radius*Range(.78f,1.3f));
        Shadow(p,radius*1.78f,.72f);
        if(Abs(Bank(p.x,p.z))>radius+1) return;
        // Project the footprint into a small flow-contact field for the river shader.
        int x=RoundToInt(128+p.x*6),z=RoundToInt(128+p.z*6),r=CeilToInt(radius*6+3);
        for(int j=Max(0,z-r);j<=Min(255,z+r);j++)
        for(int i=Max(0,x-r);i<=Min(255,x+r);i++)
        {
            float d=Sqrt((x-i)*(x-i)+(z-j)*(z-j))/6;
            int k=j*256+i;
            contacts[k].r=(byte)Max(contacts[k].r,255*S(radius+.44f,radius*.57f,d));
        }
    }

    void Escarpment()
    {
        for(float x=-25;x<25;x+=Range(.81f,1.82f))
        {
            float z=Range(6.28f,7.33f)+S(4,1,Abs(x+5))*1.12f;
            float r=Range(1.18f,2.38f);
            if(Bank(x,z)<r*.82f) continue;
            float height=H(x,10.5f)-H(x,z);
            var p=Point(x,z);
            float ledge=Max(1,height+Range(-.62f,.34f));
            Outcrop(p,r*1.16f,ledge*.58f);
            Outcrop(p+new Vector3(.26f,ledge*.51f,.51f),r*1.12f,ledge*.46f);
            if(value<.61f) Outcrop(p+new Vector3(-.2f,ledge*.87f,.88f),r*.96f,ledge*.28f);
            for(int j=0;j<4;j++)
            {
                float xx=x+Range(-r,r),zz=z-Range(.55f,1.38f);
                if(Bank(xx,zz)<.12f) continue;
                float scale=Range(.25f,.93f);
                Outcrop(Point(xx,zz),scale,scale*Range(.54f,1.68f));
            }
        }
        for(int j=0;j<150;j++)
        {
            float z=Range(-20f,20f);
            float x=Channel(z)+(value<.5f?-1:1)*(Width(z)+Range(-.52f,.76f));
            float r=Range(.11f,.68f);
            var p=Point(x,z);
            if(z>7 && z<9.5f)
            {
                if(Bank(x,z)<.57f) continue;
                r*=1.33f;
            }
            Outcrop(p,r,r*Range(.54f,1.32f));
        }
        // Anchor ledges below the water line so the fall splits around uneven banks.
        var saved=state;
        for(int bank=-1;bank<=1;bank+=2)
        for(int j=0;j<5;j++)
        {
            float z=7.12f+j*.52f;
            float x=Channel(z)+bank*(Width(z)+.18f+.3f*Sin(2*j+bank));
            float height=3.25f*S(7.21f,8.48f,z)+.48f;
            float radius=.68f+.31f*Cos(3*j+bank);
            Outcrop(new Vector3(x,-.51f,z),radius*1.14f,height*.68f);
            Outcrop(new Vector3(x+bank*.12f,height*.51f-.51f,z),radius,height*.53f);
        }
        state=saved;
        for(int j=0;j<48;j++)
        {
            float z=Range(9.4f,14),x=Range(-12f,4f);
            Outcrop(Point(x,z),Range(1.4f,3.2f),Range(.65f,2.15f));
        }
    }
}
