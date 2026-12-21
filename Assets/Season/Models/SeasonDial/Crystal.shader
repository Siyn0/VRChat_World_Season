Shader "Season/Dial Crystal"
{
    Properties
    {
        _Tint ("Edge tint", Color) = (0.48,0.91,1,1)
        _Opacity ("Clear center", Range(0,1)) = 0.055
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Cull Back
            Blend One OneMinusSrcAlpha
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Input
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            half4 _Tint;
            half _Opacity;
            Varyings vert(Input v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Varyings, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 n = normalize(i.normal);
                half3 v = normalize(UnityWorldSpaceViewDir(i.world));
                half3 r = reflect(-v,n);
                half rim = pow(1.0h-saturate(dot(n,v)), 2.6h);
                half shine = pow(saturate(dot(r,normalize(half3(-0.52,0.83,-0.18)))), 64.0h);
                half3 sky = DecodeHDR(UNITY_SAMPLE_TEXCUBE(unity_SpecCube0,r), unity_SpecCube0_HDR);
                half alpha = saturate(_Opacity + rim * 0.82h + shine * 0.6h);
                return half4(alpha * (_Tint.rgb * 0.68h + sky * 0.32h) + shine * 0.58h, alpha);
            }
            ENDCG
        }
    }
}
