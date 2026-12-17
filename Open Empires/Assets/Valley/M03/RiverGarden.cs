using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

public partial class ValleyPilot
{
    // Raised gravel shelves have a wet inner edge. The same profile guides plants and stones.
    static float Strand(float z,float side) =>
        .5f+.35f*Sin(.79f*z+side*2.7f)+.15f*Sin(1.71f*z-side);

    void ReedBed(float z,int side)
    {
        float x=Channel(z)+side*(Width(z)+.21f);
        for(int j=0;j<29;j++)
        {
            float a=j*2.4f, spread=Range(.05f,.51f);
            Vector3 p=Point(x+Cos(a)*spread,z+Sin(a)*spread);
            p.y=Max(-.55f,p.y)-.06f;
            float h=Range(.48f,1.21f);
            Color c=Tint(j%3==0?"b3a443":"82923d");
            var tip=p+Up*h+Radial(a)*.19f;
            for(int k=0;k<3;k++)
                understory.Blade(p,tip+Radial(k*2.1f)*.24f-Up*.24f,Radial(a+k)*.062f,c);
            if(j%4!=0) continue;
            caps.Limb(p,tip,.016f,.011f,Tint("d2b360"),4);
            caps.Limb(tip,tip+Up*.235f,.046f,.035f,Tint("c27d32"),5);
        }
        Shadow(Point(x,z),.93f,.57f);
    }

    void RiverGarden()
    {
        var saved=state;
        InitState(7653);
        for(int side=-1;side<=1;side+=2)
        {
            for(float center=-21;center<19;center+=Range(2.6f,5.2f))
            {
                if(center>5.5f&&center<10) continue;
                float r=Range(.35f,.83f);
                for(int j=0;j<8;j++)
                {
                    float z=center+Range(-1f,1f);
                    float x=Channel(z)+side*(Width(z)+Range(-.49f,.95f));
                    float size=j==0?r:r*Range(.18f,.59f);
                    var p=Point(x,z);
                    Outcrop(p,size,size*Range(.59f,1.09f));
                }
            }
            for(int j=0;j<86;j++)
            {
                float z=Range(-15f,6f);
                float x=Channel(z)+side*(Width(z)-Range(.18f,1.21f));
                var p=Point(x,z);
                float r=Range(.085f,.32f);
                if(Strand(z,side)>.4f)
                    Outcrop(p,r,r*.75f);
            }
        }
        ReedBed(4.4f,-1); ReedBed(1.15f,1); ReedBed(-3.9f,-1);
        ReedBed(-8.2f,1); ReedBed(-11.8f,-1); ReedBed(-14.6f,1);
        float edge=Channel(-6)-Width(-6);
        Fallen(Point(edge-.37f,-6.1f)+Up*.15f,new Vector3(edge+1.12f,-.41f,-5.27f),.135f);
        var pads=new ValleyBatch();
        for(int j=0;j<18;j++)
        {
            var p=new Vector3(Channel(-10.2f)-.8f,-.345f,-10.2f)+Radial(j*2.4f)*Range(.12f,1.15f);
            float r=Range(.09f,.24f);
            pads.Limb(p,p+Up*.011f,r,r,Tint(j%2==0?"769534":"a7aa3c"),10,.028f);
            if(j%5==0) for(int k=0;k<8;k++)
                caps.Blade(p+Up*.02f,p+Radial(k*.785f)*.135f+Up*.105f,Radial(k*.785f+1.57f)*.064f,Tint("ff9fca"));
        }
        Show(pads.Bake("Lily pool"),Paint(Texture2D.whiteTexture,1));
        state=saved;
    }
}
