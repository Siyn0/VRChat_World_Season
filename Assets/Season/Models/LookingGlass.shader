Shader "Season/Looking Glass"
{
    Properties { [HideInInspector] _Lit ("On", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            half _Lit;
            struct Vertex
            {
                float4 pos:POSITION;
                float3 normal:NORMAL;
                float2 finish:TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Pixel
            {
                float4 pos:SV_POSITION;
                float3 normal:TEXCOORD0;
                float3 view:TEXCOORD1;
                float3 detail:TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Pixel vert(Vertex v)
            {
                Pixel o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Pixel,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.pos);
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.view=WorldSpaceViewDir(v.pos);
                o.detail=float3(v.pos.x/.075,(v.pos.y-.228)/.095,v.finish.x);
                return o;
            }
            float shine(float2 p)
            {
                float2 q=abs(p);
                return pow(saturate(1-sqrt(q.x)-sqrt(q.y*.67)),.65);
            }
            half4 frag(Pixel i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                int k=(int)round(i.detail.z);
                float3 n=normalize(i.normal), view=normalize(i.view);
                float3 ray=reflect(-view,n);
                float light=saturate(dot(n,normalize(float3(-.5,.95,-.6))));
                float edge=pow(1-saturate(dot(view,n)),3);
                float polish=pow(saturate(1-abs(ray.y-.52)),12);
                float3 base=k==0 ? float3(.52,.29,.135) : float3(.96,.709,.314);
                if(k==2)base=float3(.07,.18,.27);
                if(k==4)base=lerp(float3(.09,.62,.64),float3(.39,1.42,1.34),_Lit);
                if(k==5)base=float3(.98,.888,.66);
                float3 c=base*(.54+.52*light+.28*edge)+polish*float3(.36,.28,.17);
                if(k==3){
                    float2 p=i.detail.xy;
                    float r=length(p);
                    float band=p.x-.8*p.y+.14*ray.x;
                    float sheen=.19*exp(-38*pow(abs(band+.43),2))+.18*exp(-460*pow(abs(band+.1),2));
                    float glints=shine((p-float2(.35,.32))*3.6)+shine((p-float2(.56,.54))*8.3);
                    float3 sky=lerp(float3(.26,.48,.59),float3(.83,.925,.962),saturate(.53+p.y*.53+ray.y*.18));
                    c=sky+sheen+glints+.13*edge;
                    c=lerp(c,c*float3(.58,1,1.18)+float3(.03,.15,.21),_Lit);
                    c*=1-.34*smoothstep(.86,1,r);
                }
                return half4(GammaToLinearSpace(c),1);
            }
            ENDCG
        }
    }
}
