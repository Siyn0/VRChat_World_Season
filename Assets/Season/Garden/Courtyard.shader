Shader "Season/Courtyard"
{
    Properties
    {
        _Seasons ("Spring Summer Autumn Winter", Vector) = (1,0,0,0)
        _Shade ("Sunlight", 2D) = "black" {}
        _Stone ("Limestone", 2D) = "gray" {}
        _StoneN ("Limestone normals", 2D) = "gray" {}
        _Cliff ("Cliff", 2D) = "gray" {}
        _CliffN ("Cliff normals", 2D) = "gray" {}
        _Brick ("Masonry", 2D) = "gray" {}
        _BrickN ("Masonry normals", 2D) = "gray" {}
        _Soil ("Forest soil", 2D) = "gray" {}
        _SoilN ("Forest soil normals", 2D) = "gray" {}
        _Wood ("Willow", 2D) = "gray" {}
        _WoodN ("Willow normals", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        Cull Off
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _Stone,_StoneN,_Cliff,_CliffN,_Brick,_BrickN,_Soil,_SoilN,_Wood,_WoodN,_Shade;
        float4 _Seasons;
        struct Input
        {
            float4 vertex:POSITION;
            float3 n:NORMAL;
            float4 color:COLOR;
            float2 data:TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Output
        {
            float4 pos:SV_POSITION;
            float3 p:TEXCOORD0;
            float3 n:TEXCOORD1;
            float4 data:TEXCOORD2;
            float2 local:TEXCOORD3;
            UNITY_VERTEX_OUTPUT_STEREO
        };
        float3 year(float3 a,float3 b,float3 c,float3 d)
        {
            return a*_Seasons.x+b*_Seasons.y+c*_Seasons.z+d*_Seasons.w;
        }
        float hash(float2 v)
        {
            float3 p=frac(v.xyx*.1031);
            p+=dot(p,p.yzx+33.33);
            return frac((p.x+p.y)*p.z);
        }
        float noise(float2 uv)
        {
            float2 i=floor(uv), f=frac(uv);
            f=f*f*(3-2*f);
            return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                        lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
        }
        float clouds(float2 uv)
        {
            float a=0,w=.48;
            [unroll] for(int l=0;l<6;l++){
                a+=noise(uv)*w;
                uv=mul(float2x2(1.56,-1.29,1.29,1.56),uv)+7.4;
                w*=.53;
            }
            return a;
        }
        Output transformVertex(Input v,float mirror)
        {
            Output o;
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_INITIALIZE_OUTPUT(Output,o);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
            float k=v.data.x, t=_Time.y, id=v.data.y;
            float wave=sin(t*1.69+p.x*.78+p.z*.77);
            if(k==18 && p.y>1)p.xz+=.036*wave;
            if(k==20 || k==21)p.x+=wave*.044*saturate(p.y);
            if(k==23){
                float phase=frac(id+t*(.064+.04*frac(id*93)));
                p.y+=lerp((1-phase)*8,.45+frac(id*38)*2.95+.3*sin(id*68+t),_Seasons.y);
                p.xz+=float2(sin(id*67+t*1.34)+phase*2,.53*cos(id*64+t));
            }
            o.n=UnityObjectToWorldNormal(v.n);
            o.data=float4(k,id,v.color.r,mirror);
            o.p=p;
            o.local=v.color.gb;
            if(mirror>0){
                p.y=-.34-p.y;
            }
            o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
            return o;
        }
        Output normalVertex(Input v){return transformVertex(v,0);}
        Output waterImage(Input v){return transformVertex(v,1);}
        float occluded(float2 uv,float height)
        {
            float2 z=tex2D(_Shade,uv).rg*20;
            float2 shade=smoothstep(.10,.29,z-height);
            return lerp(shade.x,shade.y,_Seasons.w);
        }
        float sunExposure(float3 p)
        {
            float2 uv=(p.xz+float2(-.52,-.49)*p.y+float2(24,20))/48;
            if(any(uv<0)||any(uv>1))return .92;
            float2 u=float2(.00052,.00022),v=float2(-u.y,u.x);
            return 1-.25*(occluded(uv+u,p.y)+occluded(uv-u,p.y)+occluded(uv+v,p.y)+occluded(uv-v,p.y));
        }
        float3 hazeColor()
        {
            return year(float3(.77,.767,.771),float3(.247,.262,.428),float3(.985,.812,.546),float3(.738,.806,.87));
        }
        float3 skyColor(float3 ray)
        {
            float2 q=ray.xz/(.11+max(0,ray.y));
            float f=clouds(q*float2(1.8,3.7)+_Time.y*.003);
            float w=clouds(q*2.4+f*1.7);
            float sun=length(ray-normalize(float3(.52,.68,1)));
            float3 top=year(float3(.26,.29,.346),float3(.019,.018,.11),float3(.58,.34,.155),float3(.26,.394,.561));
            float3 sky=lerp(hazeColor(),top,smoothstep(-.07,.85,ray.y));
            sky+=year(float3(.85,.798,.753),float3(.45,.315,.65),float3(1,.711,.21),float3(.65,.8,1))*(f-.47)*.9;
            sky+=float3(1,.82,.51)*(.42*exp(-sun*4)+.86*exp(-sun*34))*saturate(1.9-w*2.15)*(1-_Seasons.y);
            float2 starUV=ray.xy*355/(.44+abs(ray.z));
            float b=hash(floor(starUV));
            float star=smoothstep(.958,1,b)*(1-smoothstep(.024,.31,length(frac(starUV)-.5)));
            float nebula=pow(saturate(1-abs(ray.y-.35-ray.x*.43)*1.88),3);
            sky+=_Seasons.y*(star*1.28+float3(.66,.46,.9)*nebula*smoothstep(.21,.84,w));
            return max(.012,sky);
        }
        half4 shade(Output i):SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            float3 p=i.p;
            int k=(int)round(i.data.x);
            float seed=i.data.y;
            bool reflected=i.data.w>.5;
            if(reflected && ((k>=24 && k!=29) || k<10 || p.y<-.164))discard;
            if(k==14 && p.y<-.17 && abs(abs(p.x)-5.7)<4.08 && abs(p.z-8.45)<6)discard;
            float2 local=i.local;
            float x=abs(local.x*2-1);
            if(k==19){
                float u=local.y-x*.24;
                float bristle=frac(u*21+seed*37);
                float edge=(.66+.34*hash(float2(seed,floor(u*21))))*(1-.74*local.y);
                clip(edge-x);
                clip(.74-.39*x-bristle+.87*step(x,.043));
            }
            if(k==18 && p.y>1){
                // Grow the silhouette from the base, staggered by branch.
                float bud=smoothstep(.52*seed,.52*seed+.48,1-_Seasons.w);
                clip(bud-.001);
                float y=local.y/max(.001,bud);
                clip(bud-local.y);
                clip(bud*(pow(saturate(4*y*(1-y)),.74)+.047*sin(y*62))-x);
            }
            if(k==23){
                // Each quad keeps a fixed rank. Only the visibility threshold moves.
                float coverage=1-.70*_Seasons.x-.77*_Seasons.y;
                float radius=.28*smoothstep(-.025,.0,coverage-frac(seed*173.13));
                clip(radius-length(local-.5));
            }
            float3 eye=_WorldSpaceCameraPos;
            if(reflected)eye.y=-.34-eye.y;
            float3 view=normalize(eye-p);
            float dist=length(eye-p);
            float3 haze=hazeColor();
            // The lower hemisphere supplies open water's sky reflection. A second
            // mirrored skydome would overlap the upper hemisphere at grazing angles.
            if(k==25)return half4(GammaToLinearSpace(skyColor(float3(-view.x,abs(view.y),-view.z))),1);
            float3 n=normalize(i.n+1e-6);
            if(dot(n,view)<0)n=-n;
            float3 a=abs(n);
            bool floorPlane=a.y>max(a.x,a.z);
            float2 uv=floorPlane?p.xz:(a.x>a.z?p.zy:p.xy);
            float3 tint=1;
            float3 grain=.5;
            float exposure=sunExposure(p);
            float3 leaves=year(lerp(float3(.16,.133,.124),float3(.736,.493,.382),seed),
                lerp(float3(.18,.359,.24),float3(.802,.694,.394),seed),
                lerp(float3(.777,.291,.025),float3(1.27,.854,.109),seed),
                lerp(float3(.246,.294,.332),float3(.926,.95,1),seed));
            if(k<10){
                if(k==8)clip(1-_Seasons.w-.01-.6*seed);
                float3 miniature=k==8?leaves:float3(i.data.z,local);
                return half4(GammaToLinearSpace(miniature*(.92+n.y*.18)),1);
            }
            if(k==29){
                // Honed paving has broad veins and a much softer normal than broken masonry.
                float2 stoneUV=uv*.34+float2(seed,frac(seed*7.2));
                float3 stone=LinearToGammaSpace(tex2Dbias(_Stone,float4(stoneUV,0,2.1)).rgb);
                float2 relief=tex2Dbias(_StoneN,float4(stoneUV,0,2.1)).xy-.5;
                n=normalize(n+float3(relief.x,0,relief.y)*.19);
                tint=float3(.444,.445,.439)+.31*(stone-.5)+.045*(noise(uv*1.6)-.5);
            }
            if(k<=17){
                uv+=frac(seed*97.23)*.73;
                float3 source;
                if(k==11){
                    source=tex2D(_Brick,uv*.244).rgb;grain=tex2D(_BrickN,uv*.244).xyz;
                }else if(k==12){
                    source=tex2D(_Cliff,uv*.273).rgb;grain=tex2D(_CliffN,uv*.273).xyz;
                }else if(k==13||k==16){
                    source=tex2D(_Wood,uv*float2(.83,.49)).rgb;grain=tex2D(_WoodN,uv*float2(.83,.49)).xyz;
                }else if(k==14){
                    source=tex2D(_Soil,uv*.286).rgb;grain=tex2D(_SoilN,uv*.286).xyz;
                }else{
                    source=tex2D(_Stone,uv*.49).rgb;grain=tex2D(_StoneN,uv*.49).xyz;
                }
                float2 bump=(grain.xy-.5)*(k==10?.78:1.83);
                n=normalize(n+(floorPlane?float3(bump.x,0,bump.y):(a.x>a.z?float3(0,bump.y,bump.x):float3(bump,0))));
                float gray=dot(LinearToGammaSpace(source),float3(.31,.58,.11));
                tint=lerp(gray.xxx,LinearToGammaSpace(source),.45);
                if(k==10)tint=lerp(float3(.39,.372,.35),pow(saturate(tint),1.37)*.92,.62);
                if(k==11)tint*=.86;
                if(k==12)tint*=float3(.81,.83,.85);
                if(k==13)tint*=float3(.72,.61,.52);
                if(k==14)tint*=float3(.78,.75,.67);
                if(k==15)tint=(.48+gray)*float3(.78,.534,.205);
                if(k==16)tint=(.36+gray)*float3(.37,.193,.092);
                if(k==17)tint=(.37+gray)*float3(.484,.039,.046);
            }
            if(k==18)tint=leaves*(.83+.13*local.y+.17*exp(-x*54));
            if(k==30){
                float2 q=local*2-1;
                float r=length(q);
                float vein=abs(frac(atan2(q.x,q.y)*2.865+.09*sin(8*r+seed))-.5)*r;
                float rim=smoothstep(.84,.99,r);
                tint=year(float3(.27,.36,.18),float3(.25,.42,.27),float3(.52,.393,.127),float3(.26,.315,.32));
                tint*=.77+.33*r+.24*(1-smoothstep(.001,.026,vein))+.17*rim+.12*noise(q*11);
            }
            if(k==28)tint=float3(.88,.747,.498);
            if(k==31){
                float dust=tex2D(_Stone,p.xz*3.5).r;
                tint=float3(.48,.49,.505)*(.84+.64*dust+.14*noise(215*p.xz+seed));
            }
            if(k==19)tint=float3(.14,.187,.159)*(.7+seed*.55);
            if(k==20)tint=year(float3(.456,.417,.273),float3(.24,.359,.185),float3(.938,.639,.164),float3(.53,.57,.583))*(.7+.49*seed);
            if(k==21)tint=year(float3(1.08,.063,.029),float3(.406,.517,.93),float3(1.14,.736,.153),float3(1,.88,.77));
            float snow=_Seasons.w*smoothstep(-.03,.64,n.y+.34*noise(p.xz*7))*smoothstep(.3,1.6,p.z);
            if((k<=14 || k==29 || k==19 || k==20) && k!=13)tint=lerp(tint,float3(.862,.9,.948),snow*.94);
            if(k==29)tint*=1-.16*snow;
            float3 sun=normalize(float3(.52,1,.49));
            float nd=saturate(dot(n,sun));
            if(k>=18 && k!=29)nd=.32+.56*abs(dot(n,sun));
            float outside=smoothstep(-4.6,1.8,p.z);
            float3 ambient=year(float3(.557,.583,.65),float3(.279,.323,.47),float3(.603,.52,.449),float3(.648,.717,.85));
            ambient*=.49+.51*outside;
            float3 direct=year(float3(.669,.621,.536),float3(.415,.416,.63),float3(1.17,.95,.649),float3(.702,.705,.741));
            float3 light=ambient*(.88+.16*n.y)+direct*(.092+.94*nd)*exposure;
            float3 spec=direct*pow(saturate(dot(normalize(view+sun),n)),k==15?24:49)*exposure*(k==15?.9:.165);
            float3 col=tint*light*i.data.z*1.21+spec;
            if(k==15)col*=.67;
            if(k==19)col*=.61+.65*local.y;
            if(p.z<5){
                float3 lamps=float3(abs(p.x)-3.38,p.y-1.63,clamp(round((.18-p.z)/5.15),0,3)*5.15+p.z-.18);
                float glow=1/(.64+dot(lamps,lamps));
                float3 under=p-float3(0,4.9,-7.1);
                glow+=4.6/(1+dot(under,under));
                col+=float3(1,.589,.261)*tint*glow*(k==15?.37:(k==28?.26:.88));
                // Window light and the contact shadows on GPT's velvet seat.
                if((k==16 || k==17) && p.x>8 && p.z<-10){
                    float3 seat=p-float3(8.621,.5765,-13.185);
                    float3 window=seat-float3(-.05,.33,.15);
                    col+=tint*float3(.265,.34,.57)*exp2(-1.73*dot(window,window));
                    float3 lap=seat*float3(4.1,4.5,3.5);
                    float3 tail=(seat-float3(-.09,.01,-.41))*float3(7,8,11);
                    col*=1-.77*exp2(-dot(lap,lap))-.57*exp2(-dot(tail,tail));
                }
                // The suspended flame lights the inlay and the relief of the stone.
                if(k==10 || k==15 || k==31){
                    float3 toFlame=float3(0,.38,-7.1)-p;
                    float d2=dot(toFlame,toFlame);
                    float facing=saturate(dot(n,toFlame)*rsqrt(d2+.001));
                    if(k==31){
                        float lightness=i.data.z*(.69+1.28*facing)*(.77+2.6*p.y);
                        col+=tint*float3(1,.92,.73)*lightness;
                    }else{
                        float spill=exp2(-1.64*d2)*(.94+.48*facing);
                        col+=tint*float3(1,.876,.59)*spill*(k==15?.42:1.12);
                        if(k==10)col*=.48+.52*smoothstep(.245,.412,length(toFlame.xz));
                    }
                }
                // Warm scatter around each aisle flame seen against the local stone.
                if(!reflected){
                    float halo=0;
                    [unroll] for(int h=0;h<8;h++){
                        float3 lightPos=float3(h%2==0?-3.38:3.38,1.795,.18-5.15*floor(h*.5));
                        float3 delta=lightPos-eye;
                        float along=clamp(dot(delta,-view),0,dist);
                        float3 beam=delta+along*view;
                        halo+=.038/(.037+dot(beam,beam));
                    }
                    col+=halo*float3(.52,.264,.074);
                }
                if(k==15)col+=float3(.125,.072,.027);
                if(k==26){
                    float2 f=abs(frac(uv*float2(3,2.23))-.5);
                    col=float3(.356,.43,.585)*(.66+noise(uv*13)*.53)*(.49+.51*step(.054,min(f.x,f.y)));
                }
            }
            if(k==22)col=float3(1.69,1.22,.55)*(.96+.04*sin(8*_Time.y+p.x*76));
            if(k==23)col=year(float3(1.3,.326,.081),float3(.711,.865,1.27),float3(1,.791,.29),1.14)
                *(1.16-.55*smoothstep(.13,.39,length(local-.5)));
            if(k==21)col=col*.83+tint*.089;
            float fog=1-exp(-max(0,dist-6)*(.014+.015*_Seasons.w+.012*noise(p.xz*.057)+.014*saturate(1-p.y*.18)));
            fog*=lerp(.27,1,max(smoothstep(-6,3,p.z),smoothstep(16,30,dist)));
            col=lerp(col,haze,saturate(fog)*.94);
            if(reflected)col*=float3(.79,.843,.91);
            return half4(GammaToLinearSpace(max(col,0)),1);
        }
        ENDCG
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex normalVertex
            #pragma fragment shade
            #pragma multi_compile_instancing
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex waterImage
            #pragma fragment shade
            #pragma multi_compile_instancing
            ENDCG
        }
    }
}
