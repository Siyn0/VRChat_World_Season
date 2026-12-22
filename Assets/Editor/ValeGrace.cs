using V = UnityEngine.Vector3;

internal sealed partial class Vale
{
    // Grace.shader reads signed width and progress from XY, layer and seed from UV0.
    // The centre line is evaluated in the shader so the dust follows the same bends.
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
        for(int i=0;i<5;i++)Strip(4,280,i);                // fine threads
        Motes(5,218);                                       // travelling glints
        Motes(6,23);                                        // tumbling flakes
    }
}
