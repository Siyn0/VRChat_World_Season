using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

// Each small source file produces one static mesh, with no generator in the player.
[ScriptedImporter(2, "grove")]
public class CourtyardMesh : ScriptedImporter
{
    public override void OnImportAsset(AssetImportContext ctx)
    {
        string part = Path.GetFileNameWithoutExtension(ctx.assetPath);
        var g = new GardenGeometry(int.Parse(File.ReadAllText(ctx.assetPath)));
        Mesh mesh = g.Build(part);
        ctx.AddObjectToAsset("mesh", mesh);
        ctx.SetMainObject(mesh);
    }
}

internal sealed class GardenGeometry
{
    readonly List<V> vertices = new List<V>();
    readonly List<Color32> colors = new List<Color32>();
    readonly List<Vector2> uv = new List<Vector2>();
    readonly List<int> indices = new List<int>();
    readonly System.Random rng;
    readonly V up = V.up, x = V.right, z = V.forward;
    readonly V sun = new V(-.5f, .82f, -.31f).normalized;
    const int Wood=0x723832, Red=0xb64b31, Gold=0xffbd67, Slate=0x344356, Dark=0x41272b;
    const int White=0xffffff, Stone=0xaca9a1, Teal=0x216669, Bark=0x58312d;
    const float Tau=2*PI;
    public GardenGeometry(int seed) { rng = new System.Random(seed); }
    float R(float a=0, float b=1) => Mathf.Lerp(a,b,(float)rng.NextDouble());
    V Round(float t) => new V(Sin(t),0,Cos(t));
    Color Tone(int c) => new Color(((c>>16)&255)/255f,((c>>8)&255)/255f,(c&255)/255f);
    void Face(V a,V b,V c,int color,int k=0,float mix=1,float lum=1,V? fourth=null)
    {
        int n=vertices.Count;
        float l = .81f+.24f*V.Dot(V.Cross(b-a,c-a).normalized,sun);
        if(k==6 || k==7 || k==9) l=1;
        Color tint=Tone(color)*(lum*l);
        tint.a=1;
        vertices.Add(a);vertices.Add(b);vertices.Add(c);
        indices.Add(n);indices.Add(n+1);indices.Add(n+2);
        if(fourth.HasValue){
            vertices.Add(fourth.Value);
            indices.Add(n);indices.Add(n+2);indices.Add(n+3);
        }
        for(int i=n;i<vertices.Count;i++){
            colors.Add(tint);
            uv.Add(new Vector2(k,k==4 ? l*lum : mix));
        }
    }
    void Quad(V a,V b,V c,V d,int color,int k=0,float mix=1,float lum=1)
        => Face(a,b,c,color,k,mix,lum,d);
    void Box(V p,float w,float h,float d,int color,int k=0,float yaw=0,float lum=1)
    {
        V u=Round(yaw+PI/2)*w*.5f,v=Round(yaw)*d*.5f,y=up*h*.5f;
        V a=p-u-v,b=p-u+v,c=p+u+v,e=p+u-v;
        Quad(a+y,b+y,c+y,e+y,color,k,1,lum);
        int sides=k==4?0:k;
        Quad(a-y,e-y,c-y,b-y,color,sides,1,lum);
        Quad(a-y,a+y,e+y,e-y,color,sides,1,lum);
        Quad(b-y,c-y,c+y,b+y,color,sides,1,lum);
        Quad(a-y,b-y,b+y,a+y,color,sides,1,lum);
        Quad(e-y,e+y,c+y,c-y,color,sides,1,lum);
    }
    void Rod(V a,V b,float r,float s,int color,int sides=8,int k=0,float mix=1,float lum=1)
    {
        V axis=(b-a).normalized;
        V u=V.Cross(axis,Abs(axis.y)>.9f?x:up).normalized,v=V.Cross(axis,u);
        V last=u;
        for(int i=1;i<=sides;i++){
            float t=i*Tau/sides;
            V next=u*Cos(t)+v*Sin(t);
            Quad(a+r*last,a+r*next,b+s*next,b+s*last,color,k,mix,lum);
            if(s>0)Face(b,b+s*last,b+s*next,color,k,mix,lum);
            last=next;
        }
    }
    void Lump(V p,float w,float h,float d,int color,int k=0,float mix=1,int count=7,float lum=1)
    {
        float yaw=R(0,Tau);
        V[] points=new V[count*2];
        for(int i=0;i<count;i++){
            V dir=V.Scale(Round(yaw+Tau*i/count),new V(w,1,d));
            points[i]=p+R(.78f,1.14f)*dir-up*h*R(.05f,.42f);
            points[count+i]=p+R(.56f,.86f)*dir+up*h*R(.42f,.78f);
        }
        for(int i=0;i<count;i++){
            int j=(i+1)%count;
            V a=points[i],b=points[j],c=points[j+count],e=points[i+count];
            Face(p-h*up,b,a,color,k,mix,lum);
            Quad(a,b,c,e,color,k,mix,lum);
            Face(e,c,p+h*up,color,k,mix,lum);
        }
    }
    void Disc(V p,float r,float d,int color,int k=0,float lum=1,int n=24)
    {
        for(int i=0;i<n;i++)Face(p,p+V.Scale(Round(Tau*i/n),new V(r,0,d)),
            p+V.Scale(Round(Tau*(i+1)/n),new V(r,0,d)),color,k,1,lum);
    }
    void Tree(V root,float scale,bool hero)
    {
        V Point(float a,float b,float c)=>root+scale*new V(a,b,c);
        V a=Point(-.31f,1.17f,.02f), b=Point(.08f,2.05f,-.1f), c=Point(.31f,3.1f,0);
        Rod(root-up*.15f,a,.57f*scale,.32f*scale,Bark,10);
        Rod(a-.15f*up*scale,b,.34f*scale,.28f*scale,0x663737);
        Rod(b-.1f*up*scale,c,.29f*scale,.17f*scale,Bark);
        for(int i=0;i<9;i++)
            Rod(root+up*scale*.54f,root+Round(Tau*i/9)*scale*R(.7f,1.24f),.24f*scale,.06f*scale,Bark,6);
        int branches=hero?23:12;
        for(int i=0;i<branches;i++){
            float f=(i+.2f)/branches, t=i*2.4f+1.54f;
            V dir=Round(t);
            V joint=i<3?a:i<branches*.6f?b:c;
            V end=root+scale*(dir*(1-f)*R(2.6f,3.8f)+up*(2.63f+2.58f*f+R(-.36f,.36f)));
            V elbow=V.Lerp(joint,end,.51f)+scale*(Round(t+.88f)*.35f-up*.27f);
            V wrist=V.Lerp(elbow,end,.62f)+scale*up*.26f;
            Rod(joint,elbow,.165f*scale,.107f*scale,Bark,6);
            Rod(elbow,wrist,.123f*scale,.062f*scale,0x704336,6);
            Rod(wrist,end,.067f*scale,.026f*scale,Bark,5);
            float hue=R(.08f,.86f);
            for(int j=0;j<(hero?6:4);j++){
                float radius=scale*R(.53f,.96f);
                V p=end+Round(2.4f*j)*scale*R(.24f,.98f)+up*scale*R(-.34f,.42f);
                if(j%2==0)Rod(wrist,p,.046f*scale,.018f*scale,0x7f4331,5);
                Lump(p,radius,.61f*radius,radius,White,1,Clamp01(hue+R(-.24f,.36f)),7,R(.88f,1.14f));
                if(!hero)continue;
                for(int l=0;l<10;l++){
                    V q=p+Round(R(0,Tau))*radius*R(.65f,1.22f)+up*radius*R(-.39f,.32f);
                    float size=R(.044f,.12f);
                    V v=Round(R(0,Tau))*size,w=up*size*.55f+Round(R(0,Tau))*size*.48f;
                    Quad(q-v,q+w,q+v,q-w,White,1,R(.32f,1),1.29f);
                }
            }
        }
    }
    void Gardens()
    {
        V center=new V(0,.24f,4.8f);
        Tree(center,1.07f,true);
        foreach(int side in new[]{-1,1}){
            Tree(new V(side*7.4f,0,7.5f),.77f,false);
            Tree(new V(side*7.6f,0,-5.7f),.86f,false);
            Tree(new V(side*4.2f,0,-8.7f),.68f,false);
        }
        for(int i=0;i<145;i++){
            float t=R(0,Tau);
            V p=center+Round(t)*R(.55f,1.82f);
            Bloom(p,R(.12f,.43f),i);
        }
        for(int i=0;i<300;i++){
            float q=R(.07f,.46f);
            int side=i%2==0?-1:1;
            V p=new V(side*R(2.15f,5.42f),.01f,i%4<2?R(-8.8f,-.63f):R(5.86f,9.3f));
            if(i%6==0)Lump(p,q,q*.94f,q,0x879390,4);
            else Bloom(p,q,i);
        }
        for(int j=0;j<610;j++){
            V p=Round(R(0,Tau))*R(.3f,5.6f)+new V(0,.017f,3.8f);
            if(Abs(p.x)>1.98f&&Abs(p.x)<5.55f&&p.z<5.8f&&p.z>-.55f)continue;
            V v=Round(R(0,Tau))*R(.014f,.052f);
            V w=V.Cross(up,v)*.48f;
            Quad(p+v,p+w,p-v,p-w,White,5,R(.1f,1),1.16f);
        }
    }
    void Bloom(V p,float r,int i)
    {
        Lump(p,r,r*.81f,r,White,2,1,6,R(.6f,1));
        if(i%3==0){
            for(int j=0;j<5;j++){
                V dir=Round(j*Tau/5);
                V q=p+r*dir*.36f+up*r*.64f;
                Lump(q,.055f,.075f,.055f,i%2==0?0xffb34f:0xffe3de,4,1,4,1.15f);
            }
        }
    }
    void Ground()
    {
        Box(new V(0,-.25f,0),20,.4f,20,0xcccccc,2);
        for(int i=-5;i<=5;i++)for(int j=-12;j<=12;j++){
            if(Abs(i)==1 || Abs(i)==2)continue;
            float w=i==0?3.84f:1.6f;
            float px=i==0?0:Sign(i)*(5.55f+(Abs(i)-2.5f)*1.6f);
            int n=i==0?4:2;
            for(int k=0;k<n;k++){
                V p=new V(px+w*((k+.5f)/n-.5f),-.055f,j*.8f);
                Box(p,w/n-.015f,.11f,.784f,0xccc1ac,4,0,R(.88f,1.04f));
            }
        }
        for(int j=0;j<2;j++){
            float pz=j==0?-4.6f:7.66f;
            float depth=j==0?8f:3.64f;
            Box(new V(0,-.058f,pz),11.1f,.08f,depth,White,2);
            for(int i=0;i<12;i++)for(int k=0;k<2;k++)
                Box(new V((i-5.5f)*1.05f,-.05f,pz+(k-.5f)*.87f),1.03f,.105f,.85f,0xc6bca9,4,0,R(.91f,1.02f));
        }
        foreach(int side in new[]{-1,1}){
            float cx=side*3.75f;
            // Uneven stone curb, narrow gold and slate inlay, shallow lotus pond.
            for(int j=-10;j<10;j++){
                Box(new V(side*1.96f,-.012f,j+.5f),.18f,.075f,.987f,Slate,4);
                Box(new V(side*1.832f,.006f,j+.5f),.021f,.008f,.998f,Gold);
            }
            Box(new V(cx,-.112f,2.6f),3.62f,.16f,6.4f,White,3);
            for(int j=0;j<32;j++){
                float u=j/32f;
                V q=new V(cx+1.75f*Clamp(Sin(u*Tau)*1.39f,-1,1),0,2.6f+3.16f*Clamp(Cos(u*Tau)*1.39f,-1,1));
                float r=R(.16f,.44f);
                Lump(q,r,r*R(.45f,1.24f),r,0x869698,4);
                if(j%2==0)Bloom(q+up*.08f,R(.19f,.42f),j);
            }
            for(int j=0;j<45;j++){
                V p=new V(cx+R(-1.43f,1.43f),-.021f+R(0,.005f),R(-.22f,5.37f));
                float r=R(.08f,.27f);
                Disc(p,r,r*.86f,j%2==0?0x529864:0x257968,4,1,10);
                if(j%7!=0)continue;
                for(int k=0;k<9;k++){
                    V q=Round(Tau*k/9);
                    V w=V.Cross(q,up)*.046f;
                    V a=p+up*.018f;
                    Quad(a,a+q*.072f+w+up*.045f,a+q*.12f+up*R(.10f,.16f),a+q*.072f-w+up*.045f,0xffafc3,4,1,1.3f);
                }
                Lump(p+.09f*up,.052f,.06f,.052f,Gold);
            }
            for(int i=0;i<7;i++){
                V p=new V(cx+R(-1.34f,1.34f),-.02f,R(0,5.4f));
                for(int n=0;n<2;n++)for(int a=0;a<20;a++){
                    float r=.25f+.06f*n;
                    V q=Round(a*Tau/20),s=Round((a+1)*Tau/20);
                    Quad(p+r*q,p+(r+.008f)*q,p+(r+.008f)*s,p+r*s,0xc9ffed);
                }
            }
        }
        V center=new V(0,0,4.8f);
        Rod(center,center+.18f*up,2.18f,2.18f,Slate,48);
        Rod(center+.18f*up,center+.215f*up,2.22f,2.22f,0xc7ab82,48);
        Rod(center+.215f*up,center+.25f*up,2,2,0xaaaaaa,48,2);
        Disc(center+.255f*up,1.43f,1.2f,0x737373,2);
    }

