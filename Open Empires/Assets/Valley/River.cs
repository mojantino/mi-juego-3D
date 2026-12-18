using UnityEngine;
using static UnityEngine.Mathf;

public partial class ValleyPilot
{
    // Periodic height field with two encoded normal components and a foam channel.
    public static Texture2D NormalTile()
    {
        const int n=256;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,true);
        var data=new Color32[n*n];
        float Height(int i,int j)
        {
            float x=i*(2*PI/n),z=j*(2*PI/n);
            return Sin(6*x+3*Cos(4*z))+Cos(8*z+2*Sin(5*x))+.37f*Sin(23*x+17*z+3*Cos(8*x-9*z))+.18f*Cos(44*z+28*x);
        }
        for(int j=0;j<n;j++)
        for(int i=0;i<n;i++)
        {
            float h=Height(i,j);
            data[i+n*j]=new Color(.5f+(h-Height(i+1,j))*.61f,.5f+(h-Height(i,j+1))*.61f,.5f+h*.19f,1);
        }
        tex.SetPixels32(data);tex.Apply(true,true);return tex;
    }
    partial void River()
    {
        const int cols=49;
        int rows=match?1025:321;
        var v=new Vector3[cols*rows];
        var uv=new Vector2[v.Length];
        var color=new Color[v.Length];
        var tris=new int[(cols-1)*(rows-1)*6];
        int t=0;
        for(int j=0;j<rows;j++)
        for(int i=0;i<cols;i++)
        {
            int k=j*cols+i;
            float z=(j-(rows-1)/2)*.1875f,u=(i-24)/24f;
            float x=Channel(z)+u*(Width(z)+.19f);
            if(refined) x+=u*.16f*Sin(z*2.7f+u*2)*S(7,5,z);
            float lip=refined?.21f*Sin(u*6)+.14f*Sin(u*11):0;
            // The refined pilot lets the river detach into a faster, steeper
            // free-fall face instead of sliding down the whole shelf slope.
            float y=3.25f*(refined?S(7.32f,8.04f,z+lip):S(7.21f,8.48f,z+lip))-.39f;
            if(refined) x+=.13f*Sin(z*4+u*5)*S(7,8,z)*S(10,9,z);
            v[k]=new Vector3(x,y,z);
            uv[k]=new Vector2(2*u,z+y);
            color[k]=new Color(Clamp01((y-H(x,z))*.91f),
                refined?S(7.26f,7.55f,z)*S(8.82f,8.16f,z):S(7.25f,8,z)*S(10,9.4f,z),
                Exp(-Pow((z-(refined?7.40f:7.5f))*(refined?2.2f:1.85f),2)),1);
            if(i==0||j==0) continue;
            tris[t++]=k-cols-1;tris[t++]=k-1;tris[t++]=k;
            tris[t++]=k;tris[t++]=k-cols;tris[t++]=k-cols-1;
        }
        var mat=new Material(water);
        mat.SetFloat("_Detail",(int)detail);
        mat.SetTexture("_Wave",ground.GetTexture("_NormalTile"));
        if(refined) Rapids(mat,v,uv,color,tris,cols);
        Show(new Mesh{name="Falls and pool",vertices=v,uv=uv,colors=color,triangles=tris},mat)
            .GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
