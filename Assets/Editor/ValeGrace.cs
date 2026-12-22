using V = UnityEngine.Vector3;
using static UnityEngine.Mathf;

internal sealed partial class Vale
{
    // Opaque flakes belong to the hall mesh so they occlude the far side of the glow.
    void AshBed()
    {
        const int ash=31;
        V origin=new V(0,0,-7.1f);
        float Height(V p)
        {
            float r=p.x*p.x/.111f+p.z*p.z/.088f;
            float slope=Clamp01(1-r*(.82f+.37f*Noise(p.x*11,p.z*11)));
            return slope*(.107f*slope+.024f*(Noise(p.x*15,p.z*15)-.4f));
        }
        V Surface(V p)=>origin+p+Y*Height(p);

        // A shallow bed of darker powder fills the gaps between the pale scales.
        V Powder(V p)=>Surface(p)-Y*.005f;
        const int sides=72;
        for(int i=0;i<sides;i++){
            V a=Ring(Tau*i/sides)*.34f, b=Ring(Tau*(i+1)/sides)*.34f;
            F(Powder(V.zero),Powder(a/12),Powder(b/12),ash,.55f);
            for(int j=1;j<12;j++){
                float u=j/12f,v=(j+1)/12f;
                Q(Powder(a*u),Powder(a*v),Powder(b*v),Powder(b*u),ash,R(.41f,.59f));
            }
        }

        // Broken edges, tilted ridges and thin dark undersides on overlapping flakes.
        var rim=new V[9];
        void Flake(V p,float angle,float length,float width,float lift,float tone)
        {
            V axis=Ring(angle)*length,across=Ring(angle+Tau*.25f)*width;
            float seed=R();
            V peak=Surface(p+axis*R(-.32f,.25f))+Y*lift;
            for(int j=0;j<rim.Length;j++){
                float a=Tau*(j+R(-.23f,.23f))/rim.Length;
                V offset=axis*Cos(a)*R(.76f,1.25f)+across*Sin(a)*R(.58f,1.32f);
                rim[j]=Surface(p+offset)+Y*lift*R(.06f,.72f);
            }
            for(int j=0;j<rim.Length;j++){
                V a=rim[j],b=rim[(j+1)%rim.Length];
                F(peak,a,b,ash,tone*R(.94f,1.03f),seed);
                Q(a,b,b-Y*lift,a-Y*lift,ash,tone*.49f,seed);
            }
        }
        for(int i=0;i<385;i++){
            float a=R(0,Tau),r=.294f*Sqrt(R());
            V p=Ring(a)*r;
            p.z*=.9f;
            Flake(p,a+R(-.84f,.84f),R(.02f,.072f),R(.008f,.029f),R(.004f,.014f),R(.69f,1.11f));
        }
        for(int i=0;i<460;i++){
            float a=R(0,Tau);
            V p=Ring(a)*R(.19f,.43f);
            float size=R(.002f,.018f);
            Flake(p,a+R(-1.6f,1.6f),size,size*R(.24f,.78f),size*R(.16f,.45f),R(.5f,1.04f));
        }
        // Narrow curls of cinder break up the outline without protruding like grass.
        for(int i=0;i<114;i++){
            float a=R(0,Tau),r=R(.025f,.29f),length=R(.06f,.148f);
            V start=Ring(a)*r,along=Ring(a+R(-.8f,.8f)),side=V.Cross(Y,along);
            V prev=Surface(start);
            float curl=R(-.019f,.019f),width=R(.0011f,.0039f),tone=R(.48f,.92f);
            for(int j=1;j<=6;j++){
                float u=j/6f;
                V end=Surface(start+along*(length*u)+side*(curl*Sin(5*u)))+Y*(.019f*Sin(PI*u));
                Pipe(prev,end,width*(1.16f-u),width*(1-u),ash,5,tone,false);
                prev=end;
            }
        }
    }

    // Grace.shader reads signed width and progress from XY, layer and seed from UV0.
    // Each ribbon has a separate set of threads, glints and flakes (layers 4-6 and 7-9).
    void Grace()
    {
        void Strip(int layer,int steps,float seed)
        {
            for(int i=0;i<=steps;i++){
                float t=(float)i/steps;
                int j=Vertex(new V(-1,t,0),Z,layer,1,seed);
                Vertex(new V(1,t,0),Z,layer,1,seed);
                if(i==0)continue;
                Tri(j-2,j-1,j);
                Tri(j,j-1,j+1);
            }
        }
        void Motes(int layer,int count)
        {
            for(int i=0;i<count;i++)
                Q(-X-Y,X-Y,X+Y,Y-X,layer,1,(i+R())/count);
        }

        Q(-X-Y,X-Y,X+Y,Y-X,0);                              // stone glow
        for(int i=0;i<12;i++)Strip(1,48,i);                // circling light
        for(int i=0;i<14;i++)Strip(2,64,i);                // suspended flame
        Motes(3,124);                                       // sparks close to the flame
        for(int layer=4;layer<=7;layer+=3){
            for(int i=0;i<5;i++)Strip(layer,144,i);
            Motes(layer+1,110);
            Motes(layer+2,11);
        }
    }
}