    void Lantern(V p)
    {
        Box(p+up*.075f,.55f,.15f,.55f,Slate,4);
        Box(p+up*.19f,.42f,.08f,.42f,Stone,4);
        Rod(p+.23f*up,p+.75f*up,.17f,.111f,0x786963);
        Box(p+up*.8f,.48f,.1f,.48f,Slate,4);
        Box(p+up*1.06f,.32f,.42f,.32f,0xffc568,7,0,1.52f);
        for(int j=0;j<4;j++)Box(p+Round(PI*.25f+j*PI/2)*.24f+1.065f*up,.048f,.46f,.048f,Red);
        Box(p+up*1.29f,.48f,.069f,.48f,Red);
        Rod(p+up*1.32f,p+up*1.54f,.45f,.1f,Slate,8,4);
        Lump(p+up*1.59f,.085f,.115f,.085f,Gold);
    }
    void Pavilion(V p,float s,int tiers)
    {
        for(int i=0;i<tiers;i++){
            float w=(2.06f-i*.16f)*s, h=(2.82f+i*1.54f)*s;
            V f=p+h*up;
            foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1}){
                V q=p+(a*x+b*z)*(w*.69f);
                Rod(q,q+h*up,.105f*s,.105f*s,Red);
                Rod(q,q+.29f*s*up,.19f*s,.15f*s,Slate);
                Rod(q+(h-.32f*s)*up,q+(h-.22f*s)*up,.14f*s,.14f*s,Gold);
                Box(q+(h-.135f*s)*up,.42f*s,.195f*s,.42f*s,Teal);
            }
            Box(f,w*1.81f,.15f*s,w*1.81f,Wood);
            Box(f+up*.12f*s,w*1.88f,.09f*s,w*1.88f,Gold);
            for(int j=0;j<4;j++){
                V d=Round(j*PI/2),side=Round(j*PI/2+PI/2);
                V Roof(float t,float q) => f+w*(d+side*q)*(1-t)+up*s*(.2f+1.37f*t*t+.36f*Pow(Abs(q),4)*(1-t));
                for(int k=0;k<16;k++){
                    float u=k/8f-1;
                    for(int n=0;n<5;n++){
                        float t=n*.2f;
                        V a=Roof(t,u),b=Roof(t+.2f,u),c=Roof(t+.2f,u+.125f),e=Roof(t,u+.125f);
                        Quad(a,b,c,e,k%2==0?Slate:0x344d60,4);
                        if(k%2==0)Rod(a,b,.027f*s,.027f*s,0x607988,4,4);
                        if(n==0)Rod(a,e,.055f*s,.055f*s,0x985538,6);
                        if(k==0)Rod(a,b,.085f*s,.085f*s,0x487181,6,4);
                    }
                }
                V hang=Roof(0,-1);
                Rod(hang,hang-up*s*.38f,.012f*s,.012f*s,Gold,4);
                Lump(hang-up*s*.55f,.138f*s,.221f*s,.138f*s,0xff6441,7);
                Rod(hang-up*s*.75f,hang-up*s*.95f,.021f*s,.038f*s,Gold,5);
            }
            Rod(f+1.46f*s*up,f+2.27f*s*up,.16f*s,.016f*s,Gold);
            if(i>0) Box(p+up*(h-.9f*s),w*1.27f,1.77f*s,w*1.27f,0xffce88);
        }
    }
    void Joinery()
    {
        for(int j=0;j<4;j++){
            float t=j*PI/2;
            V v=Round(t),u=Round(t+PI/2),mid=v*9.85f;
            Box(mid+.27f*up,20,.55f,.32f,Slate,4,t);
            Box(mid+.6f*up,20,.12f,.42f,Stone,4,t);
            Box(mid+1.03f*up,20,.1f,.22f,Red,4,t);
            for(int n=-10;n<=10;n++){
                V p=mid+u*n;
                Box(p+.81f*up,.13f,.56f,.13f,Wood,0,t);
                if(n%2==0){
                    Box(p+.86f*up,.18f,.85f,.18f,Red,0,t);
                    Box(p+1.28f*up,.2f,.066f,.2f,Gold,0,t);
                    Box(p+1.36f*up,.23f,.095f,.23f,Slate,4,t);
                }
                if(n==10)continue;
                for(int l=1;l<5;l++)Box(p+u*(l*.2f)+.82f*up,.036f,.32f,.036f,Red,0,t);
            }
        }
        foreach(int side in new[]{-1,1}){
            Pavilion(new V(side*7.66f,0,1.46f),1,1);
            foreach(float zz in new[]{-5.8f,-1.1f,2.1f,7f})Lantern(new V(2.31f*side,0,zz));
            foreach(float zz in new[]{-.55f,3.47f})Lantern(new V(5.57f*side,0,zz));
            V bench=new V(side*8.42f,0,1.46f);
            foreach(float dz in new[]{-.91f,.91f})Box(bench+up*.22f+z*dz,.48f,.44f,.18f,Wood);
            Box(bench+up*.46f,.62f,.105f,2.52f,Red,4);
            Box(bench+up*.392f,.57f,.028f,2.44f,Gold);
            Box(bench+up*.74f+side*x*.27f,.08f,.46f,2.46f,Wood,4);
        }
        // Rosewood table, brass edging, mortise joints and a bent bell hanger.
        V table=-z*.93f;
        foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1}){
            V q=table+x*(a*.47f)+z*(b*.21f);
            Box(q+up*.394f,.084f,.79f,.084f,Wood);
            Box(q+up*.053f,.098f,.1f,.098f,Slate);
            Box(q+up*.105f,.097f,.017f,.097f,Gold);
            Box(q+up*.671f,.094f,.02f,.094f,Gold);
        }
        Box(table+up*.71f,.99f,.125f,.47f,Dark);
        Box(table+up*.75f,1.13f,.064f,.61f,Wood);
        Box(table+up*.784f,1.16f,.014f,.632f,Gold);
        Box(table+up*.81f,1.19f,.038f,.65f,0x8d4832);
        Box(table+up*.831f,.88f,.004f,.52f,Gold);
        Box(table+up*.834f,.86f,.004f,.50f,Teal);
        V hook=table+.19f*z-.515f*x+.83f*up;
        Rod(hook,hook+.714f*up,.02f,.016f,Dark);
        Rod(hook,hook+.054f*up,.055f,.03f,Gold);
        Rod(hook+.694f*up,hook+.694f*up-.31f*z,.02f,.014f,Dark);
        Rod(hook+.694f*up-.225f*z,hook+.594f*up-.225f*z,.004f,.005f,Gold);
        Lump(hook+.694f*up-.31f*z,.023f,.024f,.023f,Gold);
    }
    void Horizon()
    {
        Box(V.zero,260,260,260,White,9);
        for(int i=0;i<90;i++){
            float t=Tau*i/90;
            V p=Round(t)*R(24,47);
            float w=R(5f,14f);
            Lump(p-up*3,w,R(6f,14f),w*.83f,i%2==0?0x50818d:0x648d98,0,1,9);
        }
        for(int i=0;i<108;i++){
            V p=Round(Tau*i/108)*R(16.5f,23.5f)-up*.78f;
            float h=R(3,7);
            for(int j=0;j<4;j++)
                Rod(p+h*(.15f+j*.16f)*up,p+h*(.55f+j*.16f)*up,h*(.34f-.041f*j),.02f,0x356964,7,4);
            Lump(p-up,5,2,5,0x4b7471);
        }
        Pavilion(new V(16,2.35f,23),1.42f,4);
        Pavilion(new V(-18,2,-13),1.43f,3);
        for(int i=0;i<16;i++){
            V p=Round(R(0,Tau))*R(35,48)+up*R(11,24);
            for(int j=0;j<6;j++)Lump(p+Round(i)*j*1.1f,R(2,4),R(.43f,1.72f),3,0xfff5ee,7);
        }
    }
    void Petals()
    {
        for(int i=0;i<430;i++){
            V p=Round(R(0,Tau))*R(.1f,8.8f)+new V(-1,-.16f,2.8f);
            float id=R(),r=R(.014f,.052f);
            V u=Round(R(0,Tau))*r,v=up*r*.59f+V.Cross(u,up)*.43f;
            Quad(p-u,p+v,p+u,p-v,White,6,id);
        }
    }
    public Mesh Build(string part)
    {
        switch(part){
            case "Terrace": Ground(); break;
            case "Pavilions": Joinery(); break;
            case "Orchard": Gardens(); break;
            case "Mountains": Horizon(); break;
            case "Petals": Petals(); break;
            default: throw new InvalidDataException(part);
        }
        var mesh=new Mesh {name=part};
        if(vertices.Count>=65535)mesh.indexFormat=IndexFormat.UInt32;
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetUVs(0,uv);
        mesh.SetTriangles(indices,0);
        mesh.RecalculateBounds();
        if(part=="Petals")mesh.bounds=new Bounds(up*3,new V(26,11,28));
        if(part=="Orchard")mesh.bounds=new Bounds(mesh.bounds.center,mesh.bounds.size+V.one*.1f);
        return mesh;
    }
}
