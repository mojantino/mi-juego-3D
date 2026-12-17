using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// Aggregate geometry per surface, including tapered limbs and fractured rock strata.
public sealed class ValleyBatch
{
    readonly List<Vector3> points=new();
    readonly List<Vector2> uv=new();
    readonly List<Color> colors=new();
    readonly List<int> indices=new();
    void Vertex(Vector3 v,float u,float t,Color c)
    {
        points.Add(v);uv.Add(new Vector2(u,t));colors.Add(c);
    }
    void Face(int a,int b,int c,int d)
    {
        indices.Add(a);indices.Add(b);indices.Add(c);
        indices.Add(c);indices.Add(d);indices.Add(a);
    }
    public void Card(Vector3 root,Vector3 side,Vector3 rise,Color c)
    {
        int k=points.Count;
        Vertex(root-side,0,0,c*new Color(.62f,.62f,.62f,1));Vertex(root+side,1,0,c*new Color(.62f,.62f,.62f,1));
        Vertex(root+side+rise,1,1,c);Vertex(root-side+rise,0,1,c);
        Face(k,k+3,k+2,k+1);
    }
    public void Limb(Vector3 a,Vector3 b,float r,float end,Color c,int count=6,float rough=.13f)
    {
        Vector3 axis=(b-a).normalized;
        Vector3 u=Vector3.Cross(axis,Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized;
        Vector3 v=Vector3.Cross(axis,u);
        int start=points.Count;
        for(int j=0;j<=count;j++)
        {
            float t=2*PI*j/count;
            var dir=(Cos(t)*u+Sin(t)*v)*(1+rough*Sin(3*t+a.x));
            int k=points.Count;
            Vertex(a+r*dir,j*.23f,0,c*.6f);
            Vertex(b+end*dir,j*.23f,1,c);
            if(j>0) Face(k-2,k,k+1,k-1);
        }
        for(int j=2;j<count;j++)
        {
            indices.Add(start+1);indices.Add(start+j*2-1);indices.Add(start+j*2+1);
        }
    }
    public void Blade(Vector3 a,Vector3 tip,Vector3 halfWidth,Color tint)
    {
        int k=points.Count;
        Vertex(a-halfWidth,0,0,tint*.47f);
        Vertex(a+halfWidth,1,0,tint*.52f);
        Vertex(tip,.5f,1,tint*1.17f);
        indices.Add(k);indices.Add(k+2);indices.Add(k+1);
    }
    public void Bow(Vector3 p,Vector3 tip,Vector3 width,Color tint)
    {
        int k=points.Count;
        var mid=Vector3.Lerp(p,tip,.38f)+Vector3.up*(tip.y-p.y)*.29f;
        Vertex(p-width,0,0,tint*.32f);Vertex(p+width,1,0,tint*.34f);
        Vertex(mid-width*.64f,0,.54f,tint*.78f);Vertex(mid+width*.64f,1,.54f,tint*.82f);
        Vertex(tip,.5f,1,tint*1.35f);
        indices.Add(k);indices.Add(k+2);indices.Add(k+1);
        indices.Add(k+1);indices.Add(k+2);indices.Add(k+3);
        indices.Add(k+2);indices.Add(k+4);indices.Add(k+3);
    }
    public Mesh Bake(string name)
    {
        var m=new Mesh{name=name,indexFormat=points.Count>65535?
            UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};
        m.SetVertices(points);m.SetUVs(0,uv);m.SetColors(colors);m.SetTriangles(indices,0);
        m.RecalculateNormals();
        return m;
    }
}
