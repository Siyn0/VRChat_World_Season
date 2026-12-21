Shader "Season/Gallery Mirror"
{
    Properties
    {
        _Opacity ("Avatar opacity", Range(0,1)) = .84
        [HideInInspector] _MainTex ("Base", 2D) = "white" {}
        [HideInInspector] _ReflectionTex0 ("Left eye", 2D) = "black" {}
        [HideInInspector] _ReflectionTex1 ("Right eye", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Pass
        {
            Cull Back
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _ReflectionTex0, _ReflectionTex1;
            half _Opacity;
            struct Vertex
            {
                float4 pos:POSITION;
                float2 uv:TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Pixel
            {
                float4 pos:SV_POSITION;
                float4 screen:TEXCOORD0;
                float2 uv:TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Pixel vert(Vertex v)
            {
                Pixel o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Pixel,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.pos);
                // As in the SDK mirror prefab, each eye has its own full-width texture.
                o.screen=ComputeNonStereoScreenPos(o.pos);
                o.uv=v.uv;
                return o;
            }
            half4 frag(Pixel i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv=i.screen.xy/i.screen.w;
                half4 image=unity_StereoEyeIndex==0 ? tex2D(_ReflectionTex0,uv) : tex2D(_ReflectionTex1,uv);
                // The camera clears to transparent black. No tint on the courtyard itself.
                float2 edge=min(i.uv,1-i.uv);
                half feather=smoothstep(0,.021,min(edge.x,edge.y));
                return half4(image.rgb,saturate(image.a)*feather*_Opacity);
            }
            ENDCG
        }
    }
}
