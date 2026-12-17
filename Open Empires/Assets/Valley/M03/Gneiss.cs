using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Random;

public partial class ValleyPilot
{
    public Mesh[] crags;
    Material stone;
    readonly Color32[] contacts=new Color32[256*256];

    Material StoneMaterial()
    {
        if(!stone)
        {
            stone=Paint(ground.GetTexture("_Stone"),4);
            stone.SetTexture("_NormalTile",ground.GetTexture("_NormalTile"));
            stone.SetTexture("_Loam",ground.GetTexture("_Loam"));
            stone.enableInstancing=true;
            if(QuarryEnabled) Mineral(stone);
        }
        return stone;
    }

    void Outcrop(Vector3 p,float radius,float height,bool build=true)
    {
        // Consume the same random values even when only the data is needed: the
        // hidden cliff rocks are replaced by CliffFace but the rest of the scene
        // layout must keep its exact seeded random stream.
        var model=crags[Range(0,crags.Length)];
        var rotation=Quaternion.Euler(Range(-12f,12f),Range(0,360),Range(-9f,9f));
        float zScale=Range(.78f,1.3f);
        if(!build) return;
        if(QuarryEnabled) model=Slab(6+System.Array.IndexOf(crags,model)%6,radius<.45f||detail==Detail.Low?1:0);
        var go=Show(model,StoneMaterial());
        go.transform.SetPositionAndRotation(p,rotation);
        go.transform.localScale=new Vector3(radius,height,radius*zScale);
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

    static float EdgeZ(float x)
    {
        float lo=4f,hi=13f;
        for(int i=0;i<20;i++)
        {
            float mid=(lo+hi)*.5f;
            if(Shelf(x,mid)<.5f) lo=mid; else hi=mid;
        }
        return (lo+hi)*.5f;
    }

    // A continuous rock face where the old boulder pile used to sit. Five
    // irregular beds run along the shelf edge; each bed can step forward or back
    // over a limited stretch, producing partial ledges like a real faulted cliff.
    void CliffFace()
    {
        const float xMin=-25.8f,xMax=25.8f,dx=.38f;
        int n=CeilToInt((xMax-xMin)/dx)+1;
        float[] t={0f,.14f,.32f,.51f,.69f,.86f,1f};
        int boundaries=t.Length;
        bool[] ok=new bool[n];
        float[] xs=new float[n],zBack=new float[n],yBack=new float[n];
        float[,] yb=new float[boundaries,n],zLower=new float[boundaries,n],zUpper=new float[boundaries,n];

        var savedState=state;
        InitState(93017);
        var steps=new List<Vector3>[boundaries];
        float[] amplitude={0f,.16f,.22f,.19f,.17f,.12f,0f};
        for(int i=1;i<boundaries-1;i++)
        {
            steps[i]=new List<Vector3>();
            int count=Range(2,5);
            for(int k=0;k<count;k++)
            {
                float a=Range(xMin,xMax),length=Range(1.8f,6.8f),amount=Range(-1f,1f)*amplitude[i];
                steps[i].Add(new Vector3(a,a+length,amount));
            }
            if(value<.20f) steps[i].Add(new Vector3(xMin,xMax,Range(-1f,1f)*amplitude[i]*.45f));
        }
        var cracks=new List<Vector3>();
        for(int k=0;k<12;k++)
            cracks.Add(new Vector3(Range(xMin,xMax),Range(.50f,1.05f),Range(.16f,.34f)));
        state=savedState;

        for(int j=0;j<n;j++)
        {
            float x=xs[j]=xMin+j*dx;
            float ze=EdgeZ(x);
            float block=Floor(x/2.8f+13f);
            float blockShift=.22f*(Noise(block*7.13f+2.1f,5.7f)-.5f)*2f;
            float faceBulge=.28f*(Noise(x*.61f+7.3f,3.2f)-.5f)*2f;
            float zFront=ze-1.22f+faceBulge-blockShift;
            float zFaceTop=ze-.30f+faceBulge*.65f-blockShift;
            float rear=ze+1.55f+.12f*Sin(x*.9f+2.2f);
            float baseY=H(x,zFront)-.12f;
            float topY=H(x,rear);
            if(Bank(x,ze)<=.45f||topY-baseY<=1.05f) continue;
            ok[j]=true;zBack[j]=rear;yBack[j]=topY;
            for(int i=0;i<boundaries;i++)
            {
                float u=t[i];
                float fault=.48f*(Noise(block*7.2f,i*.18f)-.5f)+.23f*Sin(block*2.7f);
                float neutral=fault+Lerp(zFront,zFaceTop,u)+.05f*Sin(x*1.1f+i*2.4f)+.035f*Sin(x*2.7f-i*1.3f);
                float wobble=.17f*Sin(u*PI)*(Noise(x*.47f+i*3.7f,2.3f)-.5f)*2f;
                if(i==boundaries-1) wobble+=.20f*(Noise(x*.93f+3.4f,7.1f)-.5f)*2f;
                yb[i,j]=Lerp(baseY,topY,u)+wobble;
                for(int k=0;k<cracks.Count;k++)
                {
                    Vector3 c=cracks[k];
                    float center=c.x+.24f*Sin(x*.37f+i*1.7f+c.x*.63f)*(u-.5f)*2f;
                    float distance=Abs(x-center);
                    neutral+=c.z*(1f-S(0f,c.y,distance));
                }
                zLower[i,j]=neutral;zUpper[i,j]=neutral;
            }
            for(int i=1;i<boundaries-1;i++)
            {
                float step=0f;
                if(steps[i]!=null) foreach(var s in steps[i]) if(x>=s.x&&x<=s.y) step+=s.z;
                zUpper[i,j]=zLower[i,j]-Clamp(step+.23f*Sin(i*3.1f+xs[j]*1.3f),-.29f,.29f);
            }
        }

                // Attach plants to the generated ledges, independent of the terrain below.
        var floraState=state;
        InitState(283);
        for(int j=2;j<n-2;j++)
        {
            if(!ok[j]||!ok[j-1]||!ok[j+1]) continue;
            for(int i=1;i<boundaries;i++)
            {
                bool rim=i==boundaries-1;
                if(!rim && Abs(zUpper[i,j]-zLower[i,j])<.10f) continue;
                if(value>(rim?.64f:.35f)) continue;
                var p=new Vector3(xs[j],yb[i,j]-.08f,Min(zUpper[i,j],zLower[i,j])-.06f);
                for(int k=0;k<4;k++)
                {
                    float f=Range(.18f,.54f);
                    var rise=Up*f+Radial(k*1.57f)*.38f;
                    brush.Card(p,Radial(k*1.57f+PI*.5f)*.36f,rise,Tint("97a83a"));
                }
                if(value>.38f) continue;
                float length=Range(.32f,1.27f);
                for(int k=0;k<5;k++)
                {
                    var q=p+Vector3.right*Range(-.21f,.21f);
                    brush.Card(q,Vector3.right*Range(.14f,.29f),new Vector3(.04f,-length*Range(.46f,1.08f),-.26f),Tint("829932"));
                }
            }
        }
        state=floraState;
        var verts=new List<Vector3>();
        var tris=new List<int>();
        int[] Row(float[,] field,int boundary)
        {
            int[] row=new int[n];
            for(int j=0;j<n;j++)
            {
                if(!ok[j]) {row[j]=-1;continue;}
                row[j]=verts.Count;
                verts.Add(new Vector3(xs[j],yb[boundary,j],field[boundary,j]));
            }
            return row;
        }
        void Quad(int a,int b,int c,int d)
        {
            tris.Add(a);tris.Add(b);tris.Add(c);
            tris.Add(a);tris.Add(c);tris.Add(d);
        }

        // Front faces: walls are separate from ledges and the top shelf so the
        // normals break crisply at each bedding plane.
        for(int l=0;l<boundaries-1;l++)
        {
            var bottom=Row(zUpper,l);
            var top=Row(zLower,l+1);
            for(int j=0;j<n-1;j++)
                if(ok[j]&&ok[j+1]) Quad(bottom[j],top[j],top[j+1],bottom[j+1]);
        }
        for(int i=1;i<boundaries-1;i++)
        {
            var lower=Row(zLower,i);
            var upper=Row(zUpper,i);
            for(int j=0;j<n-1;j++)
                if(ok[j]&&ok[j+1]&&(Abs(zUpper[i,j]-zLower[i,j])>.008f||Abs(zUpper[i,j+1]-zLower[i,j+1])>.008f))
                    Quad(lower[j],upper[j],upper[j+1],lower[j+1]);
        }
        var front=Row(zLower,boundaries-1);
        int[] back=new int[n];
        for(int j=0;j<n;j++)
        {
            if(!ok[j]) {back[j]=-1;continue;}
            back[j]=verts.Count;
            verts.Add(new Vector3(xs[j],yBack[j],zBack[j]));
        }
        for(int j=0;j<n-1;j++)
            if(ok[j]&&ok[j+1]) Quad(front[j],back[j],back[j+1],front[j+1]);

        // Close the river-gap ends and the outer ends so no hollow back faces
        // show next to the falls. Each cap follows the same stepped front.
        void Cap(int j,bool rightEnd)
        {
            var f=new int[boundaries];
            var b=new int[boundaries];
            for(int i=0;i<boundaries;i++)
            {
                f[i]=verts.Count;
                verts.Add(new Vector3(xs[j],yb[i,j],Min(zLower[i,j],zUpper[i,j])));
            }
            for(int i=0;i<boundaries;i++)
            {
                b[i]=verts.Count;
                verts.Add(new Vector3(xs[j],yb[i,j],zBack[j]));
            }
            for(int i=0;i<boundaries-1;i++)
                if(rightEnd) Quad(f[i],f[i+1],b[i+1],b[i]);
                else Quad(f[i],b[i],b[i+1],f[i+1]);
        }
        for(int j=0;j<n;j++)
        {
            if(!ok[j]) continue;
            if(j==0||!ok[j-1]) Cap(j,false);
            if(j==n-1||!ok[j+1]) Cap(j,true);
        }
        if(verts.Count==0) return;
        var mesh=new Mesh{name="Escarpment strata"};
        mesh.SetVertices(verts);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
        Show(mesh,StoneMaterial());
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
            // These three stacked outcrops are now drawn by CliffFace(). Their
            // random values are still consumed to keep the tree/meadow layout.
            Outcrop(p,r*1.16f,ledge*.58f,false);
            Outcrop(p+new Vector3(.26f,ledge*.51f,.51f),r*1.12f,ledge*.46f,false);
            if(value<.61f) Outcrop(p+new Vector3(-.2f,ledge*.87f,.88f),r*.96f,ledge*.28f,false);
            for(int j=0;j<4;j++)
            {
                float xx=x+Range(-r,r),zz=z-Range(.55f,1.38f);
                if(Bank(xx,zz)<.12f) continue;
                float scale=Range(.25f,.93f);
                // Keep half of the seed rocks visible; the other half still
                // consume their random stream but no longer pile up in front of
                // the continuous cliff.
                Outcrop(Point(xx,zz),scale,scale*Range(.45f,1.21f),j<2 && Abs(xx+3.1f)>2.35f);
            }
        }
        if(QuarryEnabled) Faults(); else CliffFace();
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
            Outcrop(p,r,r*Range(.54f,1.32f),false);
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
            float width=Range(1.4f,3.2f),rise=Range(.65f,2.15f);
            Outcrop(Point(x,z)-Up*rise*.38f,width*.51f,rise*.89f);
        }
    }
}
