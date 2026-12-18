using UnityEngine;
using static UnityEngine.Mathf;

public partial class ValleyPilot
{
    // Five tileable octaves. RG stores the signed slope and B the foam density.
    public static Texture2D FlowNormals()
    {
        const int n=256;
        var field=new float[n*n];
        var saved=Random.state;
        Random.InitState(383);
        for(int octave=0;octave<5;octave++)
        {
            int m=5<<octave;
            var lattice=new float[m*m];
            for(int i=0;i<lattice.Length;i++) lattice[i]=Random.value;
            float amplitude=.49f*Pow(.58f,octave);
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
            {
                float u=x*m/(float)n,v=y*m/(float)n;
                int a=(int)u,b=(int)v,c=(a+1)%m,d=(b+1)%m;
                float k=S(0,1,u-a);
                field[y*n+x]+=amplitude*Lerp(Lerp(lattice[b*m+a],lattice[b*m+c],k),
                    Lerp(lattice[d*m+a],lattice[d*m+c],k),S(0,1,v-b));
            }
        }
        Random.state=saved;
        var pixels=new Color32[n*n];
        for(int y=0;y<n;y++)
        for(int x=0;x<n;x++)
        {
            int k=y*n+x;
            float dx=field[y*n+(x+1)%n]-field[y*n+(x+n-1)%n];
            float dy=field[((y+1)%n)*n+x]-field[((y+n-1)%n)*n+x];
            pixels[k]=new Color(.5f+dx*3.4f,.5f+dy*3.4f,(field[k]-.54f)*1.44f+.5f,1);
        }
        var normal=new Texture2D(n,n,TextureFormat.RGBA32,true,true);
        normal.SetPixels32(pixels);normal.Apply(true,true);return normal;
    }

    void Rapids(Material mat,Vector3[] vertices,Vector2[] uv,Color[] colors,int[] indices,int cols)
    {
        var texture=new Texture2D(256,256,TextureFormat.RGBA32,false,true);
        if(match) texture.wrapMode=TextureWrapMode.Clamp;
        texture.SetPixels32(contacts);texture.Apply(false,true);
        mat.SetTexture("_Contact",texture);
        if(detail==Detail.Low) return;
        // A second displaced veil limited to the crest and splash zone.
        const int rows=18;
        int first=(vertices.Length/cols-1)/2+36;
        int offset=first*cols;
        var sheet=new Vector3[cols*rows];
        var flow=new Vector2[sheet.Length];
        var mask=new Color[sheet.Length];
        for(int k=0;k<sheet.Length;k++)
        {
            int src=k+offset;
            var p=vertices[src];
            float f=colors[src].g;
            sheet[k]=p+new Vector3(.04f*Sin(p.z*3),.085f,-.21f-.09f*Sin(p.x*7))*f;
            flow[k]=uv[src]+new Vector2(.27f,.13f);
            mask[k]=new Color(1,f,0,0);
        }
        var faces=new int[6*(cols-1)*(rows-1)];
        System.Array.Copy(indices,faces,faces.Length);
        Show(new Mesh{name="Spray veil",vertices=sheet,uv=flow,colors=mask,triangles=faces},mat)
            .GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
