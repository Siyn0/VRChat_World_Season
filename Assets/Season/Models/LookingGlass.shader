Shader "Season/Looking Glass"
{
    Properties
    {
        _Hall ("Baked hall reflection", Cube) = "" {}
        [HideInInspector] _Lit ("On", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            samplerCUBE _Hall;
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
            half4 frag(Pixel i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                int k=(int)round(i.detail.z);
                float3 n=normalize(i.normal), view=normalize(i.view);
                float2 p=i.detail.xy;
                // A slightly convex, smoked silver backing softens the window and candles.
                if(k==3){
                    float3 curve=mul((float3x3)unity_ObjectToWorld,float3(p.x*.21,p.y*.27,p.y*.093));
                    float3 ray=reflect(-view,normalize(n+curve));
                    float3 room=texCUBElod(_Hall,float4(ray,.55)).rgb;
                    float3 silver=lerp(float3(.017,.022,.025),float3(.058,.08,.092),saturate(.5+.5*p.y));
                    float3 glass=silver+room*float3(.55,.59,.61)/(1+2.55*room);
                    glass*=1-.47*smoothstep(.71,1,dot(p,p));
                    return half4(glass,1);
                }
                // Same ambient and key light as the enamel dial. UV0 carries the finish.
                float3 base=k==0 ? float3(.44,.254,.133) : float3(.755,.54,.274);
                if(k==2)base=float3(.095,.17,.22);
                if(k==4)base=float3(.094,.452,.411);
                if(k==5)base=float3(.83,.73,.52);
                float3 ray=reflect(-view,n);
                float3 light=ShadeSH9(half4(n,1))+.58*_LightColor0.rgb*saturate(dot(n,_WorldSpaceLightPos0.xyz));
                float3 room=texCUBElod(_Hall,float4(ray,2.6)).rgb;
                float3 c=GammaToLinearSpace(base)*(light+room*.55);
                float glint=pow(saturate(dot(ray,_WorldSpaceLightPos0.xyz)),24);
                c+=.14*_LightColor0.rgb*glint+room*.043;
                // A pair of soft highlights follows the turned brass lip.
                if(k==1){
                    float2 radial=p*rsqrt(.001+dot(p,p));
                    float shine=pow(abs(dot(radial,normalize(float2(-.53+.3*view.x,.85)))),10);
                    c+=float3(.165,.098,.035)*shine*(1-smoothstep(1.32,1.48,length(p)));
                }
                c*=lerp(.55,1,smoothstep(-2.4,-2.1,p.y));
                // Only the stone above the oval lights up when the player mirror is on.
                if(k==4 && p.y>1.04)c+=_Lit*float3(.055,.43,.32)*(.32+.68*saturate(dot(n,view)));
                return half4(c,1);
            }
            ENDCG
        }
    }
}
