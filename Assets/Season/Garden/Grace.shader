Shader "Season/Grace"
{
    Properties
    {
        _Guidance ("Guiding light", Range(0,2)) = 1
        [HideInInspector] _PreviewTime ("Editor sample time", Float) = -1
    }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One One
            ColorMask RGB
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float _PreviewTime, _Guidance;
            static const float3 honey=float3(1,.65,.225);
            static const float3 ivory=float3(1,.91,.66);

            struct Input
            {
                float4 vertex:POSITION;
                float2 data:TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output
            {
                float4 pos:SV_POSITION;
                float2 uv:TEXCOORD0;
                nointerpolation float layer:TEXCOORD1;
                float4 light:TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 random3(float s)
            {
                float3 v=frac((s+1.71)*float3(114.19,237.73,365.37));
                v+=dot(v,v.yzx+19.13);
                return frac((v.xxy+v.yzz)*v.zyx);
            }
            float2 orbit(float a) { return float2(sin(a),cos(a)); }
            float taper(float u) { return saturate(4*u*(1-u)); }

            float3 wick(float u,float t)
            {
                float2 bend=float2(.062,.038)*(u-.5)+u*.012*orbit(7*u-2*t);
                bend+=.0035*orbit(17*u-3.1*t);
                return float3(bend.x,.178+.452*u,bend.y);
            }

            // A low curl, a tighter return behind the flame, then an uncoiling tip.
            // Time moves the whole current independently of the dust travelling along it.
            float3 current(float u,float t)
            {
                float a=-.2-10.65*u-.56*t+.32*sin(5*u+.95*t);
                float r=.17+1.03*smoothstep(0,.20,u)+1.92*smoothstep(.59,1,u);
                r+=.14*sin(12*u-.78*t);
                float2 p=orbit(a)*r;
                p+=float2(.26,.21)*orbit(13*u+.43*t)*taper(u);
                float h=.45+1.07*u+.61*u*u+.113*sin(14*u-.76*t)+.043*sin(24*u-.57*t);
                return float3(p.x,h,p.y);
            }
            float3 across(float3 eye,float3 tangent)
            {
                float3 v=cross(eye,tangent);
                return v*rsqrt(max(dot(v,v),1e-10));
            }
            Output vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Output o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float t=_PreviewTime<0 ? _Time.y : _PreviewTime;
                int k=(int)v.data.x;
                float seed=v.data.y;
                float3 rnd=random3(seed);
                float2 q=v.vertex.xy;
                float u=q.y;
                float3 eye=mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1)).xyz;
                float3 p=0;
                o.layer=k;
                o.uv=q;
                o.light=0;
                if(k==0)
                {
                    p=float3(q.x*1.65,.003,q.y*1.65);
                    o.light.rgb=float3(1,.74,.34)*(.97+.03*sin(3*t));
                }
                else if(k==1)
                {
                    // Broken, overlapping sweeps on the stone, with narrow leading edges.
                    float group=floor(seed/4), strand=seed-group*4;
                    float a=group*2.0944+strand*.115+1.22*t+u*(.51+1.09*rnd.x);
                    a+=.35*sin(seed+1.56*t);
                    float r=.49+strand*.045+.026*sin(4*a+t+seed)+.089*(u-.5);
                    r+=.013*sin(9*a+seed-2*t)+.008*sin(17*a-t+seed);
                    float w=taper(u);
                    float2 xz=orbit(a)*(r+q.x*(.023+.036*rnd.z)*w);
                    p=float3(xz.x,.018+.012*sin(4*a+seed+t),xz.y);
                    float flash=.5+.5*sin(6*u+seed*5.7-2.6*t+.55*sin(12*u+seed));
                    o.light.rgb=lerp(honey,ivory,flash)*w*(.043+.84*flash*flash);
                }
                else if(k==2)
                {
                    // Each strand has a distinct moving edge and tip. The wide outer
                    // strand supplies the soft glow even when bloom is off in VRChat.
                    float h=u*(.87+.15*rnd.y+.042*sin(seed+3*t));
                    p=wick(h,t);
                    float fullness=taper(u)*(.35+u);
                    float a=seed*2.4+u*8-2.5*t+.38*sin(u*23-4*t+seed);
                    p.xz+=orbit(a)*fullness*(.004+.022*rnd.z);
                    float f=.5+.5*sin(28*u+seed*7-5*t+1.2*sin(11*u-4*t));
                    float w=seed==0?.148:(.011+rnd.x*.025)*(.68+.53*f);
                    p+=across(eye-p,float3(0,1,0))*q.x*w*(.14+fullness);
                    float power=seed==0?.139:.18+.48*f;
                    o.light.rgb=lerp(honey,ivory,rnd.y)*power*taper(u);
                }
                else if(k==4)
                {
                    p=current(u,t);
                    float3 tangent=current(u+.002,t)-current(u-.002,t);
                    float a=u*23-1.03*t+seed*2;
                    float spread=.022*sin(33*u-t+seed)+.008*seed;
                    p+=float3(cos(a),.72*sin(a),sin(a+.5))*spread;
                    float width=seed==0?.115:.009+.011*rnd.y;
                    p+=across(eye-p,tangent)*width*q.x;
                    float pulse=.5+.5*cos(25*u-2.1*t+seed*.49+sin(21*u-t));
                    float energy=pulse*pulse*pulse*smoothstep(.01,.15,u)*(1-smoothstep(.82,1,u));
                    o.light.rgb=lerp(honey,ivory,rnd.z)*energy*_Guidance*(seed==0?.014:.049);
                }
                else
                {
                    float size,brightness,spin;
                    float aspect=1;
                    float star=0;
                    if(k==3)
                    {
                        u=frac(seed+t*(.34+.28*rnd.x));
                        p=wick(u,t);
                        p.xz+=orbit(5*t*rnd.y+seed*151)*(.013+.058*rnd.z)*taper(u);
                        size=.0011+.0017*rnd.y;
                        brightness=taper(u)*(.12+1.18*rnd.z);
                        spin=.24*sin(seed*200+4*t);
                        aspect=1.6;
                    }
                    else
                    {
                        u=frac(seed+t*(.073+.017*rnd.z));
                        p=current(u,t);
                        float drift=9*u-1.2*t+seed*256;
                        float scatter=.015+.098*rnd.x*rnd.x;
                        p+=float3(sin(drift),cos(drift*.76),cos(drift))*scatter;
                        float blink=.5+.5*sin(t*(3+4*rnd.x)+seed*182);
                        float fade=smoothstep(0,.11,u)*(1-smoothstep(.84,1,u));
                        brightness=_Guidance*fade*(.035+2.15*blink*blink);
                        size=.004+.005*rnd.y;
                        spin=.18*sin(drift);
                        if(k==6)
                        {
                            spin=seed*113+t*(2+rnd.y);
                            size=.018+.022*rnd.x;
                            aspect=.06+.29*abs(sin(spin*.86));
                            brightness*=.214;
                        }
                        else
                        {
                            star=smoothstep(.98,1,blink)*step(.93,rnd.z);
                        }
                    }
                    // Limit the apparent size of a glint passing the eyes, while
                    // retaining subpixel detail at the far end of the gallery.
                    float depth=abs(UnityObjectToViewPos(p).z);
                    float pixel=2*depth/abs(UNITY_MATRIX_P._m11)/_ScreenParams.y;
                    size=max(min(size,depth*(k==6?.018:.0046)),pixel*(k==3?.38:1.23));
                    float2 d=q*float2(1,aspect)*(k==6?1:4)*size;
                    float2 dir=orbit(spin);
                    d=float2(dot(d,dir.yx),dot(d,float2(-dir.x,dir.y)));
                    float3 offset=mul((float3x3)UNITY_MATRIX_I_V,float3(d,0));
                    p+=mul((float3x3)unity_WorldToObject,offset);
                    o.light=float4(lerp(honey,ivory,rnd.x)*brightness,star);
                }
                o.pos=UnityObjectToClipPos(p);
                return o;
            }

            half4 frag(Output i):SV_Target
            {
                float2 q=i.uv;
                float r2=dot(q,q);
                float x2=q.x*q.x;
                float a;
                if(i.layer==0)
                    a=.026*exp2(-9*r2)*(1-smoothstep(.62,1,r2));
                else if(i.layer==1 || i.layer==2 || i.layer==4)
                    a=exp2(-27*x2)+.23*exp2(-6*x2);
                else if(i.layer==6)
                    a=smoothstep(0,.62,1-abs(q.x)-abs(q.y+.2*q.x*q.x));
                else
                {
                    a=exp2(-33*r2)+.085*exp2(-6*r2);
                    float2 rays=abs(q)*float2(.72,1);
                    a+=i.light.w*exp2(-52*min(rays.x,rays.y)-3*dot(rays,rays));
                }
                return half4(i.light.rgb*a,0);
            }
            ENDCG
        }
    }
}
