using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

internal sealed partial class Vale
{
    // The reflecting pools are depressions in the bank, with an uninterrupted causeway.
    float Height(float x,float z)
    {
        float a=Abs(x);
        float basin=Pow(Abs((a-5.7f)/3.79f),3)+Pow(Abs((z-8.45f)/5.57f),3);
        float margin=Clamp01((a-10.3f)*.25f)+Clamp01((z-22)*.15f);
        float verge=SmoothStep(0,1,Max((a-1.45f)*1.5f,(z-23)*.43f));
        float n=(Noise(x*.63f,z*.51f)-.5f)*.245f+(Noise(x*.17f,z*.2f)-.5f)*.42f;
        float h=.007f+n+margin*(Noise(x*.167f,z*.13f)*3+.7f);
        h+=Clamp(z-24,0,22)*.27f+Clamp(a-14,0,18)*.21f;
        h-=.63f*Clamp01(1.2f-basin);
        return Lerp(-.093f,h,verge);
    }
    void Pools()
    {
        const int cols=136,rows=200;
        foreach(int bank in new[]{-1,1}){
            for(int j=0;j<=rows;j++)for(int i=0;i<=cols;i++){
                float x=bank*5.7f+(i-cols/2)*.06f,z=8.45f+(j-rows/2)*.06f;
                float depth=-.17f-Height(x,z);
                int id=Vertex(new V(x,-.17f,z),Y,Water,1,depth);
                if(i==0||j==0)continue;
                Tri(id-cols-2,id-1,id);Tri(id-cols-2,id,id-cols-1);
            }
        }
    }
    V Base(float x,float z)=>new V(x,Height(x,z),z);
    void Boulder(V p,V size,int n,float sharp=1)
    {
        float seed=R(3,98),tone=R(.68f,1.12f);
        V tilt=new V(R(-.23f,.23f),0,R(-.17f,.17f));
        int start=points.Count;
        int bands=n/2;
        for(int j=0;j<=bands;j++){
            float b=PI*(j/(float)bands-.5f);
            for(int i=0;i<=n;i++){
                V radial=Ring(i*Tau/n);
                V d=radial*Cos(b)+Y*Sin(b);
                float Fracture(float f)=>Noise(seed+(d.x+d.y*.67f)*f,(d.z+d.y*.74f)*f)-.5f;
                float scale=.9f+sharp*(Fracture(2)*.49f+Fracture(6)*.216f+Fracture(14)*.104f);
                V q=d*scale;
                q.y=Sign(q.y)*Pow(Abs(q.y),.74f);
                q+=tilt*q.y;
                int id=Vertex(p+V.Scale(q,size),d,Rock,tone*(.92f+.17f*d.y+.13f*Fracture(14)),seed);
                if(i==0||j==0)continue;
                Tri(id-n-2,id-n-1,id);Tri(id-n-2,id,id-1);
            }
        }
        // Average incident normal vectors to keep ridges legible without hard facets.
        for(int j=1;j<bands;j++)for(int i=0;i<=n;i++){
            int id=start+j*(n+1)+i;
            V dx=points[i==n?id-n+1:id+1]-points[i==0?id+n-1:id-1];
            V dy=points[id+n+1]-points[id-n-1];
            normals[id]=V.Cross(dx,dy).normalized;
        }
    }
    // Packed Arachne slabs: vertex count, index count, curb flag, xyz+normal, indices.
    public const string Paving="Assets/Editor/Causeway.bytes";
    void Causeway()
    {
        using(var file=new BinaryReader(File.OpenRead(Paving))){
            V ReadVector()=>new V(file.ReadSingle(),file.ReadSingle(),file.ReadSingle());
            int count=file.ReadInt32();
            for(int i=0;i<count;i++){
                int first=points.Count,n=file.ReadInt32(),size=file.ReadInt32();
                float tone=file.ReadBoolean()?R(.71f,.8f):R(.94f,1.055f);
                float seed=R();
                for(int j=0;j<n;j++)Vertex(ReadVector(),ReadVector(),Paver,tone,seed);
                for(int j=0;j<size;j++)faces.Add(first+file.ReadInt32());
            }
        }
    }
    void Land()
    {
        const int cols=168;
        for(int j=0;j<148;j++)for(int i=0;i<=cols;i++){
            float x=(i-84)*.258f,z=.81f+.26f*j;
            V p=Base(x,z);
            V dx=Base(x+.04f,z)-p,dz=Base(x,z+.04f)-p;
            int id=Vertex(p,V.Cross(dz,dx).normalized,Dirt,R(.89f,1.02f),0);
            if(i==0||j==0)continue;
            Tri(id-cols-2,id-1,id);Tri(id-cols-2,id,id-cols-1);
        }
        Causeway();
        for(int i=0;i<470;i++){
            V p=Base(R(2.05f,16)*(i%2==0?1:-1),R(1.65f,25));
            if(p.y<-.27f)continue;
            float r=R(.057f,.48f);
            if(Abs(p.x)>9.9f && i%3==0)r=R(.55f,2.01f);
            Boulder(p,new V(r,r*R(.51f,1.17f),r*R(.74f,1.38f)),r>.5f?18:10);
        }
        // Partially buried, weathered terminus beyond the walkable path.
        for(int j=0;j<9;j++)
            Brick(new V(0,.11f+j*.167f,23.21f+j*.53f),5.7f-.24f*j,.31f,1.19f,Block,.79f);
        foreach(int side in new[]{-1,1})Column(new V(2.85f*side,0,25),3.81f,.42f,false);
        Arch(new V(0,3.81f,25),X,4.9f,3.72f,.68f,.92f);
    }
    // Decorative pads belong with the plants, outside the bank's walkable mesh.
    void Pads()
    {
        for(int i=0;i<66;i++){
            float x=R(3.6f,8.5f)*(i%2==0?1:-1),z=R(4.16f,12);
            if(Height(x,z)>-.21f)continue;
            for(int j=0;j<4;j++){
                V p=new V(x,-.159f+R(0,.004f),z)+Rad()*R(.01f,.35f);
                if(Height(p.x,p.z)<-.2f)WaterLily(p,R(.048f,.137f));
            }
        }
    }
    void WaterLily(V p,float r)
    {
        float seed=R(),tone=R(.8f,1.13f);
        int center=Vertex(p,Y,Pad,tone,seed);
        colors[center]=new Color32(colors[center].r,128,128,255);
        // Leave a slit on one side of the leaf. Curl the rim just above the water.
        for(int i=0;i<=48;i++){
            float a=.115f+(Tau-.23f)*i/48;
            float edge=1+.04f*Sin(7*a+seed*17)+.018f*Cos(17*a);
            V d=Ring(a+seed*Tau);
            float lift=.055f+.032f*Cos(5*a+seed*11);
            int v=Vertex(p+r*(edge*d+lift*Y),Y-d*lift,Pad,tone,seed);
            colors[v]=new Color32(colors[v].r,(byte)(128+127*Sin(a)),(byte)(128+127*Cos(a)),255);
            if(i>0)Tri(center,v-1,v);
        }
    }
    void Twig(V p,V dir,float len,float r,int order,int max)
    {
        V mid=p+dir*len*.57f+Rad()*len*.073f;
        V tip=mid+dir*len*.45f+Rad()*len*.125f+Y*len*.053f;
        Pipe(p-dir*r*.28f,mid,r,r*.74f,Bark,order<2?14:5,.98f,false);
        Pipe(mid-dir*r*.21f,tip,r*.78f,r*.51f,Bark,order<2?14:5,1,false);
        if(order<max){
            float rot=R(0,Tau);
            for(int i=0;i<3;i++){
                V q=(dir*.66f+Ring(rot+2.095f*i)*R(.48f,1.04f)+Y*R(-.21f,.64f)).normalized;
                Twig(i==0?mid:tip,q,len*R(.53f,.81f),r*.542f,order+1,max);
            }
            return;
        }
        float mood=R(.12f,.85f);
        for(int j=0;j<6;j++){
            V limb=Rad()*R(.21f,.62f)+Y*R(-.45f,.66f);
            V a=V.Lerp(mid,tip,R(.25f,1)),b=a+limb;
            Pipe(a,b,.008f,.001f,Bark,3,1,false);
            for(int m=0;m<19;m++){
                V center=a+limb*R(.16f,1.22f)+Rad()*R(.04f,.23f)+Y*R(-.18f,.18f);
                float size=R(.048f,.139f);
                V axis=Rad()*size+Y*R(-.077f,.053f);
                V across=V.Cross(axis,Y)*R(.32f,.66f)+Y*size*R(-.33f,.42f);
                Spray(center-axis-across,center-axis+across,center+axis+across,center+axis-across,Leaf,R(.72f,1.2f),Clamp01(mood+R(-.23f,.28f)));
            }
        }
    }
    void Ash(V p,float h,int depth)
    {
        float r=h*.057f;
        V last=p-Y*.32f;
        float yaw=R(0,Tau);
        for(int i=0;i<10;i++){
            V q=p+Y*(h*(i+1)*.093f)+Ring(yaw+i*.62f)*h*.045f;
            float w=r*(1-i*.089f);
            Pipe(last-Y*w*.14f,q,w*1.11f,w*.91f,Bark,18);
            if(i>1){
                V dir=(Ring(i*2.4f+yaw)+Y*R(.21f,1.25f)).normalized;
                Twig(q,dir,h*R(.13f,.23f)*(1.13f-i*.046f),w*.52f,0,depth);
            }
            last=q;
        }
        for(int j=0;j<11;j++){
            V d=Ring(j*Tau/11);
            Pipe(p+Y*r*1.6f,p+d*r*3.73f-Y*.06f,r*.54f,.043f,Bark,9);
        }
    }
    void Fir(V p,float h,int level)
    {
        Pipe(p,p+h*Y,.018f*h,.005f,Bark,8,.69f);
        float seed=R();
        for(int j=0;j<level;j++){
            float t=j/(float)level;
            V a=p+Y*h*(.115f+.88f*t);
            V f=Ring(j*2.4f+seed*Tau);
            V b=a+h*(f*R(.107f,.177f)*(1-t*.88f)-Y*R(.008f,.045f));
            V side=V.Cross(Y,f);
            int sprays=level>45?9:4;
            for(int m=0;m<sprays;m++){
                V q=V.Lerp(a,b,m/(float)sprays);
                float w=h*(1-t*.71f)*(.046f-.027f*m/sprays);
                V tip=q+f*w*1.35f+Y*w*R(.3f,1.86f);
                Spray(q-side*w,q+side*w,tip+side*w*.76f,tip-side*w*.76f,Pine,R(.49f,1.17f),seed);
                V peak=tip+side*R(-w,w); Spray(q-f*w,q+f*w,peak+f*w*.64f,peak-f*w*.64f,Pine,R(.74f,1.2f),seed);
            }
        }
    }
    void Trees()
    {
        Ash(Base(-3.09f,15.38f),9.92f,3);
        Ash(Base(5.58f,17.31f),8.91f,3);
        Ash(Base(10.41f,5.6f),7.62f,2);
        Ash(Base(-10.58f,8.01f),8.82f,2);
        for(int j=0;j<8;j++)Ash(Base(R(5.37f,14.51f)*(j%2==0?1:-1),R(20,29)),R(5.95f,10.21f),2);
        for(int i=0;i<126;i++){
            float x=R(12,24)*(i%2==0?1:-1),z=R(1,37);
            if(i>90){x=R(-18,18);z=R(27,37);}
            Fir(Base(x,z)-Y*.64f,R(4,14),i%4==0?64:35);
        }
    }
    void Lily(V p,float h,float hue)
    {
        V top=p+Y*h+Rad()*.098f;
        Pipe(p,top,.006f,.003f,Grass,4,.74f,false);
        for(int j=0;j<10;j++){
            V d=Ring(j*Tau/10+hue*2),v=V.Cross(Y,d);
            float length=R(.079f,.138f), arch=R(.04f,.089f), droop=R(-.046f,.037f), warmth=R(.64f,1.12f);
            V a=top,b=top;
            for(int k=1;k<=7;k++){
                float t=k/7f;
                V q=top+d*length*t+Y*(Sin(PI*.87f*t)*arch+droop*t)+v*.019f*Sin(5*t);
                V span=(v+.39f*Y*Sin(t*7+j))*(.002f+.014f*Sin(t*PI));
                Q(a,b,q+span,q-span,Flower,warmth*(.68f+.4f*t),hue);
                a=q-span;b=q+span;
            }
            V stamen=top+d*.082f+Y*R(.085f,.158f);
            F(top-v*.0025f,top+v*.0025f,stamen,Flower,1.2f,hue);
        }
    }
    void Meadow()
    {
        for(int j=0;j<17540;j++){
            float x=R(1.72f,13.6f)*(j%2==0?1:-1),z=R(1.41f,26.6f);
            V p=Base(x,z);
            if(p.y<-.202f)continue;
            float f=Noise(x*.38f,z*.3f);
            float h=R(.18f,.66f)*(.58f+f);
            int blades=j<6410?11:5;
            for(int i=0;i<blades;i++){
                V q=p+Rad()*R(.025f,.22f)-Y*.049f,d=Rad();
                V w=V.Cross(d,Y)*R(.0045f,.013f);
                V e=q+Y*h*R(.39f,1.14f)+d*R(.04f,.27f);
                V bend=V.Lerp(q,e,.62f)+Y*.046f;
                float hue=R(.55f,1.09f);
                Q(q-w,q+w,bend+w*.62f,bend-w*.62f,Grass,hue*.76f,f);
                F(bend-w*.62f,bend+w*.62f,e,Grass,hue*1.12f,f);
            }
            if(f>.46f && j<4480)Lily(p,h+.127f,f);
        }
        for(int i=0;i<135;i++){
            float x=R(i%5==0?0:1.38f,1.64f)*(i%2==0?1:-1);
            V p=new V(x,.032f,R(1.61f,22.5f));
            V d=Rad()*R(.017f,.083f),v=V.Cross(Y,d)*.45f;
            Q(p-d,p+v,p+d,p-v,Leaf,R(.49f,.87f),R());
        }
        Pads();
    }
    void Motes()
    {
        for(int i=0;i<1760;i++){
            V p=new V(R(-14,14),-.16f,R(1.64f,27));
            V d=Rad()*R(.008f,.033f),v=Y*d.magnitude;
            Spray(p-d-v,p+d-v,p+d+v,p-d+v,Air,R(.72f,1.17f),R());
        }
    }
    void Vista()
    {
        // Rugged radial skyline and a fragmented elevated aqueduct.
        V sky=Y*178;
        for(int i=0;i<32;i++){
            V a=Ring(i*Tau/32)*175,b=Ring((i+1)*Tau/32)*175;
            Q(a-sky,b-sky,b+sky,a+sky,Sky);
            F(sky,a+sky,b+sky,Sky);F(-sky,b-sky,a-sky,Sky);
        }
        for(int i=0;i<120;i++){
            V p=new V(0,-5,9)+Ring(Tau*i/120)*R(38,104);
            float h=R(18,60)*(.67f+.33f*Sin(i*1.17f));
            float r=R(5,16);
            Boulder(p,new V(r,h,r*.89f),28,1.28f);
        }
        for(int i=0;i<76;i++){
            float x=R(13.5f,26)*(i%2==0?1:-1),d=R(-14,39);
            float r=R(2.06f,6.71f);
            Boulder(new V(x,0,d),new V(r,R(2,11),r),24);
        }
        for(int i=-5;i<=5;i++){
            V p=new V(10*i+6,.31f,33+1.61f*i);
            float height=i==-1?11.8f:20.67f;
            Brick(p+Y*(height/2),3.18f,height,3.18f,Wall);
            for(int k=1;k<=height/3.8f;k++)
                Brick(p+Y*(k*3.8f),3.56f,.32f,3.56f,Block);
            if(i==-1)continue;
            Brick(p+Y*height,4.07f,1.34f,4.07f,Block);
            if(i<5 && i!=-2)Arch(p+new V(5,height,.805f),new V(1,0,.161f),6.56f,7.67f,1.45f,3.24f,14,i==0||i==1);
            if(i>1||i<-2)
                Brick(p+new V(5,height+9,.805f),10.34f,1.23f,4.32f,Wall,.96f,-.16f);
            if(i%3==0)Pipe(p+Y*height,p+Y*(height+R(9,16)),2.08f,.016f,Wall,8);
        }
        foreach(int s in new[]{-1,1}){
            for(int i=0;i<5;i++){
                V p=new V(s*11.62f,0,2.3f+5.69f*i);
                Column(p,6.68f,.71f,false);
                if(i<4)Arch(p+Z*2.845f+Y*6.68f,Z,4.63f,4.7f,.89f,1.51f,16,i%3==1);
            }
            for(int j=0;j<8;j++){
                V p=Base(R(6.2f,16.6f)*s,R(19,27));
                float h=R(2.7f,11.9f);
                Brick(p+Y*h*.5f,1.03f,h,1.03f,Wall);
                Brick(p+Y*h,1.35f,.46f,1.35f,Block);
            }
        }
    }
}
