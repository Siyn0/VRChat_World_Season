using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

[ScriptedImporter(10, "grove")]
public class CourtyardMesh : ScriptedImporter
{
    public override void OnImportAsset(AssetImportContext ctx)
    {
        var part=Path.GetFileNameWithoutExtension(ctx.assetPath);
        if(part=="Terrace")ctx.DependsOnSourceAsset(Vale.Paving);
        Mesh m=new Vale(int.Parse(File.ReadAllText(ctx.assetPath))).Build(part);
        ctx.AddObjectToAsset("mesh",m);
        ctx.SetMainObject(m);
    }
}

// All positions are metres. The material ID and variation live in UV0.
internal sealed partial class Vale
{
    readonly List<V> points=new List<V>();
    readonly List<V> normals=new List<V>();
    readonly List<Vector2> parameters=new List<Vector2>();
    readonly List<Color32> colors=new List<Color32>();
    readonly List<int> faces=new List<int>();
    readonly System.Random random;
    static readonly V X=V.right,Y=V.up,Z=V.forward;
    const float Tau=PI*2;
    const int Block=10,Wall=11,Rock=12,Bark=13,Dirt=14,Gold=15,Wood=16,Cloth=17,
        Leaf=18,Pine=19,Grass=20,Flower=21,Fire=22,Air=23,Water=24,Sky=25,Glass=26,Light=27,Paver=29,Pad=30;
    public Vale(int seed){ random=new System.Random(seed); }
    float R(float lo=0,float hi=1)=>lo+(hi-lo)*(float)random.NextDouble();
    V Ring(float a)=>X*Sin(a)+Z*Cos(a);
    V Rad()=>Ring(R(0,Tau));
    float Noise(float x,float z)=>PerlinNoise(x+51.7f,z+82.3f);
    int Vertex(V p,V n,int k,float tone,float seed)
    {
        int id=points.Count;
        points.Add(p);normals.Add(n);
        parameters.Add(new Vector2(k,seed));
        byte c=(byte)Clamp((int)(tone*210),0,255);
        colors.Add(new Color32(c,c,c,255));
        return id;
    }
    void Tri(int a,int b,int c){faces.Add(a);faces.Add(b);faces.Add(c);}
    void F(V a,V b,V c,int k,float tone=1,float seed=0,V? d=null)
    {
        V n=V.Cross(b-a,c-a).normalized;
        int start=Vertex(a,n,k,tone,seed);
        Vertex(b,n,k,tone,seed);Vertex(c,n,k,tone,seed);
        Tri(start,start+1,start+2);
        if(d.HasValue)Tri(start,start+2,Vertex(d.Value,n,k,tone,seed));
    }
    void Spray(V a,V b,V c,V d,int k,float tone,float seed)
    {
        Q(a,b,c,d,k,tone,seed);
        int id=points.Count-4;
        byte lum=colors[id].r;
        colors[id]=new Color32(lum,0,0,255);
        colors[id+1]=new Color32(lum,255,0,255);
        colors[id+2]=new Color32(lum,255,255,255);
        colors[id+3]=new Color32(lum,0,255,255);
    }
    void Q(V a,V b,V c,V d,int k,float tone=1,float seed=0)=>F(a,b,c,k,tone,seed,d);
    // A beveled masonry unit, with cut corners and a recessed foot.
    void Brick(V center,float w,float h,float depth,int k=Block,float tone=1,float yaw=0,float cut=.032f)
    {
        V u=Ring(yaw+PI*.5f),v=Ring(yaw);
        float a=w*.5f,b=depth*.5f,r=Min(cut,Min(Min(a,b)*.42f,h*.32f));
        float seed=R();
        V Corner(int i,float inset,float y)
        {
            int s=i/2;
            float dx=(s==1||s==2?1:-1)*(a-inset-(i%4==1||i%4==2?r:0));
            float dz=(i<4?1:-1)*(b-inset-(i%4==0||i%4==3?r:0));
            return center+u*dx+v*dz+Y*y;
        }
        for(int i=0;i<8;i++){
            int j=(i+1)%8;
            V p=Corner(i,0,h*.5f-r),q=Corner(j,0,h*.5f-r);
            V a0=Corner(i,r,h*.5f),b0=Corner(j,r,h*.5f);
            V down=Y*(h-r);
            Q(p,p-down,q-down,q,k,tone,seed);
            Q(p,q,b0,a0,k,tone*1.07f,seed);
            F(center+Y*h*.5f,a0,b0,k,tone,seed);
            F(center-Y*h*.5f,q-down,p-down,k,tone*.7f,seed);
        }
    }
    void Pipe(V a,V b,float ra,float rb,int mat,int n=12,float tone=1,bool cap=true)
    {
        V axis=(b-a).normalized;
        V u=V.Cross(axis,Abs(axis.y)>.96f?X:Y).normalized,v=V.Cross(axis,u);
        int first=points.Count;
        float seed=R();
        for(int i=0;i<=n;i++){
            V d=u*Cos(Tau*i/n)+v*Sin(Tau*i/n);
            V normal=(d+axis*((ra-rb)/Max(.001f,(b-a).magnitude))).normalized;
            int j=Vertex(a+d*ra,normal,mat,tone,seed);
            Vertex(b+d*rb,normal,mat,tone,seed);
            if(i==0)continue;
            Tri(j-2,j,j+1);Tri(j-2,j+1,j-1);
        }
        if(cap && rb>0)for(int i=1;i<n;i++)
            F(points[first+1],points[first+i*2+1],points[first+i*2+3],mat,tone,seed);
    }
    void Disk(V p,V u,V v,float a,float b,int count,int k,float tone=1)
    {
        V Dir(int i)=>u*Cos(i*Tau/count)+v*Sin(i*Tau/count);
        for(int i=0;i<count;i++)Q(p+Dir(i)*a,p+Dir(i)*b,p+Dir(i+1)*b,p+Dir(i+1)*a,k,tone);
    }
    public Mesh Build(string part)
    {
        switch(part){
            case "Terrace": Land();break;
            case "Pavilions": Hall();break;
            case "Orchard": Trees();break;
            case "Petals": Motes();break;
            case "Mountains": Vista();break;
            case "Understory": Meadow();break;
            case "Reliquary": Interior();break;
            case "Tarn": Pools();break;
            case "Grace": Grace();break;
            default: throw new InvalidDataException(part);
        }
        var mesh=new Mesh{name=part,indexFormat=IndexFormat.UInt32};
        mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetColors(colors);mesh.SetUVs(0,parameters);
        mesh.SetTriangles(faces,0);
        if(part=="Grace"){
            // The shader expands the strips and motes around the sun inlay.
            mesh.bounds=new Bounds(Y*1.25f,new V(7.4f,3,7.4f));
            return mesh;
        }
        mesh.RecalculateBounds();
        // Include the reflected copy in visibility tests.
        var bounds=mesh.bounds;
        bounds.Encapsulate(new V(bounds.center.x,-bounds.max.y-.4f,bounds.center.z));
        bounds.Expand(part=="Petals"?18:1);
        mesh.bounds=bounds;
        return mesh;
    }
}
