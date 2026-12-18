using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

public partial class ValleyPilot
{
    readonly ValleyBatch wood=new(), rock=new(), crowns=new(), herbs=new();
    static Vector3 Up => Vector3.up;
    static Vector3 Radial(float a) => new(Cos(a),0,Sin(a));
    Material Paint(Texture texture,int kind)
    {
        var mat=new Material(surface){mainTexture=texture};
        mat.SetFloat("_Kind",kind);
        if(refined)
        {
            mat.SetTexture("_NormalTile",ground.GetTexture("_NormalTile"));
            mat.SetTexture("_Moss",ValleyTexture("Moss"));
            mat.SetTexture("_RockDetail",ValleyTexture("RockDetail"));
            mat.SetTexture("_RockNormal",ValleyTexture("RockNormal"));
            mat.SetTexture("_Cobble",ValleyTexture("Cobble"));
        }
        return mat;
    }
    // Draw leaf clusters or blades once. One card represents an entire spray.
    static Texture2D Spray(bool blades)
    {
        const int n=128;
        var pixels=new Color32[n*n];
        for(int j=0;j<(blades?22:390);j++)
        {
            Vector2 p=insideUnitCircle*49+Vector2.one*64;
            float a=Range(-PI,PI),length=Range(6f,13f),width=length*.48f;
            if(blades)
            {
                a=Range(-.56f,.56f);length=Range(23f,56f);width=Range(1f,3.8f);
                p=new Vector2(64+Range(-22f,22f)+Sin(a)*length,length*Cos(a));
            }
            float c=Cos(a),s=Sin(a),brightness=Range(.48f,1f);
            for(int y=Max(0,(int)(p.y-length));y<Min(n,p.y+length);y++)
            for(int x=Max(0,(int)(p.x-length));x<Min(n,p.x+length);x++)
            {
                float u=((x-p.x)*c-(y-p.y)*s)/width,v=((x-p.x)*s+(y-p.y)*c)/length;
                if(u*u+v*v+.35f*Abs(u*v)>1) continue;
                float l=brightness*(u>0?1:.76f);
                pixels[y*n+x]=new Color(l,l,l,1);
            }
        }
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,true){wrapMode=TextureWrapMode.Clamp};
        tex.SetPixels32(pixels);tex.Apply(true,true);return tex;
    }
    void Tree(Vector3 p,int species,float h)
    {
        if(refined){Plant(p,species,h);return;}
        Shadow(p,h*.6f,.63f);
        Shadow(p+new Vector3(.81f,0,.98f),h*.69f,.36f);
        bool evergreen=species>=2;
        Color leaf=Tint(new[]{"82ae44","c78b32","4b8867","699b53"}[species])*Range(.82f,1.3f);
        Color bark=Tint("906246");
        var elbow=p+h*(Up*.33f+.046f*Radial(Range(0f,6f)));
        wood.Limb(p-Up*.12f,elbow,h*.075f,h*.041f,bark);
        wood.Limb(elbow,p+Up*h*.94f,h*.044f,.03f,bark);
        for(int j=0;j<5;j++) wood.Limb(p+.32f*Up,p+Radial(j*1.257f)*.65f-Up*.08f,.18f,.04f,bark);
        int count=evergreen?18:11;
        for(int j=0;j<count;j++)
        {
            float t=(float)j/count;
            var dir=Radial(j*2.4f+p.x);
            float radius=h*(evergreen?(.25f-.22f*t):.29f*S(1,.55f,t));
            Vector3 end=p+h*Up*(.5f+.45f*t)+dir*radius;
            if(evergreen) end-=Up*h*(1-t)*(species==2?.21f:.07f);
            wood.Limb(evergreen?p+Up*(end.y-p.y+.12f):elbow,end,.058f,.012f,bark,4);
            float size=evergreen?h*(.21f-.11f*t):h*.28f;
            for(int k=0;k<3;k++)
            {
                float angle=k*1.05f+j;
                Vector3 rise=(Up*.98f+Radial(angle+PI*.5f)*Range(-.9f,.9f))*size;
                crowns.Card(end-rise*.45f,Radial(angle)*size,rise*1.22f,leaf*(.66f+.56f*t));
            }
        }
    }

    void Boulder(Vector3 p,float r,float h)
    {
        Shadow(p,r*1.72f,.66f);
        var top=p+Up*h+.42f*r*Radial(p.x);
        var c=Tint("a2afbf")*Range(.66f,1.18f);
        rock.Limb(p-Up*r,top,r,r*.68f,c,8,.27f);
        rock.Limb(top,top+Up*.48f*r,r*.68f,r*.31f,value<.32f?Tint("818747"):c*1.14f,8,.23f);
    }
    void Landmark(string path,float x,float z,float width)
    {
        var tex=Resources.Load<Texture2D>(path);
        if(refined) Debug.Log($"Valley texture {path} {tex.width}x{tex.height} {tex.format} mip={tex.mipmapCount} filter={tex.filterMode} aniso={tex.anisoLevel}");
        Shadow(Point(x,z),width*.59f,.61f);
        var cards=new ValleyBatch();
        cards.Card(Point(x,z)-Up*.06f,Vector3.right*width*.5f,
            new Vector3(0,.82f,.57f)*width*tex.height/tex.width,Color.white);
        Show(cards.Bake(path),Paint(tex,3));
    }
    partial void Populate()
    {
        int quality=(int)detail;
        if(refined) Escarpment();
        else for(int j=0;j<175;j++)
        {
            float x=Range(-23f,23f),z=Range(6.7f,12f);
            if(Bank(x,z)<1.17f) continue;
            Boulder(Point(x,z),Range(.78f,2.1f),Range(.04f,.68f));
        }
        if(!refined) for(int j=0;j<124;j++)
        {
            float z=Range(-20f,20f),x=Channel(z)+(value<.5f?-1:1)*(Width(z)+Range(-.55f,.52f));
            if(z>6 && z<10) continue;
            Boulder(Point(x,z),Range(.16f,.74f),Range(.17f,.68f));
        }
        var trunks=new System.Collections.Generic.List<Vector2>();
        for(int j=0;j<360+quality*140;j++)
        {
            float x=Range(-23f,23f),z=Range(-21f,19f);
            if((z>-5 && z<10 && Bank(x,z)<3.15f) || (x<-3 && x>-10 && z>-8 && z<4) || Forest(x,z)<.27f || Bank(x,z)<1.25f || Abs(z-8)<1.5f || (z<0 && Abs(x)<6 && z>-14)) continue;
            if(Noise(x*.22f,z*.22f)<.32f) continue;
            if(refined) {
                if(Glade(x,z)) continue;
                var pos=new Vector2(x,z);
                float spacing=1.6f+.54f*Noise(x*.35f,z*.35f);
                if(trunks.Exists(t=>(t-pos).sqrMagnitude<spacing*spacing)) continue;
                trunks.Add(pos);
                if(z<0 && z>-11 && Abs(x)<8 || Abs(x+8.6f)<1.9f && Abs(z-3.1f)<2.1f) continue;
                Tree(Point(x,z),Noise(x*.115f,z*.115f)>.56f?Range(2,4):value<.76f?0:1,Range(2.8f,5.1f));
            } else Tree(Point(x,z),value<.58f?0:Range(1,4),Range(2.7f,5.4f));
            if(!match) Map.ForestDensity[FloorToInt(x)+Origin,FloorToInt(z)+Origin]=1;
        }
        for(int j=0;j<3600+quality*3200;j++)
        {
            float x=Range(-21f,21f),z=Range(-17f,15f);
            if(refined && Abs(x)<3 && Abs(z)<2.5f) continue;
            if(Road(x,z)<.81f || Bank(x,z)<.35f || Noise(x*.62f,z*.62f)<.38f) continue;
            float size=Range(.12f,.43f)*(Bank(x,z)<1.3f?2:1);
            Color c=Tint(value<.3f?"d2c658":"94b641");
            herbs.Card(Point(x,z)-Up*.04f,Vector3.right*size*.8f,Up*size,c);
            if(j%(refined?44:24)==0 && (Forest(x,z)>.18f || Abs(z)>4 || Bank(x,z)<2))
            {
                for(int k=0;k<4;k++)
                    crowns.Card(Point(x,z)+Radial(k*1.57f)*.29f,Radial(k)*.49f,Up*Range(.42f,.93f),Tint("86af3a"));
            }
            if(!refined && j%17==0) crowns.Card(Point(x,z)+Up*.15f,Vector3.right*.14f,Up*.21f,Tint(value<.5f?"ff6735":"fff5ae")*2);
        }
        for(int j=0;j<20;j++)
        {
            float x=Range(-15f,-11f),z=Range(-11f,7f);
            var p=Point(x,z);
            if(j%4==0 && (!refined||z<2)) wood.Limb(p+Up*.13f,Point(x+1.6f,z+.75f)+Up*.15f,.19f,.13f,Tint("b28156"));
            for(int k=0;k<8;k++) crowns.Card(p,Radial(k+PI*.5f)*.1f,Up*.35f+Radial(k)*.6f,Tint("79ae48"));
        }
        Show(wood.Bake("Bark"),Paint(ground.GetTexture("_Loam"),1));
        if(!refined) Show(rock.Bake("Schist"),Paint(ground.GetTexture("_Stone"),1));
        Texture2D groveSpray=refined?ValleyTexture("CanopyBroadleaf"):null;
        Texture2D sedgeSpray=refined?ValleyTexture("SedgeSpray"):null;
        Show(crowns.Bake("Grove"),Paint(groveSpray?groveSpray:Spray(false),2));
        Show(herbs.Bake("Sedges"),Paint(sedgeSpray?sedgeSpray:Spray(true),2));
        if(refined) { Meadow(); Sward(); Succession(); RiverGarden(); if(match) SouthValley(); ShowHabitats(); }
        if(match) { River(); return; }
        Landmark("BuildingSprites/TownCenter",-5,.6f,6.6f);
        Landmark("BuildingSprites/EnglishHouseFeudal",1,2,4.7f);
        Landmark("BuildingSprites/EnglishHouseDarkAge",-7,-5,4.3f);
        Landmark("ResourceSprites/Gold_Deposit_B1",1,-6,3.3f);
        Landmark("ResourceSprites/Stone_Deposit1",refined?-8.6f:-7,refined?3.1f:5,3.1f);
        for(int j=0;j<5;j++)
        {
            Shadow(Point(-2+j*.81f,-.2f-j%2*.9f),.58f,.66f);
            var unit=Instantiate(villager,Point(-2+j*.81f,-.2f-j%2*.9f),Quaternion.Euler(0,142+j*16,0));
            foreach(var script in unit.GetComponentsInChildren<MonoBehaviour>()) script.enabled=false;
        }
        River();
    }
    partial void River();
}

