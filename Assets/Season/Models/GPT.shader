Shader "Season/GPT"
{
    Properties
    {
        _Brightness ("Candlelight", Range(.25,1.25)) = .71
        [HideInInspector] _PreviewTime ("Editor sample time", Float) = -1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        CGINCLUDE
        #include "UnityCG.cginc"
        float _Brightness, _PreviewTime;

        struct Input
        {
            float4 vertex:POSITION;
            float3 normal:NORMAL;
            float2 finish:TEXCOORD0;
            float2 detail:TEXCOORD1;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Output
        {
            float4 pos:SV_POSITION;
            float3 normal:TEXCOORD0;
            float3 local:TEXCOORD1;
            float2 finish:TEXCOORD2;
            float2 detail:TEXCOORD3;
            float4 look:TEXCOORD4;
            UNITY_VERTEX_OUTPUT_STEREO
        };
        float seconds() { return _PreviewTime<0 ? _Time.y : _PreviewTime; }
        float2 rotate2(float2 p,float a)
        {
            float s,c;
            sincos(a,s,c);
            return float2(c*p.x-s*p.y,s*p.x+c*p.y);
        }
        // Use the same eye midpoint for both views in VR. Reactions stay local.
        float3 observer()
        {
            #if defined(USING_STEREO_MATRICES)
            float3 eye=(unity_StereoWorldSpaceCameraPos[0]+unity_StereoWorldSpaceCameraPos[1])*.5;
            #else
            float3 eye=_WorldSpaceCameraPos;
            #endif
            return mul(unity_WorldToObject,float4(eye,1)).xyz;
        }

        Output pose(Input v)
        {
            Output o;
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            float t=seconds();
            float3 p=v.vertex.xyz, n=v.normal;
            int tag=(int)round(v.finish.x);
            int group=tag/16;
            int k=tag%16;
            float3 eye=observer()-float3(.054,.554,-.038);
            float3 dir=eye/max(.001,length(eye));
            float hello=(1-smoothstep(1.85,3.55,length(eye)))*smoothstep(-.24,.5,-dir.z);
            float breath=sin(1.53*t)+.21*sin(3.06*t);
            float turn=clamp(dir.x+.14,-.67,.67)*hello;
            float pitch=clamp(dir.y-.16,-.35,.59)*hello;
            o.look=float4(turn,pitch,hello,v.vertex.z);

            if(group==1 || group==3){
                float w=group==1?1:smoothstep(.395,.56,p.y);
                float roll=w*(.024*sin(t*1.12)-.042*hello);
                float nod=w*(.016*breath+.51*pitch);
                float yaw=w*(.026*sin(t*.7)+.49*turn);
                float3 base=float3(.05,.46,-.035);
                p-=base;
                p.xy=rotate2(p.xy,roll);
                p.yz=rotate2(p.yz,nod);
                p.xz=rotate2(p.xz,yaw);
                p+=base;
                n.xy=rotate2(n.xy,roll);
                n.yz=rotate2(n.yz,nod);
                n.xz=rotate2(n.xz,yaw);
                if(group==3)p.x+=.004*sin(t*1.67+p.y*13)*(1-smoothstep(.16,.48,p.y));
            }
            if(group==2){
                float wave=sin(t*5.1)*(.6+.4*sin(t*1.7))*hello;
                float wristWeight=smoothstep(.372,.433,p.y);
                float wrist=.29*wave*wristWeight;
                // Relax the hand on the lap, turning the palm down as the elbow lowers.
                float rest=(1-hello)*wristWeight;
                p.x=lerp(p.x,-.215+(p.x+.215)*.65,rest*smoothstep(.45,.51,p.y));
                p.xz=rotate2(p.xz-float2(-.213,-.234),-1.38*rest)+float2(-.213,-.234);
                n.xz=rotate2(n.xz,-1.38*rest);
                p.xy=rotate2(p.xy-float2(-.21,.405),wrist)+float2(-.21,.405);
                float angle=lerp(-2.072,.065*wave,hello);
                p.xy=rotate2(p.xy-float2(-.14,.211),angle)+float2(-.14,.211);
                n.xy=rotate2(n.xy,angle+wrist);
            }
            p.y+=smoothstep(.18,.4,p.y)*.003*breath;
            if(k==8 || k==9){
                float w=smoothstep(.05,.21,p.y)*smoothstep(.27,.395,p.x);
                p.xy+=w*float2(.025*sin(t*1.73),.012*sin(t*1.73+.8));
            }
            if(group==4){
                float swing=sin(2.73*t)*(.5+.5*sin(.79*t))*smoothstep(.08,.27,-p.y);
                p.yz=rotate2(p.yz-float2(0,-.35),swing*.064)+float2(0,-.35);
            }
            o.normal=n;
            o.pos=UnityObjectToClipPos(float4(p,1));
            o.local=p;
            o.finish=float2(k,v.finish.y);
            o.detail=v.detail;
            return o;
        }

        float ink(float d,float aa) { return 1-smoothstep(-aa,aa,d); }
        float mark(float2 q,float2 a,float2 b,float w,float aa)
        {
            float2 v=b-a;
            return ink(length(q-a-v*saturate(dot(q-a,v)/dot(v,v)))-w,aa);
        }
        float3 portrait(float2 uv,float3 skin,float3 look,float t)
        {
            float aa=clamp(.42*length(fwidth(uv)),.15,3);
            float s=sign(uv.x);
            float2 p=float2(abs(uv.x),uv.y);
            float2 cheek=(p-float2(42,-18))/float2(24,12);
            skin=lerp(skin,float3(1,.53,.62),.46*exp2(-1.45*dot(cheek,cheek)));
            for(int j=-1;j<=1;j++){
                float2 r=p-float2(43+3.4*j,-18);
                skin=lerp(skin,float3(.98,.46,.51),.49*mark(r,float2(-1,-2),float2(1,2),.45,aa));
            }
            skin=lerp(skin,float3(1,.49,.48),.3*exp2(-.038*dot(p-float2(0,-23),p-float2(0,-23))));
            skin+=.18*ink(length(uv-float2(-1.2,-22))-.92,aa);
            float2 q=p-float2(34,0);
            float u=q.x/21;
            float brow=abs(q.y-22.5+5*u*u+u*1.3)-(1.3-.8*u*u);
            skin=lerp(skin,float3(.52,.36,.58),ink(max(abs(q.x)-17,brow),aa));
            // A quiet smile opens slightly when a visitor approaches.
            float smile=p.x/11;
            float lip=p.y+41-2*smile*smile+.42*sin(smile*5);
            float opening=look.z*(4.2+.7*sin(2.4*t))*saturate(1-smile*smile);
            float mouth=ink(max(p.x-11,max(lip-.57,-lip-opening-.52)),aa);
            float3 lips=lerp(float3(.38,.105,.18),float3(.99,.48,.54),smoothstep(1,4,-lip));
            lips=lerp(lips,float3(1,.956,.95),ink(max(abs(smile-.5)*4+abs(lip+.73)-1.04,lip),aa)*look.z);
            skin=lerp(skin,lips,mouth);
            skin+=.09*ink(length((p-float2(0,-44-opening))*float2(.3,1))-.66,aa);

            float beat=frac(t/8)*8;
            float blink=1-smoothstep(.018,.139,min(abs(beat-2.7),min(abs(beat-6.67),abs(beat-7.03))));
            float closed=-3.2*(1-u*u)-1.6*u;
            float upper=lerp(11.5-8.6*u*u-2.2*u,closed,blink);
            float lower=lerp(-11.8+12*u*u-1.2*u,closed,blink);
            float mask=ink(max(abs(q.x)-21,max(q.y-upper,lower-q.y)),aa)*(1-blink);
            float3 eye=lerp(float3(1,.983,1),float3(.69,.61,.82),smoothstep(2,12,q.y));
            float2 r=q-float2(-1.2+look.x*s*6.1,look.y*5+.26);
            r.x*=1.08;
            float radius=length(r);
            float3 glass=lerp(float3(.70,.58,1),float3(.15,.06,.34),smoothstep(-11,8,r.y));
            float lines=sin(atan2(r.y,r.x)*21+sin(radius*.46));
            glass+=float3(.087,.12,.195)*smoothstep(3,9,radius)*saturate(.4-r.y*.09)*(.71+.29*lines);
            glass=lerp(glass,float3(.24,.108,.44),.8*ink(length(r*float2(1,.8))-4.95,aa));
            glass=lerp(glass,float3(.17,.08,.32),ink(11.8-radius,aa));
            float2 shine=float2(r.x*s,r.y);
            glass+=float3(.29,.21,.05)*exp2(-.21*dot(shine-float2(3,-7.6),shine-float2(3,-7.6)));
            float star=pow(sqrt(abs(shine.x))+sqrt(abs(shine.y)*.71),2);
            float sparkle=max(ink(star-3.4,aa),ink(length(shine-float2(-5.4,5.2))-2.36,aa));
            sparkle=max(sparkle,ink(length(shine-float2(6.5,1))-.97,aa));
            sparkle=max(sparkle,ink(length(shine-float2(-7,-6.3))-.83,aa));
            glass=lerp(glass,float3(1.45,1.37,1.55),sparkle);
            eye=lerp(eye,glass,ink(radius-13,aa));
            skin=lerp(skin,eye,mask);
            float thick=lerp(1.97+1.25*u-.61*u*u,1.24,blink);
            float lash=ink(max(abs(q.x)-21,abs(q.y-upper)-thick),aa);
            float2 end=float2(19,lerp(2,-1,blink));
            lash=max(lash,mark(q,end,end+float2(5.5,2.9),1.16,aa));
            lash=max(lash,mark(q,end+float2(-3,4),end+float2(1,8),.79,aa)*(1-blink));
            lash=max(lash,mark(q,end,end-float2(.1,6),1.1,aa)*(1-blink));
            lash=max(lash,ink(max(abs(q.x-14)-4.1,abs(q.y-lower)-.48),aa)*(1-blink));
            lash=max(lash,ink(length(q-float2(17,-10))-.74,aa)*(1-blink));
            return lerp(skin,float3(.156,.067,.193),lash);
        }
        // Borders follow the folded fabric. The tiny four-point stars echo the irises.
        float3 embroidery(float2 uv,bool outer)
        {
            float x=frac(uv.x+.5)-.5;
            float y=uv.y;
            float aa=clamp(.54*length(fwidth(float2(uv.x,y*.28))),.007,.19);
            float3 ivory=float3(.974,.956,1);
            float3 blue=float3(.446,.411,.794);
            float3 gold=float3(1,.774,.382);
            if(!outer){
                float scallop=.38+.12*cos(uv.x*12.566);
                float trim=ink(abs(y-scallop)*.27-.023,aa)+ink(y*.27-.047,aa);
                return lerp(float3(.891,.864,1),blue,saturate(trim));
            }
            float3 c=lerp(float3(.811,.792,1),ivory,smoothstep(.05,3.5,y));
            c=lerp(c,blue,ink(y*.29-.093,aa));
            float curve=.95-.31*cos(x*6.283);
            float thread=max(ink((abs(y-curve)-.043)*.33,aa),ink((abs(y-.32)-.065)*.33,aa));
            float2 r=float2(x,(y-1.36)*.31);
            float burst=sqrt(abs(r.x))+sqrt(abs(r.y)*.72);
            thread=max(thread,ink(burst*burst-.115,aa));
            thread=max(thread,ink(length(float2(abs(x)-.25,(y-1.19)*.33))-.03,aa));
            c=lerp(c,gold,thread);
            c=lerp(c,blue,ink(length(r)-.044,aa));
            return c;
        }

        half4 shade(Output i, float facing:VFACE):SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            float3 n=normalize(i.normal)*sign(facing);
            float3 view=normalize(ObjSpaceViewDir(float4(i.local,1)));
            float k=round(i.finish.x);
            float3 color=float3(1,.978,.983);
            if(k==0 || k==1)color=float3(1,.882,.805);
            if(k==2)color=lerp(float3(.60,.546,.863),float3(.975,.956,1),smoothstep(0,.54,i.local.y));
            if(k==3)color=float3(.655,.565,.854);
            if(k==5)color=float3(.493,.47,.925);
            if(k==6)color=float3(.352,.298,.653);
            if(k==7)color=lerp(float3(1,.976,1),float3(.39,.694,1),smoothstep(.33,.84,i.detail.y));
            if(k==8)color=lerp(float3(.905,.947,1),float3(.51,.752,1),smoothstep(-.4,.38,n.y));
            if(k==9)color=float3(.39,.53,.90);
            if(k==10)color=float3(.97,.958,1);
            if(k==11)color=float3(1,.725,.289);
            if(k==12)color=float3(1,.573,.61);
            if(k==13 || k==6)color=embroidery(i.detail,k==13);
            if(k==14)color=float3(.886,.881,.981);
            if(k==15)color=float3(.302,.254,.625);
            if(k==1 && i.look.w<-.04)color=portrait(i.detail,color,i.look.xyz,seconds());

            float3 key=normalize(float3(-.52,.85,-.85));
            float d=dot(n,key);
            float3 light=lerp(float3(.61,.555,.769),float3(1.08,1,1.018),smoothstep(-.32,.8,d));
            float edge=1-saturate(dot(n,view));
            float3 rim=lerp(float3(1,.65,.36),float3(.6,.69,1),smoothstep(-.3,.5,n.x));
            float ao=i.finish.y;
            float3 col=color*light;
            if(k==1)col=color*lerp(light,float3(1.18,1.09,1.1),.77);
            if(k==2){
                float band=dot(n,normalize(view+key));
                float u=i.detail.x;
                col*=1-.19*smoothstep(.79,1,abs(u));
                float sheen=exp2(-180*(n.y-.42)*(n.y-.42));
                col+=float3(.095,.10,.134)*smoothstep(.8,.99,band)+sheen*.06;
                col+=.025*sin(14*u+3*i.detail.y)*(.56+sheen);
            }
            col+=rim*(edge*edge)*.31;
            col*=lerp(float3(.38,.32,.57),1,saturate(ao*1.1));
            col*=1-.14*smoothstep(.72,1,edge);
            float distanceToEye=length(ObjSpaceViewDir(float4(i.local,1)));
            col*=_Brightness*(1-.34*smoothstep(1.9,12,distanceToEye));
            col*=.89+.11*smoothstep(-.1,.55,i.local.y);
            return half4(GammaToLinearSpace(saturate(col)),1);
        }
        ENDCG
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex pose
            #pragma fragment shade
            #pragma multi_compile_instancing
            ENDCG
        }
    }
}
