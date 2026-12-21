Shader "Season/Tarn"
{
    Properties
    {
        _Seasons ("Spring Summer Autumn Winter", Vector) = (1,0,0,0)
        [HideInInspector] _RippleTime ("Ripple time", Float) = 0
        [HideInInspector] _Ripple0 ("Footfall", Vector) = (0,0,0,0)
        [HideInInspector] _Ripple1 ("Footfall", Vector) = (0,0,0,0)
        [HideInInspector] _Ripple2 ("Footfall", Vector) = (0,0,0,0)
        [HideInInspector] _Ripple3 ("Footfall", Vector) = (0,0,0,0)
        [HideInInspector] _Ripple4 ("Footfall", Vector) = (0,0,0,0)
        [HideInInspector] _Ripple5 ("Footfall", Vector) = (0,0,0,0)
        [HideInInspector] _Ripple6 ("Footfall", Vector) = (0,0,0,0)
        [HideInInspector] _Ripple7 ("Footfall", Vector) = (0,0,0,0)
        [HideInInspector] _Ripple8 ("Footfall", Vector) = (0,0,0,0)
        [HideInInspector] _Ripple9 ("Footfall", Vector) = (0,0,0,0)
        [HideInInspector] _Ripple10 ("Footfall", Vector) = (0,0,0,0)
        [HideInInspector] _Ripple11 ("Footfall", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "DisableBatching"="True" }
        // The courtyard draws its reflected geometry below the bank in the opaque pass.
        GrabPass { "_TarnReflection" }
        Pass
        {
            Cull Off
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            UNITY_DECLARE_SCREENSPACE_TEXTURE(_TarnReflection);
            float4 _Seasons;
            float _RippleTime;
            float4 _Ripple0,_Ripple1,_Ripple2,_Ripple3,_Ripple4,_Ripple5,_Ripple6,_Ripple7,_Ripple8,_Ripple9,_Ripple10,_Ripple11;
            struct Input
            {
                float4 vertex:POSITION;
                float2 data:TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output
            {
                float4 pos:SV_POSITION;
                float4 world:TEXCOORD0;
                float4 screen:TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Return height in metres and the two horizontal slopes.
            float3 swell(float2 p)
            {
                float t=_Time.y;
                float4 dx=float4(3.6,-5.4,9.5,2.6);
                float4 dz=float4(5.7,8.3,4.7,16.8);
                float4 phase=p.x*dx+p.y*dz+t*float4(2.1,-3.27,3.8,-4.2);
                float4 amp=float4(.0041,.0026,.0017,.0011);
                float4 slope=amp*cos(phase);
                return float3(dot(amp,sin(phase)),dot(slope,dx),dot(slope,dz));
            }
            Output vert(Input v)
            {
                Output o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Output,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
                p.y+=swell(p.xz).x*smoothstep(.025,.23,v.data.y);
                o.world=float4(p,v.data.y);
                o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
                o.screen=ComputeGrabScreenPos(o.pos);
                return o;
            }

            // A packet of diminishing crests travels out from each disturbance.
            float3 rings(float2 p,float4 hit)
            {
                float age=_RippleTime-hit.z;
                float3 result=0;
                [branch] if(hit.w>0 && age>=0 && age<2.4)
                {
                    float2 delta=p-hit.xy;
                    float r=length(delta);
                    float d=r-(.09+age*.98);
                    float mask=hit.w*(1-smoothstep(.14,2.4,age))*smoothstep(.008,.11,r);
                    float width=.116+.047*age;
                    float wave=d/width;
                    float envelope=exp2(-wave*wave*.8)*mask;
                    float phase=d*39+.48*sin(21*p.x+7*p.y+age*3)+.27*cos(p.y*25-p.x*9);
                    result=float3(delta/max(.01,r)*sin(phase)*.127,cos(phase))*envelope;
                }
                return result;
            }

            half4 frag(Output i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p=i.world.xz;
                float depth=i.world.w;
                float shore=smoothstep(.0,.15,depth);
                float3 view=_WorldSpaceCameraPos-i.world.xyz;
                float dist=length(view);
                view/=max(.001,dist);

                float3 wake=0;
                float4 impulses[12]={_Ripple0,_Ripple1,_Ripple2,_Ripple3,_Ripple4,_Ripple5,_Ripple6,_Ripple7,_Ripple8,_Ripple9,_Ripple10,_Ripple11};
                [unroll] for(int j=0;j<12;j++)wake+=rings(p,impulses[j]);

                float2 slope=swell(p).yz;
                float2 wind=p+float2(.11,-.062)*_Time.y;
                float2 small=swell(wind*3.5+1.7*slope).zy;
                slope+=.51*small+.25*swell(wind*7.3+small*2).yz;
                slope=(slope+wake.xy)*(.34+.66*shore);
                float3 n=normalize(float3(-slope.x,1,-slope.y));
                float facing=saturate(dot(view,n));
                float fresnel=pow(1-facing,3.4);

                float2 uv=i.screen.xy/i.screen.w;
                float2 bend=mul((float3x3)UNITY_MATRIX_V,float3(slope.x,0,slope.y)).xy;
                #if UNITY_UV_STARTS_AT_TOP
                    bend.y=-bend.y;
                #endif
                float2 offset=bend*float2(.157,.27)*shore/(1+.072*dist);
                float2 sampleUV=clamp(uv+offset,.001,.999);
                #if defined(UNITY_SINGLE_PASS_STEREO)
                    sampleUV=UnityStereoClamp(sampleUV,unity_StereoScaleOffset[unity_StereoEyeIndex]);
                #endif
                float3 mirror=UNITY_SAMPLE_SCREENSPACE_TEXTURE(_TarnReflection,sampleUV).rgb;
                float3 deep=(float3(.068,.177,.183)*_Seasons.x+float3(.042,.101,.193)*_Seasons.y
                           +float3(.126,.166,.142)*_Seasons.z+float3(.114,.212,.283)*_Seasons.w);
                float3 light=(float3(.86,.96,1)*_Seasons.x+float3(.5,.66,1)*_Seasons.y
                            +float3(1,.82,.56)*_Seasons.z+float3(.76,.91,1)*_Seasons.w);
                float3 water=GammaToLinearSpace(deep)*lerp(1.5,.8,smoothstep(0,.53,depth));
                float bottom=sin(p.x*11+sin(p.y*6))*sin(p.y*14+p.x*4);
                water=lerp(water*float3(1.85,1.05,.72)*(1+.19*bottom),water,smoothstep(0,.22,depth));
                float3 col=lerp(water,mirror*float3(.8,.93,1),.29+.57*fresnel);
                float3 halfDir=normalize(view+normalize(float3(.52,1,.49)));
                float spec=pow(saturate(dot(n,halfDir)),380);
                float glint=pow(saturate(.31+5.4*dot(slope,float2(.6,.8))),5);
                col*=1+.51*clamp(wake.z,-1,1);
                float crest=pow(saturate(wake.z),2)*(.3+.7*saturate(.5+small.y*12));
                col+=light*(.42*spec+.09*glint+.042*crest*shore);
                return half4(col,1);
            }
            ENDCG
        }
    }
}
