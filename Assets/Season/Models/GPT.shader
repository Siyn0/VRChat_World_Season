Shader "Season/GPT"
{
    Properties
    {
        _Brightness ("Candlelight", Range(.25,1.25)) = .926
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
            float3 eye=observer()-float3(0,.345,-.13);
            float3 dir=eye/max(.001,length(eye));
            float hello=(1-smoothstep(1.85,3.55,length(eye)))*smoothstep(-.24,.5,-dir.z);
            float breath=sin(1.53*t)+.21*sin(3.06*t);
            float turn=clamp(dir.x,-.7,.7)*hello;
            float pitch=clamp(dir.y,-.25,.53)*hello;
            o.look=float4(turn,pitch,0,v.vertex.z);

            if(group==1 || group==3){
                float w=group==1?1:smoothstep(.19,.37,p.y);
                float roll=w*(.024*sin(t*1.12)-.062*hello);
                float nod=w*(.016*breath+.68*pitch);
                float yaw=w*(.026*sin(t*.7)+.48*turn);
                // Both stereo views use one signed angle relative to the face.
                o.look.z=rotate2(dir.xz,-yaw).x;
                float3 pivot=float3(0,.41,0);
                p-=pivot;
                p.xy=rotate2(p.xy,roll);
                p.yz=rotate2(p.yz,nod);
                p.xz=rotate2(p.xz,yaw);
                p+=pivot;
                n.xy=rotate2(n.xy,roll);
                n.yz=rotate2(n.yz,nod);
                n.xz=rotate2(n.xz,yaw);
                if(group==3)p.x+=.004*sin(t*1.67+p.y*13)*(1-w);
            }
            if(group==2){
                float wave=sin(t*5.1)*(.6+.4*sin(t*1.7))*hello;
                float2 wrist=float2(-.175,.079);
                // Keep the cuff and fingers rigid, blending only along the forearm.
                float wristWeight=smoothstep(.06,.188,-p.z+.086-p.y);
                float bend=(-.53*hello-.18*wave)*wristWeight;
                p.xy=rotate2(p.xy-wrist,bend)+wrist;
                n.xy=rotate2(n.xy,bend);
                float2 pivot=float2(-.102,.174);
                float angle=-1.98*hello-.185*wave;
                p.xy=rotate2(p.xy-pivot,angle)+pivot;
                n.xy=rotate2(n.xy,angle);
                float open=-.36*hello;
                float2 shoulder=float2(pivot.x,-.037);
                p.xz=rotate2(p.xz-shoulder,open)+shoulder;
                n.xz=rotate2(n.xz,open);
            }
            p.y+=smoothstep(.12,.38,p.y)*.003*breath;
            if(k==8 || k==9){
                float w=smoothstep(.02,.24,-p.z);
                p.xy+=w*float2(.022*sin(t*1.73),.012*sin(t*1.73+.8));
            }
            if(group==4){
                float swing=sin(2.73*t+sign(p.x)*.39)*(.5+.5*sin(.79*t))*smoothstep(.04,.19,-p.y);
                p.yz=rotate2(p.yz-float2(0,-.26),swing*.084)+float2(0,-.26);
            }
            o.normal=n;
            o.pos=UnityObjectToClipPos(float4(p,1));
            o.local=p;
            o.finish=float2(k,v.finish.y);
            o.detail=v.detail;
            return o;
        }
        static const float3 violet=float3(.29,.16,.54);
        Output outline(Input v)
        {
            Output o=pose(v);
            int k=(int)o.finish.x;
            float width=(k==0 || k==6 || k==10)?.003:.0046;
            o.pos=UnityObjectToClipPos(o.local+o.normal*width);
            return o;
        }
        half4 outlineColor(Output i):SV_Target
        {
            // Hair edges, inner ears and upper lace have their own shading.
            // Discard pixels here. Moving individual vertices to clip-space
            // centre stretches any triangle crossing the mask to the reticle.
            int k=(int)round(i.finish.x);
            if(k==2 || k==3 || k==12 || (k==14 && i.local.y>.1))discard;
            return half4(GammaToLinearSpace(violet*_Brightness),1);
        }
        float ink(float d,float aa) { return 1-smoothstep(-aa,aa,d); }
        float mark(float2 q,float2 a,float2 b,float w,float aa)
        {
            float2 v=b-a;
            return ink(length(q-a-v*saturate(dot(q-a,v)/dot(v,v)))-w,aa);
        }
        float3 portrait(float2 uv,float3 skin,float3 gaze,float t)
        {
            // Positions use the axes and proportions of the original portrait.
            float aa=clamp(.45*length(fwidth(uv)),.45,7);
            float2 p=float2(abs(uv.x),438-uv.y);
            // The small wash below the tip reads strongest in profile.
            float side=smoothstep(.55,.97,abs(gaze.z));
            float2 nose=float2(p.x/lerp(5,10,side),(uv.y-466+.16*p.x)/3);
            float shadow=exp2(-dot(nose,nose));
            skin=lerp(skin,float3(.63,.33,.45),lerp(.15,.48,side)*shadow);
            float2 glint=float2(uv.x+1.6,uv.y-460);
            skin+=float3(.042,.056,.051)*exp2(-.11*dot(glint,glint));
            float2 cheek=(p-float2(84,-46))/float2(33,23);
            skin=lerp(skin,float3(1,.64,.67),.68*exp2(-1.25*dot(cheek,cheek)));
            for(int j=-1;j<=1;j++){
                float2 r=p-float2(83+13*j,-47);
                skin=lerp(skin,float3(1,.47,.57),.36*mark(r,float2(-2,-8),float2(2,7),1.8,aa));
            }
            float2 q=p-float2(72,0);
            float brow=abs(q.y-83+.013*q.x*q.x)-2.2;
            skin=lerp(skin,float3(.45,.35,.71),ink(max(abs(q.x)-24,brow),aa));
            float lid=abs(q.y-41+.013*(q.x+13)*(q.x+13))-1.9;
            skin=lerp(skin,float3(1,.58,.65),ink(max(abs(q.x+13)-13,lid),aa));
            // Foreshorten the smile into a single small stroke at the lip.
            float profile=smoothstep(.83,.98,abs(gaze.z));
            float halfWidth=lerp(17,7.5,profile);
            float uLip=(uv.x-22.5*sign(gaze.z)*profile)/halfWidth;
            float arch=17*abs(uLip)-8;
            float curve=lerp(48-.075*arch*arch,48+1.1*sign(gaze.z)*uLip,profile);
            float thicknessLip=lerp(2.1,1.7*saturate(1-uLip*uLip),profile);
            float mouth=ink(max(halfWidth*(abs(uLip)-1),abs(p.y+curve)-thicknessLip),aa);
            skin=lerp(skin,lerp(float3(1,.49,.58),violet,profile*.83),mouth);

            float beat=frac(t/8)*8;
            float blink=1-smoothstep(.028,.148,min(abs(beat-2.7),min(abs(beat-6.67),abs(beat-7.03))));
            float u=q.x/47;
            float upper=lerp(27-15*u*u-5*u,-5+9*u*u,blink);
            float lower=lerp(-28+36*u*u,-5+9*u*u,blink);
            float mask=ink(max(abs(q.x)-47,max(q.y-upper,lower-q.y)),aa)*(1-blink);
            float3 eye=lerp(float3(1,.995,1),float3(.69,.59,.84),smoothstep(2,23,q.y));
            float2 iris=q-float2(sign(uv.x)*gaze.x*11-1,gaze.y*10);
            float radius=length(iris*float2(1,.93));
            float3 glass=lerp(float3(.81,.72,1),float3(.31,.16,.66),smoothstep(-25,25,iris.y));
            glass=lerp(glass,float3(.47,.31,.86),.65*ink(length(iris*float2(1,.83))-12,aa));
            glass=lerp(glass,lerp(float3(.57,.44,.91),float3(.23,.10,.45),smoothstep(-24,17,iris.y)),ink(25-radius,aa));
            glass+=float3(.20,.18,.17)*ink(length(iris-float2(1,-27))-15,aa+1);
            eye=lerp(eye,glass,ink(radius-29,aa));
            float2 shine=float2(sign(uv.x)*iris.x,iris.y);
            float star=pow(sqrt(abs(shine.x))+sqrt(abs(shine.y)*.78),2);
            float sparkle=max(ink(star-9,aa),ink(length(shine-float2(-14,10))-5.1,aa));
            sparkle=max(sparkle,.57*ink(length(shine-float2(13,10))-3.1,aa));
            eye=lerp(eye,float3(1.17,1.15,1.28),sparkle);
            skin=lerp(skin,eye,mask);
            float thickness=lerp(6.5+1.65*u,3.3,blink)*smoothstep(-1.025,-.81,u);
            float lash=ink(max(abs(q.x)-47,abs(q.y-upper)-thickness),aa);
            float wing=abs(q.y-7+.13*(q.x-46))-(65-q.x)*.47;
            lash=max(lash,ink(max(44-q.x,wing),aa)*(1-blink));
            lash=max(lash,mark(q,float2(27,23),float2(37,31),2.2,aa)*(1-blink));
            lash=max(lash,mark(q,float2(45,8),float2(42,-8),3.6,aa)*(1-blink));
            lash=max(lash,ink(length(q-float2(22,-27))-2.3,aa)*(1-blink));
            return lerp(skin,float3(.19,.08,.285),lash);
        }
        float3 apron(float2 uv,float3 col)
        {
            float aa=clamp(.43*length(fwidth(uv)),.6,6);
            float x=abs(uv.x), y=uv.y;
            float t=saturate((y-682)/204);
            float fold=min(abs(x-23-10*t),abs(x-67-51*t));
            col=lerp(col,float3(.73,.63,.92),(.32+.45*t)*ink(fold-2.4,aa)*smoothstep(735,821,y));
            float2 p=uv-float2(87,777);
            for(int j=-1;j<=1;j++){
                float y=-31+.5*j+5*max(0,j);
                float pen=mark(p,float2(j*15,y),float2(j*15,6),7.5,aa);
                float fill=mark(p,float2(j*15,y),float2(j*15,6),3.9,aa);
                col=lerp(lerp(col,violet,pen),lerp(float3(.86,.74,1),float3(.42,.76,1),.5+.5*j),fill);
            }
            float pocket=max(-p.y,length(float2(p.x,max(0,p.y-39)))-39);
            col=lerp(col,violet,ink(pocket-2.2,aa));
            col=lerp(col,float3(.998,.98,1),ink(pocket+2.2,aa));
            float seam=max(15-p.y,length(float2(p.x,max(0,p.y-39)))-29);
            return lerp(col,float3(.73,.67,.93),ink(abs(seam)-1.7,aa));
        }
        half4 shade(Output i):SV_Target
        {
            int k=(int)round(i.finish.x);
            float3 n=normalize(i.normal);
            float3 view=normalize(ObjSpaceViewDir(float4(i.local,1)));
            if(dot(n,view)<0)n=-n;
            float d=dot(n,normalize(float3(-.35,.85,-.72)));
            float ao=saturate(i.finish.y);
            float2 uv=i.detail;
            float3 col=float3(1,.982,1);
            if(k<2)col=float3(1,.973,.948);
            if(k==5)col=lerp(float3(.55,.51,.89),float3(.79,.76,1),.5+.5*d);
            if(k==6)col=float3(.71,.58,.94);
            if(k==7){
                float h=uv.y+.03*n.z;
                col=lerp(float3(1,1,1),float3(.65,.82,1),smoothstep(.56,.58,h));
                float band=min(abs(h-.32),min(abs(h-.56),abs(h-.81)));
                col*=lerp(1,float3(.69,.71,.98),.72*ink(band-.012,.009));
            }
            if(k==8)col=lerp(float3(.76,.83,1),float3(1,1,1),smoothstep(.12,.24,-n.y-.65*n.z-.69*n.x));
            if(k==9)col=float3(.59,.72,1);
            if(k==12)col=float3(1,.76,.79);
            if(k==11)col=float3(.88,.84,1);
            if(k==13 && i.look.w<-.18)col=apron(uv,col);
            if(k==14)col=float3(.967,.94,1);

            float lit=smoothstep(-.045,.14,d)*.67+.33*smoothstep(-.22,.85,d);
            float3 light=lerp(float3(.87,.85,.98),float3(1.026,1.02,1.045),lit);
            if(k==1){
                if(i.look.w<-.04)col=portrait(uv,col,i.look.xyz,seconds());
                light=lerp(1,light,.18);
                ao=lerp(1,ao,.24);
            }
            col*=light*lerp(float3(.73,.66,.87),1,ao);
            if(k==2 || k==3 || k==15){
                float3 hair=lerp(float3(.875,.86,.99),float3(1,.999,1.02),lit);
                if(k==3)hair*=float3(.87,.86,.99);
                hair*=lerp(float3(.74,.69,.956),1,ao);
                if(k!=15){
                    float edge=(1-abs(uv.x))*uv.y;
                    float aa=clamp(fwidth(edge)*.45,.4,5);
                    float top=smoothstep(.32,.56,i.local.y);
                    float lineWidth=min(max(.35*uv.y,2.7),lerp(6,3.4,top));
                    float mixInk=lerp(.93,.53,top);
                    if(k==3)mixInk*=.73;
                    hair+=.044*exp2(-50*(uv.x+.3)*(uv.x+.3));
                    hair=lerp(hair,violet,ink(edge-lineWidth,aa)*mixInk);
                }
                col=hair;
            }
            // Crisp ink at the collar, cuffs, flower, and ribbon folds.
            float facing=saturate(dot(n,view));
            if(k==11 || k==14){
                float endDist=min(uv.y,1-uv.y);
                float seam=ink(endDist-(k==11?.13:.08),max(.012,.48*fwidth(endDist)));
                if(k==11)seam=ink(min(uv.y,abs(uv.y-.69))-.08,max(.01,.48*fwidth(uv.y)));
                if(k==14 && i.local.y<.25){
                    float flute=abs(sin(uv.x*3.7+.22*uv.y));
                    float fold=ink(flute-.15,max(.025,fwidth(flute)*.45));
                    col=lerp(col,float3(.68,.57,.87),.7*fold*(1-smoothstep(.32,.97,uv.y)));
                }
                col=lerp(col,violet,seam*(k==11?1:.84));
            }
            if(k==5 || k==10 || k==11 || k==4 || k==0){
                float edge=1-smoothstep(.12,k==10?.59:.33,facing);
                col=lerp(col,violet,edge*(k==4 || k==0?.48:.96));
            }
            float distanceToEye=length(ObjSpaceViewDir(float4(i.local,1)));
            col*=_Brightness*(1-.36*smoothstep(1.95,12,distanceToEye));
            return half4(GammaToLinearSpace(saturate(col)),1);
        }
        ENDCG
        Pass
        {
            Cull Front
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex outline
            #pragma fragment outlineColor
            #pragma multi_compile_instancing
            ENDCG
        }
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
