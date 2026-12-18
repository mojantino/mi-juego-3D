using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Random;
public partial class ValleyPilot
{
    void Sward(int offset=0)
    {
        var old=state;
        InitState(1735-offset);
        var mat=Paint(Texture2D.whiteTexture,5);
        Color green=Tint("829334"),hay=Tint("cdad53"),lime=Tint("afb838");
        for(int tile=0;tile<12;tile++)
        {
            var bed=new ValleyBatch();
            for(int j=0;j<620+310*(int)detail;j++)
            {
                float x=(tile%4-2)*9+value*9,z=(tile/4-2)*9+value*9+offset;
                if(match && Mathf.Abs(x+5)<3 && Mathf.Abs(z+43)<3) continue;
                if(Bank(x,z)<.31f || Road(x,z)<.73f || Shelf(x,z)>.05f ||
                    Abs(x)<3.15f&&Abs(z)<2.33f || Abs(x+5)<2.56f&&Abs(z-.6f)<2 ||
                    Abs(x-1)<1.32f&&Abs(z-2)<1.21f || Abs(x+7)<1.1f&&Abs(z+5)<1.1f) continue;
                float field=Noise(x*.48f,z*.48f)*.7f+.3f*Noise(x*1.42f,z*1.42f);
                if(field<.34f || value>field*1.6f) continue;
                float h=Range(.12f,.33f)*S(.26f,.58f,field);
                var color=Color.Lerp(green,Noise(x*.37f,z*.27f)>.56f?hay:lime,value);
                var p=Point(x,z)-Up*.027f;
                for(int k=0;k<8;k++)
                {
                    float angle=k*2.4f+value;
                    var dir=Radial(angle);
                    var root=p+dir*Range(.01f,.14f);
                    var tip=root+Up*h*Range(.58f,1.46f)+dir*h*.62f;
                    var width=Radial(angle+1.57f)*Range(.016f,.038f);
                    if(detail==Detail.Low) bed.Blade(root,tip,width,color);
                    else bed.Bow(root,tip,width,color);
                }
                if(j%53!=0) continue;
                for(int k=0;k<6;k++)
                {
                    var dir=Radial(k);
                    var side=Radial(k+PI*.5f);
                    for(int t=1;t<=7;t++)
                    {
                        float f=t/8f;
                        var root=p+dir*.54f*f+Up*(.44f*Sin(f*2.4f));
                        for(int sign=-1;sign<=1;sign+=2)
                            bed.Blade(root,root+side*sign*(.19f-.14f*f)+dir*.09f,dir*.037f,green*1.32f);
                    }
                }
            }
            Show(bed.Bake("Grassland "+tile),mat).GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        state=old;
    }
}
