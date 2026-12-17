using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

public partial class ValleyPilot
{
    readonly ValleyBatch snags=new(), understory=new(), caps=new(), brush=new();
    static bool Glade(float x,float z)
    {
        bool Opening(float a,float b,float w,float d) =>
            Square((x-a)/w)+Square((z-b)/d)<1;
        return Opening(-11.1f,-2.5f,2.4f,3.2f)||Opening(-12,-12,4,4.7f)
            ||Opening(-5,-10.6f,2.6f,3.5f)||Opening(3.2f,-11,2.6f,3.4f);
    }
    static float Square(float f)=>f*f;

    void Roots(Vector3 p,float r)
    {
        for(int i=0;i<7;i++)
        {
            var dir=Radial(i*2.4f+Range(-.3f,.3f));
            var end=p+dir*r*Range(2.4f,4.2f);
            var knee=p+dir*r*1.35f+Up*r*.53f;
            snags.Limb(p+Up*r*1.8f,knee,r*.58f,r*.34f,Tint("b58c63"),5);
            snags.Limb(knee,Point(end.x,end.z)-Up*.06f,r*.36f,.019f,Tint("966c46"),5);
        }
        Shadow(p,5*r,.77f);
    }

    void OldTree(Vector3 p,float h,bool living)
    {
        Roots(p,h*.06f);
        Color woodColor=Tint("deb382");
        var fork=p+Up*h*.38f+Radial(p.x)*h*.055f;
        snags.Limb(p-Up*.15f,fork,h*.072f,h*.038f,woodColor,8);
        void Twig(Vector3 a,Vector3 dir,float size,float radius,int depth)
        {
            var b=a+dir*size;
            snags.Limb(a,b,radius,radius*.61f,woodColor,5);
            if(depth==0)
            {
                if(living&&b.x>p.x&&value<.58f)
                    brush.Card(b-Up*.22f,Vector3.right*.52f,Up*.67f+Vector3.forward*.43f,Tint("e39d37"));
                return;
            }
            for(int j=0;j<2;j++)
            {
                var branch=(dir+Radial(Range(0f,6.28f))*.39f+Vector3.right*(j==0?-.63f:.63f)+Up*.27f).normalized;
                if(depth==1&&value<.23f) continue;
                Twig(b,branch,size*Range(.53f,.84f),radius*.61f,depth-1);
            }
        }
        for(int k=0;k<5;k++)
            Twig(fork, (Radial(k*2.4f)*(.18f+k*.24f)+Up*.82f).normalized,h*Range(.21f,.31f),h*.028f,3);
    }

    void Fallen(Vector3 a, Vector3 b,float r)
    {
        var axis=(b-a).normalized;
        snags.Limb(a,b,r,r*.81f,Tint("b38352"),10,.18f);
        caps.Limb(b,b+axis*.018f,r*.7f,r*.68f,Tint("eac08a"),9);
        var saved=state;
        for(int i=0;i<7;i++)
        {
            var edge=Quaternion.AngleAxis(i*51,axis)*Up*r*.77f;
            snags.Limb(b+edge-axis*.18f,b+edge+axis*Range(.03f,.20f),r*.20f,.009f,Tint("996135"),4);
        }
        state=saved;
        for(int j=0;j<9;j++)
        {
            var p=Vector3.Lerp(a,b,value)+Up*r*.78f;
            caps.Limb(p,p+Up*.07f,r*.56f,r*.42f,Tint("788326"),7);
            if(j%3==0) snags.Limb(p,p+Up*.25f+Radial(j)*.34f,.074f,.039f,Tint("b88c57"),5);
            Shadow(p,r*2,.68f);
        }
    }

    void Fungi(Vector3 center)
    {
        for(int j=0;j<6;j++)
        {
            Vector3 p=center+Radial(j*2.4f)*Range(.12f,.58f);
            p=Point(p.x,p.z);
            float h=Range(.12f,.32f);
            var tip=p+Up*h;
            caps.Limb(p-Up*.028f,tip,.037f,.024f,Tint("efdabc"),5);
            caps.Limb(tip,tip+Up*h*.35f,h*.59f,h*.27f,Tint("ea7834"),8);
            Shadow(p,.32f,.61f);
        }
    }

