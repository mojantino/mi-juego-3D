using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

public partial class ValleyPilot
{
    void Meadow(float offset=0)
    {
        var blades=new ValleyBatch();
        var litter=new ValleyBatch();
        var ferns=new ValleyBatch();
        int q=(int)detail;
        for(int j=0;j<1450+950*q;j++)
        {
            float x=Range(-20f,20f),z=Range(-16f,14f)+offset;
            if(offset!=0 && Abs(x+5)<3 && Abs(z+43)<3) continue;
            float verge=Road(x,z);
            if(verge<.83f||Bank(x,z)<.27f||Abs(z)<2.35f&&Abs(x)<4.4f) continue;
            float density=Noise(x*.74f,z*.74f);
            Vector3 p=Point(x,z);
            if(j%6==0)
            {
                for(int k=0;k<4;k++)
                {
                    Vector3 pos=Point(x+Range(-.4f,.4f),z+Range(-.4f,.4f))+Up*.022f;
                    Vector3 dir=Radial(j+k);
                    Color color=Forest(x,z)>.4f?Tint("ba823b"):Tint("beaa7b");
                    litter.Card(pos,dir*.045f,Radial(j+k+PI*.5f)*Range(.06f,.15f)+Up*.02f,color);
                }
            }
            if(density<.39f) continue;
            bool blooms=j%14==0;
            bool tiny=j%23==0;
            Color petal=Tint(value<.46f?"ff6628":"ffecab")*1.65f;
            Color tinyPetal=Tint(j%2==0?"edd267":"b3a2e5")*1.45f;
            float size=Range(.12f,.35f)*(Bank(x,z)<1.17f?1.6f:1);
            bool dry=j%13==0;
            Color green=Color.Lerp(Tint(dry?"948b4b":"5c8733"),Tint(dry?"c6b96a":"b6b85b"),value*.72f);
            for(int k=0;k<9;k++)
            {
                Vector3 root=Point(x+Range(-.25f,.25f),z+Range(-.23f,.23f))-Up*.026f;
                Vector3 tip=root+Up*size*Range(.66f,1.26f)+Radial(k*2.4f)*size*.41f;
                Color bladeColor=green*(.88f+.22f*(.5f+.5f*Sin(k*1.9f+j*.63f)));
                blades.Blade(root,tip,Radial(k+.71f)*.029f,bladeColor);
                if(blooms && k%3==0)
                {
                    for(int t=0;t<5;t++)
                        blades.Blade(tip,tip+Radial(t*1.257f)*.095f+Up*.04f,Radial(t*1.257f+1.57f)*.045f,petal);
                }
                if(tiny && k%2==0)
                {
                    for(int t=0;t<5;t++)
                        blades.Blade(tip,tip+Radial(t*1.257f)*.060f+Up*.025f,Radial(t*1.257f+1.57f)*.028f,tinyPetal);
                }
            }
            // A few taller, dry-tipped tufts and grass seed heads break the
            // meadow into clumps without adding another random pass.
            if(j%19==0)
            {
                float bankScale=Bank(x,z)<1.17f?1.25f:1f;
                for(int k=0;k<7;k++)
                {
                    float a=k*2.39f+x*.71f+z*.37f;
                    float h=(.36f+.30f*(.5f+.5f*Sin(j*1.7f+k*2.1f)))*bankScale;
                    Vector3 basePos=p+Radial(a)*.05f-Up*.02f;
                    Vector3 tip=basePos+Up*h+Radial(a)*h*.26f;
                    Color c=Color.Lerp(Tint("4e7a2c"),Tint("b4b058"),.5f+.5f*Sin(j*.7f+k*1.3f));
                    blades.Blade(basePos,tip,Radial(k+.71f)*.022f,c);
                }
                for(int k=0;k<2;k++)
                {
                    float a=k*2.1f+1.3f+x*.3f+z*.5f;
                    float h=(.62f+.25f*(.5f+.5f*Sin(j*1.3f+k*2.7f)))*bankScale;
                    Vector3 b0=p+Radial(a)*.05f-Up*.02f;
                    Vector3 top=b0+Up*h+Radial(a)*h*.14f;
                    blades.Blade(b0,top,Radial(a+PI*.5f)*.011f,Tint("6d893a"));
                    for(int m=0;m<3;m++)
                    {
                        float phase=m*2.1f+a;
                        blades.Blade(top,top+Up*.15f+Radial(a)*.02f+Radial(phase)*.03f,
                            Radial(phase+PI*.5f)*.014f,Tint("c2aa62"));
                    }
                }
            }
            if(j%33==0 && Forest(x,z)>.14f)
            {
                for(int k=0;k<7;k++)
                {
                    float wobble=.18f*Sin(x*1.9f+z*1.3f+k*2.1f);
                    var dir=Radial(k*.90f+wobble);
                    float variation=.5f+.5f*Sin(k*1.7f+x*.8f+z*1.1f);
                    float length=Lerp(.40f,.62f,variation);
                    Vector3 rise=(Up*.66f+dir*.75f).normalized*length;
                    Vector3 side=Vector3.Cross(Up,dir).normalized*(.15f+.045f*variation);
                    ferns.Card(p-Up*.02f+dir*.02f,side,rise,
                        Tint(k%3==0?"6f9a42":"7ba545")*Lerp(.86f,1.08f,variation));
                }
            }
        }
        Show(blades.Bake("Meadow"),Paint(Texture2D.whiteTexture,5));
        Show(litter.Bake("Leaf litter"),Paint(Texture2D.whiteTexture,1));
        Texture2D fernSpray=ValleyTexture("FernFrond");
        Show(ferns.Bake("Ferns"),Paint(fernSpray?fernSpray:Spray(true),2));
    }
}
