using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

internal sealed partial class Vale
{
    // A two-centred lancet, made of individual voussoirs and concentric rolls.
    void Arch(V p,V u,float width,float height,float thick,float depth,int steps=18,bool broken=false)
    {
        V v=V.Cross(u,Y)*depth*.5f;
        float r=width*.5f,off=(height*height-r*r)/(2*r),radius=r+off;
        float stop=Atan2(height,off);
        foreach(int side in new[]{-1,1}){
            V Pt(float t,float inset)=>p+u*(side*((radius+inset)*Cos(t)-off))+Y*((radius+inset)*Sin(t));
            int end=broken?(int)R(3,steps*.83f):steps;
            for(int i=0;i<end;i++){
                float a=stop*(i+.013f)/steps,b=stop*(i+.987f)/steps;
                float h=thick*(broken?R(.72f,1.06f):1);
                V l=Pt(a,0),m=Pt(b,0),n=Pt(b,h),o=Pt(a,h);
                float tone=R(.78f,1.04f),seed=R();
                foreach(int dir in new[]{-1,1}){
                    V f=v*dir;
                    Q(l+f,m+f,n+f,o+f,Block,tone,seed);
                    if(steps<10)continue;
                    Pipe(l+f,m+f,thick*.13f,thick*.13f,Block,8,1.07f,false);
                    Pipe(n+f,o+f,thick*.07f,thick*.07f,Block,6,.9f,false);
                    if(!broken)Pipe(Pt(a,h*.25f)+f,Pt(b,h*.25f)+f,.019f,.019f,Gold,5,.81f,false);
                }
                Q(l-v,l+v,m+v,m-v,Block,tone,seed);
                Q(n-v,n+v,o+v,o-v,Block,tone,seed);
                Q(l-v,l+v,o+v,o-v,Block,.58f,seed);Q(m-v,n-v,n+v,m+v,Block,.58f,seed);
            }
        }
    }
    void Column(V p,float h,float r,bool ornate)
    {
        Brick(p+Y*.15f,r*3.5f,.3f,r*3.5f,Block,.73f);
        Brick(p+Y*.36f,r*3.18f,.15f,r*3.18f);
        int div=ornate?32:14;
        void Course(float y,float a,float b,float length,int k=Block)
            =>Pipe(p+Y*y,p+Y*(y+length),r*a,r*b,k,div,R(.78f,1));
        Course(.42f,1.57f,1.16f,.28f);
        int count=CeilToInt(h/.74f);
        float interval=(h-1.31f)/count;
        for(int i=0;i<count;i++)Course(.7f+i*interval,1.04f,1.035f,interval-.009f);
        Course(h-.625f,1.16f,1.56f,.37f);
        Brick(p+Y*(h-.13f),r*3.32f,.26f,r*3.32f);
        foreach(float y in new[]{.45f,.67f,.79f,h-.7f,h-.57f,h-.32f})
            Course(y,y<.6f||y>h-.4f?1.61f:1.26f,y<.6f||y>h-.4f?1.57f:1.24f,.076f);
        if(!ornate)return;
        for(int j=0;j<12;j++){
            V q=p+Ring(j*Tau/12)*r;
            Pipe(q+Y*.735f,q+Y*(h-.56f),r*.16f,r*.16f,Block,8,R(.75f,1.07f));
            Pipe(q+Y*(h-.58f),q+Y*(h-.34f)+Ring(j*Tau/12)*r*.36f,r*.17f,r*.24f,Gold,7,.64f);
        }
        foreach(float y in new[]{.86f,h-.74f,1.42f,1.51f})Course(y,1.195f,1.19f,.033f,Gold);
    }
    void Hall()
    {
        // Three open bays. The nave has a high barrel vault and transverse stone ribs.
        for(int row=0;row<4;row++){
            float d=.65f-row*5.15f;
            foreach(int s in new[]{-1,1}){
                Column(new V(s*4.5f,0,d),5.32f,.53f,true);
                Column(new V(s*10.74f,0,d),5.32f,.48f,true);
                Arch(new V(s*7.62f,5.32f,d),X,5.38f,4.3f,.53f,.86f);
                if(row!=3){
                    Arch(new V(s*4.5f,5.32f,d-2.575f),Z,4.26f,3.63f,.54f,.86f);
                    Arch(new V(s*10.74f,5.32f,d-2.575f),Z,4.26f,3.63f,.54f,.86f);
                }
            }
            Arch(new V(0,5.32f,d),X,8.12f,5.6f,.78f,1.02f,26);
        }
        foreach(int s in new[]{-1,1}){
            Brick(new V(s*11.32f,5.7f,-7),.79f,11.4f,16.6f,Wall,.76f);
            for(int j=0;j<3;j++){
                float d=-1.93f-5.15f*j;
                Brick(new V(s*10.86f,1,d),.32f,2,4.6f,Wall,.67f);
                Brick(new V(s*10.73f,2.05f,d),.48f,.18f,4.68f,Block);
                for(int m=-1;m<=1;m++){
                    V p=new V(s*10.87f,2.17f,d+m*1.19f);
                    Q(p-Z*.48f,p+Z*.48f,p+Z*.48f+Y*3.7f,p-Z*.48f+Y*3.7f,Glass,.7f,m+2);
                    F(p+Y*5.17f,p+Z*.48f+Y*3.7f,p-Z*.48f+Y*3.7f,Glass,.92f);
                    Arch(p+Y*3.72f,Z,1,1.47f,.13f,.27f,9);
                    foreach(int a in new[]{-1,1})
                        Pipe(p+Z*(.526f*a),p+Z*(.526f*a)+Y*3.8f,.105f,.105f,Block,10);
                    for(int j2=0;j2<11;j2++)
                        Pipe(p+Y*(j2*.346f)-Z*.49f-X*s*.021f,p+Y*(j2*.346f)+Z*.49f-X*s*.021f,.012f,.012f,Gold,5);
                }
            }
            for(int j=0;j<24;j++){
                float a=j*1.363f/24,b=(j+1)*1.363f/24;
                V Vault(float t)=>new V(s*(5.824f*Cos(t)-1.202f),5.32f+6.28f*Sin(t),0);
                V m=Vault(a),n=Vault(b);
                Q(m+Z*.82f,n+Z*.82f,n-Z*15.14f,m-Z*15.14f,Wall,.76f);
                Pipe(m+Z*.73f,n+Z*.73f,.19f,.19f,Block,9);
            }
            Brick(new V(s*7.78f,9.96f,-7),6.56f,.46f,16,Wall);
            Brick(new V(s*7.46f,10.63f,-7),6.9f,1.36f,16,Wall);
            Brick(new V(s*4.52f,7.43f,-7),.43f,5,15.36f,Wall);
        }
        Brick(new V(0,5.9f,-15.42f),22.6f,11.85f,.72f,Wall);
        // Crenellated side galleries, articulated gable and four buttress pinnacles.
        foreach(int s in new[]{-1,1}){
            foreach(float y in new[]{9.93f,10.12f,11.27f})
                Brick(new V(s*7.54f,y,1.15f),6.95f,.16f,.45f,Block,.9f);
            for(int j=0;j<13;j++){
                V c=new V(s*(4.78f+j*.49f),10.21f,1.14f);
                Pipe(c,c+Y*.84f,.071f,.068f,Block);
                Arch(c+X*(s*.245f)+Y*.622f,X,.43f,.354f,.092f,.198f,6);
                if(j%2==0)Brick(c+Y*1.45f,.57f,.53f,.53f,Block);
            }
            foreach(float offset in new[]{4.54f,10.74f}){
                V p=new V(s*offset,5.36f,1.14f);
                Brick(p+Y*3.2f,1.08f,6.4f,1.07f,Wall);
                foreach(float y in new[]{.21f,1,4.41f,6.25f,6.48f})
                    Brick(p+Y*y,1.46f,.204f,1.42f);
                for(int j=0;j<8;j++){
                    V d=Ring(j*PI/4);
                    V corner=p+.568f*d;
                    Pipe(corner,corner+Y*7.65f,.139f,.102f,Block,12);
                    Pipe(corner+Y*7.59f,corner+Y*8.77f,.173f,.004f,Block);
                }
                Pipe(p+6.49f*Y,p+7.92f*Y,.65f,.54f,Wall,12);
                Pipe(p+7.87f*Y,p+Y*(offset>6?11.42f:10.42f),.73f,.011f,Block,12);
                for(int j=0;j<3;j++)Disk(p+Z*.548f+Y*(1.61f+j*1.02f),X,Y,.28f,.346f,32,Gold,.57f);
            }
            for(int j=0;j<22;j++){
                float a=j/22f,b=(j+1)/22f;
                V Ridge(float t)=>new V(s*t*4.52f,13.56f-t*2.09f,1.04f);
                float Floor(float t)=>5.32f+Sqrt(Max(0,6.12f*6.12f-Pow(t*4.52f+1.824f,2)));
                V lhs=Ridge(a),rhs=Ridge(b);
                Q(lhs,rhs,new V(rhs.x,Floor(b),1.04f),new V(lhs.x,Floor(a),1.04f),Wall,.83f);
                Pipe(lhs,rhs,.167f,.167f,Block);
                if(j%2==0)Pipe(lhs,lhs+Y*.45f,.116f,.013f,Block);
                Q(lhs,rhs,rhs-Z*16.18f,lhs-Z*16.18f,Block,.68f);
            }
        }
        V medallion=new V(0,12.21f,1.093f);
        Disk(medallion,X,Y,0,.81f,56,Glass);
        Disk(medallion+Z*.018f,X,Y,.77f,.901f,56,Gold);
        for(int i=0;i<8;i++){
            V d=X*Cos(i*PI/4)+Y*Sin(i*PI/4);
            Disk(medallion+d*.51f+Z*.025f,X,Y,.156f,.192f,28,Gold);
        }
        // Rear rose window. Radial bronze tracery encloses a four-season sun.
        V rose=new V(0,6.01f,-15.018f);
        Disk(rose,X,Y,0,3.41f,128,Glass);
        for(int i=0;i<32;i++){
            V dir=X*Cos(i*Tau/32)+Y*Sin(i*Tau/32);
            V p=rose+dir*2.56f+.08f*Z;
            if(i%2==0)Disk(p,X,Y,.45f,.506f,32,Gold);
            Pipe(rose+dir*.73f+Z*.094f,rose+dir*3.37f+.094f*Z,.036f,.036f,Gold,7);
            if(i%2==0)Disk(rose+dir*1.49f+.11f*Z,X,Y,.267f,.312f,24,Gold);
        }
        foreach(float r in new[]{.72f,.85f,2f,2.12f,3.14f,3.34f,3.41f,3.61f})
            Disk(rose+Z*.13f,X,Y,r,r+.063f,96,Gold);
        Disk(rose+Z*.145f,X,Y,0,.71f,72,Fire,.78f);
        // Dark flagstones and a bronze calendar set flush into the floor.
        Brick(new V(0,-.208f,-7.35f),22,.28f,17.12f,Rock,.29f);
        for(int j=0;j<16;j++)for(int k=-10;k<=10;k++)
            Brick(new V(k*1.1f,-.056f,.78f-1.044f*j),1.096f,.11f,1.039f,Block,R(.54f,.92f),0,.014f);
        V circle=new V(0,.005f,-7.1f);
        foreach(float r in new[]{.93f,1,1.28f,2.92f,3.01f,3.49f,3.58f})Disk(circle,X,Z,r,r+.038f,160,Gold);
        for(int i=0;i<96;i++){
            V d=Ring(Tau*i/96),v=V.Cross(d,Y);
            F(circle+3.45f*d+v*.025f,circle+d*(i%4==0?3.04f:3.25f),circle+3.45f*d-v*.025f,Gold);
            if(i%4==0){
                F(circle+d*2.84f,circle+d*1.31f-v*.12f,circle+d*1.31f+v*.12f,Gold,.69f);
                Disk(circle+d*2.42f+Y*.003f,X,Z,.29f,.303f,32,Gold);
            }
        }
    }
    void Candle(V p,float h,float r)
    {
        Pipe(p,p+h*Y,r,r*.94f,28,10,1.2f);
        V q=p+h*Y;
        Pipe(q,q+.055f*Y,.012f,.028f,Fire,6);
        Pipe(q+.055f*Y,q+.147f*Y+.023f*X,.028f,.002f,Fire,6);
    }
    void Interior()
    {
        V table=-Z*.93f;
        Brick(table+Y*.774f,1.37f,.12f,.75f,Wood);
        Brick(table+Y*.731f,1.39f,.03f,.77f,Gold);
        Brick(table+Y*.648f,1.24f,.14f,.65f,Wood);
        foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1}){
            V p=table+X*.518f*a+Z*.23f*b;
            Pipe(p,p+Y*.62f,.057f,.09f,Wood,18);
            for(int j=0;j<5;j++)Pipe(p+Y*(.064f+j*.107f),p+Y*(.088f+j*.107f),.08f,.082f,Gold);
        }
        V hook=table+.19f*Z-.515f*X+.83f*Y;
        Pipe(hook,hook+.714f*Y,.019f,.014f,Gold);
        Pipe(hook,hook+.054f*Y,.055f,.03f,Gold);
        Pipe(hook+.694f*Y,hook+.694f*Y-.31f*Z,.02f,.014f,Gold);
        Pipe(hook+.694f*Y-.225f*Z,hook+.594f*Y-.225f*Z,.004f,.005f,Gold);
        foreach(int s in new[]{-1,1}){
            for(int j=0;j<3;j++){
                V p=new V(8.86f*s,0,-1.925f-5.15f*j);
                Brick(p+Y*.385f,.91f,.11f,3.55f,Wood);
                Brick(p+Y*.905f+.4f*X*s,.124f,.96f,3.56f,Wood);
                for(int n=-1;n<=1;n++){
                    Brick(p+Y*.501f+Z*n*1.1f,.74f,.151f,1.053f,Cloth);
                    Brick(p+Y*.88f+Z*n*1.1f+X*.28f*s,.18f,.72f,1.053f,Cloth);
                }
                foreach(int m in new[]{-1,1}){
                    Brick(p+Y*.389f+Z*m*1.72f,.88f,.78f,.16f,Wood);
                    Brick(p+Y*.79f+Z*m*1.72f,.88f,.055f,.17f,Gold);
                }
            }
            for(int j=0;j<4;j++){
                V p=new V(s*3.38f,0,.18f-5.15f*j);
                Pipe(p,p+Y*.24f,.38f,.18f,Gold,24);
                Pipe(p+Y*.24f,p+Y*1.34f,.097f,.055f,Gold,16);
                Pipe(p+Y*1.25f,p+Y*1.47f,.082f,.346f,Gold,28);
                for(int k=0;k<7;k++)Candle(p+Y*1.47f+Ring(Tau*k/7)*.22f,R(.12f,.41f),.049f);
                for(int k=0;k<10;k++)Candle(p+Rad()*R(.39f,.73f),R(.08f,.42f),R(.041f,.079f));
            }
            // Embroidered hanging standards between the pillars.
            foreach(float d in new[]{-4.75f,-9.9f,-14.72f}){
                V p=new V(6.09f*s,2.12f,d+.34f);
                V Banner(float u,float h)=>p+X*u+Y*h+Z*(.094f*Sin(u*14+h*.4f)+.03f*Cos(u*23));
                Pipe(p+Y*4.6f-X*1.1f,p+Y*4.6f+X*1.1f,.045f,.045f,Gold);
                for(int i=-22;i<22;i++){
                    float a=i*.04f,b=a+.04f;
                    for(int j=0;j<16;j++){
                        float u=j/16f,v=(j+1)/16f;
                        V Pt(float w,float t)=>Banner(w,Lerp(Abs(w)*.74f,4.61f,t));
                        Q(Pt(a,u),Pt(b,u),Pt(b,v),Pt(a,v),i==-21||i==20||j==0?Gold:Cloth);
                    }
                }
                foreach(float r in new[]{.36f,.49f})Disk(p+Y*2.86f+Z*.126f,X,Y,r,r+.031f,52,Gold);
                for(int i=0;i<12;i++){
                    V dir=X*Sin(Tau*i/12)+Y*Cos(Tau*i/12),v=V.Cross(dir,Z);
                    V c=p+Y*2.86f+Z*.131f;
                    F(c+dir*.28f+v*.044f,c+dir*(i%3==0?.72f:.544f),c+dir*.28f-v*.044f,Gold);
                }
            }
        }
        V chandelier=new V(0,5.63f,-7.1f);
        for(int i=0;i<64;i++){
            V a=chandelier+Ring(i*Tau/64)*2.31f,b=chandelier+Ring((i+1)*Tau/64)*2.31f;
            Pipe(a,b,.075f,.075f,Gold,10);
            Pipe(a+.26f*Y,b+.26f*Y,.032f,.032f,Gold,7);
            if(i%2==0){Pipe(a,a+.32f*Y,.033f,.027f,Gold); Candle(a+.32f*Y,.25f,.054f);}
            if(i%8==0)Pipe(a,chandelier+Y*4.96f,.019f,.019f,Gold,6);
        }
        Pipe(chandelier+Y*4.86f,chandelier+Y*6,.08f,.08f,Gold);
        AshBed();
    }
}
