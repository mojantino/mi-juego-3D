using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

public partial class ValleyPilot
{
    void Meadow()
    {
        var blades=new ValleyBatch();
        var litter=new ValleyBatch();
        int q=(int)detail;
        for(int j=0;j<1450+950*q;j++)
        {
            float x=Range(-20f,20f),z=Range(-16f,14f);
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
            Color petal=Tint(value<.46f?"ff6628":"ffecab")*1.65f;
            float size=Range(.12f,.35f)*(Bank(x,z)<1.17f?1.6f:1);
            Color green=Color.Lerp(Tint("6a9837"),Tint("d3c762"),value*.81f);
            for(int k=0;k<9;k++)
            {
                Vector3 root=Point(x+Range(-.25f,.25f),z+Range(-.23f,.23f))-Up*.026f;
                Vector3 tip=root+Up*size*Range(.66f,1.26f)+Radial(k*2.4f)*size*.41f;
                blades.Blade(root,tip,Radial(k+.71f)*.029f,green);
                if(blooms && k%3==0)
                {
                    for(int t=0;t<5;t++)
                        blades.Blade(tip,tip+Radial(t*1.257f)*.095f+Up*.04f,Radial(t*1.257f+1.57f)*.045f,petal);
                }
            }
            if(j%33==0 && Forest(x,z)>.14f)
            {
                for(int k=0;k<7;k++)
                {
                    var dir=Radial(k*.90f);
                    var across=Radial(k*.90f+PI*.5f);
                    for(int s=1;s<9;s++)
                    {
                        float t=s*.11f;
                        Vector3 axis=p+Up*(.5f*Sin(t*2.6f))+dir*t*.61f;
                        for(int sign=-1;sign<=1;sign+=2)
                            blades.Blade(axis,axis+across*(sign*.18f*(1-t))+dir*.14f,dir*.043f,Tint("89be43"));
                    }
                }
            }
        }
        Show(blades.Bake("Meadow and ferns"),Paint(Texture2D.whiteTexture,5));
        Show(litter.Bake("Leaf litter"),Paint(Texture2D.whiteTexture,1));
    }
}
