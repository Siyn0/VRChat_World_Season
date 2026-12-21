Shader "Season/Courtyard"
{
    Properties
    {
        _Seasons ("Spring Summer Autumn Winter", Vector) = (1,0,0,0)
        _Shade ("Courtyard depth", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Input
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 data : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output
            {
                float4 pos : SV_POSITION;
                float3 p : TEXCOORD0;
                half3 color : COLOR;
                float kind : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            float4 _Seasons;
            sampler2D _Shade;
            float shadeAt(float2 uv, float y)
            {
                float2 d = float2(.00095, .00046);
                float2 e = float2(-d.y,d.x);
                float4 h = float4(tex2D(_Shade,uv+d).r, tex2D(_Shade,uv-d).r,
                                  tex2D(_Shade,uv+e).r, tex2D(_Shade,uv-e).r);
                return dot(smoothstep(.075,.24,h*8-y),.25);
            }
            float3 year(float3 a, float3 b, float3 c, float3 d)
            {
                return a*_Seasons.x+b*_Seasons.y+c*_Seasons.z+d*_Seasons.w;
            }
            Output vert(Input v)
            {
                Output o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Output, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float k = v.data.x;
                float3 p = v.vertex.xyz;
                float3 color = v.color.rgb;
                float t = _Time.y;
                // Vertex colours hold display-space tones and hand-baked lighting.
                if (k == 1 || k == 5 || k == 8)
                {
                    float warmth = v.data.y;
                    color *= year(lerp(float3(.97,.41,.57),float3(1.08,.89,.86),warmth),
                                  lerp(float3(.10,.52,.37),float3(.74,.90,.28),warmth),
                                  lerp(float3(.87,.19,.09),float3(1.12,.79,.17),warmth),
                                  lerp(float3(.51,.67,.81),float3(1,1.04,1.08),warmth));
                    if (k == 1) p.xz += .032*sin(t*1.7+p.z*1.3+p.y)*float2(1,.47);
                }
                if (k == 2)
                    color *= year(float3(.58,.78,.43),float3(.29,.69,.43),float3(.87,.62,.25),float3(.87,.93,1.03));
                if (k == 3)
                    color *= year(float3(.18,.71,.69),float3(.05,.64,.69),float3(.32,.62,.59),float3(.62,.83,.94));
                if (k == 4)
                    color = lerp(color,float3(.89,.94,1)*v.data.y,_Seasons.w*.94);
                if (k == 6)
                {
                    // A whole petal follows one trajectory, even as it wraps to the top.
                    float id = v.data.y;
                    float u = frac(id + t*(.067+.042*frac(id*67)));
                    p.y += lerp((1-u)*6.8, .9+1.8*frac(id*21)+.48*sin(id*37+t), _Seasons.y);
                    p.x += sin(t*1.37+id*96)*.5+u*1.9;
                    p.z += cos(t*.92+id*187)*.44;
                    color = year(float3(1,.76,.86),float3(1,1,.53)*(.94+.21*sin(id*73+t*3)),float3(1,.50,.09),float3(1,1,1));
                }
                if (k != 7 && k != 9)
                    color *= year(float3(1,.99,1),float3(.97,1,.99),float3(1.08,.945,.84),float3(.92,.96,1.02));
                o.color = color;
                o.p = mul(unity_ObjectToWorld,float4(p,1)).xyz;
                o.pos = UnityObjectToClipPos(float4(p,1));
                o.kind = k;
                return o;
            }
            half4 frag(Output i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 p = i.p;
                float3 color = i.color;
                float3 haze = year(float3(1,.87,.81),float3(.80,.96,1),float3(1,.81,.58),float3(.83,.88,.99));
                if (i.kind > 8.5)
                {
                    float3 ray = normalize(p - _WorldSpaceCameraPos);
                    float3 sky = year(float3(.27,.67,.87),float3(.09,.55,.85),float3(.37,.55,.76),float3(.42,.59,.80));
                    color = lerp(haze,sky,smoothstep(.018,.77,ray.y));
                    float d = length(ray-normalize(float3(-.79,.54,1)));
                    color += float3(.28,.19,.075)*exp(-d*5);
                    color = lerp(color,float3(1.24,1.15,.83),1-smoothstep(.064,.066,d));
                }
                else
                {
                    if (abs(i.kind-3)<.1)
                    {
                        float2 q = p.xz;
                        float t = _Time.y;
                        float w = sin(q.y*29+sin(q.x*4.3+t)+t*1.6)+sin(q.y*23-q.x*1.3-t*1.3);
                        color += .23*smoothstep(1.75,2,w)+.021*w;
                        color += .08*saturate(1-normalize(_WorldSpaceCameraPos-p).y);
                    }
                    float dist = distance(_WorldSpaceCameraPos,p);
                    if (i.kind < 5.5 && max(abs(p.x),abs(p.z)) < 11)
                    {
                        float2 uv=(p.xz+float2(.61,.38)*p.y)/24+.5;
                        float shadow = shadeAt(uv,p.y);
                        color *= lerp(1,float3(.70,.77,.87),shadow);
                        float dapples = sin(p.x*10+p.z*4)*sin(p.z*11.3+p.y*2.4);
                        color += .024*dapples*(1-shadow);
                        if (abs(i.kind-3)<.1)
                        {
                            float2 bank=abs(float2(abs(p.x)-3.75,p.z-2.6))/float2(1.81,3.2);
                            color*=1-.27*smoothstep(.73,1,max(bank.x,bank.y));
                        }
                    }
                    color = lerp(color,haze,.84*smoothstep(9,54,dist));
                }
                return half4(GammaToLinearSpace(max(color,0)),1);
            }
            ENDCG
        }
    }
}