    void Succession()
    {
        var keep=state;
        InitState(813);
        Roadside();
        OldTree(Point(-10.2f,.17f),4.4f,false);
        OldTree(Point(-13.3f,-11.2f),4.8f,true);
        OldTree(Point(14.8f,-5.7f),3.7f,true);
        Fallen(Point(-12.2f,-10.6f)+Up*.32f,Point(-8.8f,-12.1f)+Up*.31f,.37f);
        foreach(var p in new[]{Point(-2.51f,-10.02f),Point(-11.9f,-3.3f),Point(3,-9.6f),Point(-9.7f,-11.9f)})
        {
            Roots(p,.27f);
            snags.Limb(p-Up*.1f,p+Up*.62f,.34f,.25f,Tint("bb8959"),8);
            caps.Limb(p+Up*.62f,p+Up*.64f,.21f,.21f,Tint("e7bc84"),8);
            Fungi(p+Vector3.right*.48f);
            for(int k=0;k<38;k++)
            {
                var root=p+Radial(k*2.4f)*Range(.33f,1.52f);
                root=Point(root.x,root.z)+Up*.04f;
                caps.Card(root,Radial(k)*.048f,Radial(k+PI*.5f)*.16f,Tint(k%2==0?"cb8833":"a46d33"));
            }
        }
        Plant(Point(-8.81f,-5.7f),2,3.8f);
        Plant(Point(-5.94f,-10.4f),2,3.1f);
        Plant(Point(-12.2f,1.3f),2,5.63f);
        for(int j=0;j<18;j++)
        {
            float x=Range(-16f,16f), z=Range(-13f,-7f);
            if(Bank(x,z)>1.65f&&!Glade(x,z)) Plant(Point(x,z),Range(0,4),Range(1.3f,2.45f));
        }
        foreach(var p in new[]{Point(-8.6f,-.5f),Point(-4.7f,-5.7f),Point(-.9f,-8.6f),
                Point(2.6f,-5.7f),Point(-11.1f,-11.6f),Point(3.2f,4.7f),Point(-1.1f,5.4f)})
            GroundNest(p);
        state=keep;
    }

    void GroundNest(Vector3 p)
    {
        Shadow(p,1.28f,.42f);
        for(int i=0;i<14;i++)
        {
            float a=2.4f*i;
            brush.Card(p,Radial(a+1.57f)*.38f,Up*Range(.47f,1.03f)+Radial(a)*.67f,Tint("9ab437"));
        }
        for(int j=0;j<20;j++)
        {
            var q=p+Radial(j*2.39f)*Range(.55f,1.32f);
            var stem=Point(q.x,q.z);
            float h=Range(.21f,.54f);
            Vector3 head=stem+Up*h;
            understory.Blade(stem,head,Vector3.right*.023f,Tint("73862d"));
            Color c=Tint(j%3==0?"c89aff":j%3==1?"fff7df":"ffc456")*1.48f;
            for(int k=0;k<5;k++)
                understory.Blade(head,head+Up*.056f+Radial(k*1.256f)*.105f,Radial(k*1.256f+1.57f)*.055f,c);
        }
    }

        void Roadside()
    {
        var saved=state;
        InitState(588);
        var gravel=new ValleyBatch();
        for(int j=0;j<320;j++)
        {
            float x=Range(-14f,4.4f);
            float z=-2-.7f*Sin(.52f*x);
            float side=value<.5f?-1:1;
            z+=side*Range(.47f,1.14f);
            if(Bank(x,z)<.77f||Noise(x*1.6f,z)<.43f) continue;
            var p=Point(x,z);
            float size=Range(.034f,.156f);
            var col=Color.Lerp(Tint("926e50"),Tint("d6ba8b"),value);
            gravel.Limb(p-Up*.04f,p+Up*size*.48f,size,size*.71f,col,6,.24f);
            Shadow(p,size*2.7f,.56f);
            if(value<.22f)
                for(int k=0;k<6;k++)
                    understory.Blade(p,p+Up*Range(.08f,.23f)+Radial(k)*.14f,Radial(k+PI*.5f)*.023f,Tint("9db244"));
        }
        for(int j=0;j<50;j++)
        {
            float z=Range(-14f,-3.3f),x=-3-1.5f*Sin(.45f*z)+Range(-.61f,.61f);
            var p=Point(x,z);
            float r=Range(.042f,.19f);
            gravel.Limb(p-Up*.053f,p+Up*.04f,r,r*.79f,Tint("d0ab81"),7,.25f);
            Shadow(p,r*2,.4f);
        }
        Show(gravel.Bake("Trail fragments"),Paint(Texture2D.whiteTexture,1));
        state=saved;
    }
    void ShowHabitats()
    {
        Show(snags.Bake("Deadwood"),Paint(ValleyTexture("Bark"),6));
        Show(caps.Bake("Woodland floor"),Paint(Texture2D.whiteTexture,1));
        Show(brush.Bake("Regrowth"),Paint(ValleyTexture("CanopyBroadleaf"),2));
        Show(understory.Bake("Sedges and wildflowers"),Paint(Texture2D.whiteTexture,5));
    }
}
