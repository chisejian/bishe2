Shader "Bishe/MeteorGlow"
{
    Properties
    {
        _Kind("0 Ribbon, 1 Dust, 2 Corona", Float) = 0
        _Gain("Gain", Float) = 1
        _Radius("Head radius", Float) = 0
        _Phase("Impact time", Float) = 0
        _Heat("Entry heat",Range(0,1)) = 0
        [HideInInspector] _HullMap("Capsule albedo",2D) = "white" {}
        [HideInInspector] _Dst("Destination blend", Float) = 1
        [HideInInspector] _WriteDepth("Depth write", Float) = 0
        [HideInInspector] _Cull("Cull", Float) = 0
        _Ice("Ice", Color) = (0.22,0.75,1,1)
        _Tip("Tip", Color) = (0.45,0.32,1,1)
        _Sun("Sun", Color) = (1,0.86,0.56,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+40" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One [_Dst]
            ColorMask RGB
            ZWrite [_WriteDepth]
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Kind, _Gain, _Radius, _Phase, _Heat;
                half4 _Ice, _Tip, _Sun;
                float4 _BlastCenter, _Back, _Attitude;
            CBUFFER_END
            TEXTURE2D(_HullMap);
            SAMPLER(sampler_HullMap);
            struct V {
                float3 pos:POSITION;
                float3 normal:NORMAL;
                half4 color:COLOR;
                float4 uv:TEXCOORD0;
                float4 plume:TEXCOORD1;
                float4 orbit:TEXCOORD2;
            };
            struct F {
                float4 pos:SV_POSITION;
                half4 color:COLOR;
                float2 uv:TEXCOORD0;
                float3 world:TEXCOORD1;
                float3 normal:TEXCOORD2;
                float3 local:TEXCOORD3;
                float4 flow:TEXCOORD4;
            };
            // Clockwise in the vertical plane of each ejecta plume. Inside
            // rises, the top spills away from the crater and the lip falls.
            float2 Roll(float2 p,float2 cs) {
                return float2(dot(p,cs),dot(p,float2(-cs.y,cs.x)));
            }
            void Erupt(V v,inout F o) {
                float3 axis=float3(v.uv.x,0,v.uv.y);
                float3 up=float3(0,1,0);
                float3 crossAxis=cross(axis,up);
                float level=v.uv.z, seed=v.uv.w;
                float t=_Phase;
                float4 plume=v.plume;
                float3 p=v.pos;
                float3 pos;
                float heat=0;
                float3 n=up;
                if(level>3.5) {
                    float age=max(0,t-.058*seed);
                    float start=saturate(age*1.45);
                    float grow=(1-exp2(-age*16))*(1-smoothstep(.29,.64,age));
                    float3 dir=axis*cos(plume.y)+up*sin(plume.y);
                    float3 side=axis*sin(plume.y)-up*cos(plume.y);
                    float s=p.y*.5+.5;
                    float along=plume.x*(1-exp2(-age*16))*lerp(start,1+.19*start,s);
                    float width=plume.z*(1.6-s*1.53)*grow;
                    pos=dir*along+side*(p.x*width)+crossAxis*(p.z*width);
                    heat=1-s;
                } else {
                    bool crown=level<.5;
                    bool baseRing=level>1.5 && level<2.5;
                    bool core=level>2.5;
                    float age=max(0,t-(core?0:(crown?.053:.021)+seed*.073));
                    float spread=1-exp2(-age*(baseRing?9:6.5));
                    float rise=1-exp2(-age*(crown?4.1:6.7));
                    float inflate=1-exp2(-age*(core?17:9));
                    float cool=smoothstep(.56+seed*.28,1.17+seed*.22,t);
                    float size=plume.z*inflate*(1-.77*cool);
                    float spin=(plume.w-.5)*2.7+(core?6.9:5.8)*age*(1.18-.37*seed);
                    float2 cs=float2(cos(spin),sin(spin));
                    float2 curl=Roll(float2(-.77,.41),cs);
                    float r=plume.x*spread+size*.48*curl.x;
                    float y=plume.y*rise+size*.36*curl.y+(baseRing?1.5:2.15)*age*age;
                    if(core) { y=plume.y*rise+age*1.45; r=plume.x*spread; }
                    float3 center=r*axis+y*up;
                    float3 orbit=v.orbit.yzw;
                    float3 domain=p*2.78+orbit*1.7+seed*13.5;
                    float lump=dot(sin(domain.xyz+cos(domain.zxy*1.47+age*2.5)),float3(.088,.09,.1));
                    float stretch=baseRing?.72:(crown?1.16:1.0);
                    if(v.orbit.x<0) {
                        float tip=.5+.5*p.y;
                        float arc=tip*3.22-1.78+spin;
                        float3 radial=-cos(arc)*axis+sin(arc)*up;
                        float3 tangent=sin(arc)*axis+cos(arc)*up;
                        float thick=(1.14-tip)*(.236+.094*sin(arc*6+seed*17));
                        float ring=1.13+.14*sin(tip*4+seed*5)-.14*tip+.12*lump;
                        float3 d=radial*(ring-thick*p.x)+crossAxis*(thick*1.34*p.z+.25*sin(arc*2+seed));
                        d.y*=stretch;
                        pos=center+size*d;
                        n=radial*(-p.x)+tangent*(.23*p.y)+crossAxis*p.z;
                        heat=.78+.21*tip-.81*cool;
                        level=5;
                    } else {
                        float3 d=p*(1+1.18*lump)*v.orbit.x+orbit;
                        d.xy=Roll(d.xy,cs);
                        p.xy=Roll(p.xy,cs);
                        pos=center+size*(axis*d.x+up*(d.y*stretch)+crossAxis*d.z);
                        n=axis*p.x+up*(p.y/stretch)+crossAxis*p.z;
                        heat=(core?1.06:(crown?.33:(baseRing?.78:.58)))+.22*(seed-.5)-cool*.58;
                    }
                    o.local=domain;
                    o.uv.x=cool;
                }
                o.world=TransformObjectToWorld(pos);
                o.normal=TransformObjectToWorldNormal(n);
                o.flow=float4(heat,level,pos.y,length(pos.xz));
                o.pos=TransformWorldToHClip(o.world);
            }
            F Vert(V v) {
                F o=(F)0;
                if(_Kind>12.5 && _Kind<13.5) {
                    o.world=TransformObjectToWorld(v.pos);
                    o.normal=TransformObjectToWorldNormal(v.normal);
                    o.uv=v.uv.xy;
                    o.pos=TransformWorldToHClip(o.world);
                    return o;
                }
                if(_Kind>9.5 && _Kind<10.5) {
                    o.world=TransformObjectToWorld(v.pos);
                    o.pos=TransformWorldToHClip(o.world);
                    return o;
                }
                if(_Kind>7.5 && _Kind<8.5) {
                    float s=v.uv.x, side=v.uv.y, a=v.uv.z;
                    bool freeFlame=v.uv.w<0;
                    float seed=freeFlame ? -1-v.uv.w : v.uv.w;
                    // Integrate flow rate to avoid a phase jump as speed rises.
                    float sec=_Phase+3.25;
                    float time=sec*(.58+.112*sec);
                    float age=frac(seed*47+time*(1.58+.85*seed));
                    float len=4.5+_Heat*(3.3+seed*3.2);
                    // Each loose tongue is born at the shoulder, accelerates
                    // away, rolls off to one side and dies before recycling.
                    float u=freeFlame ? .1+age*(.37+.31*age)+s*(.14+.13*seed) : s;
                    float travel=u*11-time*(14+6*seed)+seed*37;
                    float wave=sin(travel)+.32*sin(1.83*travel+a+time*3);
                    float gust=sin(7*u-10*time+2*a);
                    float curl=freeFlame ? sin(3.14159*s+age*4.5)*age : 0;
                    float spread=smoothstep(0,.45,u);
                    float2 axis=lerp(_Attitude.xy,_Attitude.zw,smoothstep(0,.82,u));
                    float2 radial=float2(cos(a),sin(a));
                    float shoulder=dot(axis,radial);
                    float twist=dot(axis,float2(-radial.y,radial.x));
                    float broadside=dot(axis,axis);
                    len*=1+.21*shoulder+.075*broadside;
                    float w=freeFlame ? (.17+.13*seed)*sin(3.14159*s) : (.34+.24*seed)*(1-u*u);
                    float angle=a+side*w+.12*gust+spread*(.16*wave+.24*curl+.15*sin(a+time*4));
                    angle+=twist*(.34-.23*spread);
                    float r=.44+(.91+.31*_Heat)*(1-exp2(-u*24));
                    r+=(.34*shoulder+.14*broadside)*smoothstep(0,.14,u)*(1-.55*u);
                    r+=spread*(.24*wave+.13*gust)+u*(.25+.43*_Heat);
                    // Give the curling edges thickness even when viewed edge-on.
                    r+=side*w*(.68+.22*wave)*sin(2.2*a+travel*.52);
                    if(freeFlame)r+=age*(.34+.85*seed+.41*curl);
                    float z=-1.17+u*len;
                    float envelope=freeFlame ? smoothstep(0,.21,age)*(1-smoothstep(.46,1,age)) : 1;
                    o.world=TransformObjectToWorld(float3(cos(angle)*r,sin(angle)*r,z));
                    o.pos=TransformWorldToHClip(o.world);
                    o.uv=v.uv.xy;
                    o.flow=float4(seed,travel,envelope*(1+.30*shoulder+.09*broadside),freeFlame ? 1 : 0);
                    return o;
                }
                if(_Kind>2.5 && _Kind<3.5) {
                    Erupt(v,o);
                    return o;
                }
                o.pos = TransformObjectToHClip(v.pos);
                // Depth-test the halo behind the shell, including the recessed
                // hatch, without shifting its projected centre or size.
                if (_Kind > 1.5 && _Kind < 2.5) {
                    float3 view = TransformWorldToView(TransformObjectToWorld(v.pos));
                    o.flow.xy=normalize(mul((float3x3)UNITY_MATRIX_V,_Back.xyz).xy+float2(.0001,0));
                    view.z = min(view.z+_Radius, -_ProjectionParams.y);
                    float4 front = mul(UNITY_MATRIX_P,float4(view,1));
                    o.pos.z = front.z * o.pos.w / front.w;
                }
                o.uv = v.uv.xy;
                o.color = v.color;
                return o;
            }
            float hash21(float2 p) {
                float3 q=frac(p.xyx*.1031);
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float noise2(float2 p) {
                float2 u=frac(p), g=floor(p);
                u=u*u*(3-2*u);
                return lerp(lerp(hash21(g),hash21(g+float2(1,0)),u.x),
                            lerp(hash21(g+float2(0,1)),hash21(g+1),u.x),u.y);
            }
            // Hard paint bands, with a one-pixel antialiased edge.
            float inkStep(float v) {
                float w=max(.009, .57*fwidth(v));
                return smoothstep(-w,w,v);
            }
            float3 paint(float d, float heat) {
                float3 c=float3(.16,0,0);
                c=lerp(c,float3(.73,.002,0),inkStep(d-.145));
                c=lerp(c,float3(1.26,.058,.001),inkStep(d-.36+.13*heat));
                c=lerp(c,float3(1.48,.30,.012),inkStep(d-.77+.42*heat));
                c=lerp(c,float3(1.83,1.04,.27),inkStep(d-1.29+.61*heat));
                return c;
            }
            // Toon lighting on the deformed surface. Lighting follows the
            // crater, while the painted bands travel with the rolling skin.
            half4 Flame(F i) {
                float t=_Phase;
                float heat=i.flow.x;
                float3 view=GetWorldSpaceNormalizeViewDir(i.world);
                float3 face=normalize(cross(ddy(i.world),ddx(i.world)));
                // Burn through the rolling skin in small islands before it
                // contracts to a point. The same pattern travels with the curl.
                float erosion=noise2(i.local.xy*1.13+i.local.z*.52)+.39*noise2(i.local.zy*3.2);
                float fuel=erosion+.38-1.84*i.uv.x;
                clip(fuel);
                if(i.flow.y>4.5) {
                    float surface=abs(dot(normalize(i.normal),view));
                    float bright=heat*.83+.51*surface-.37+.055*sin(i.local.y*3.8);
                    return half4(paint(bright,heat)*_Gain,1);
                }
                if(i.flow.y>3.5) {
                    float v=saturate(dot(view,face))+.63*heat;
                    return half4(paint(.67*v-.15,.75)*_Gain,1);
                }
                float3 n=normalize(normalize(i.normal)+face*.54);
                float silhouette=saturate(dot(n,view));
                float3 local=i.local;
                float3 toPit=GetObjectToWorldMatrix()._m03_m13_m23-i.world;
                float3 source=normalize(toPit+float3(0,2,0));
                float3 drift=sin(local.zxy*1.47+t*2.5);
                float pigment=dot(sin(local.xyz*1.35+drift),float3(.53,.36,.32));
                float bristle=noise2(local.xy*5+local.z*1.91)-.5;
                float glow=dot(n,source)*.31+.20*dot(n,normalize(float3(-.7,.55,.4)));
                float fire=.17+.57*heat+glow+.25*pigment+.07*bristle;
                fire+=.37*(1-smoothstep(.5,4.8,i.flow.z));
                float border=.42+.105*pigment+.105*bristle;
                float3 color=paint(fire,saturate(heat));
                float rim=inkStep(silhouette-border)*inkStep(border+.115-silhouette);
                float lightSide=inkStep(.09+glow+.21*pigment);
                color=lerp(color,float3(1.5,.38,.024),rim*lightSide*saturate(.48+heat));
                float3 ink=lerp(float3(.075,.0003,.001),float3(.74,.022,.002),saturate(heat-.35));
                color=lerp(ink,color,inkStep(silhouette-border+.045));
                color=lerp(color,float3(1.76,.41,.024),1-inkStep(fuel-.067));
                return half4(color*_Gain,1);
            }
            half4 Capsule(F i,bool outside) {
                float3 base=SAMPLE_TEXTURE2D(_HullMap,sampler_HullMap,i.uv).rgb;
                if(!outside)return half4(.036*base+float3(.024,.009,.006),1);
                float3 n=normalize(i.normal);
                float3 view=GetWorldSpaceNormalizeViewDir(i.world);
                float rim=1-saturate(dot(n,view));
                float face=dot(n,-_Back.xyz);
                float key=dot(n,normalize(float3(-.55,.78,.36)));
                float3 lit=base*(float3(.30,.34,.42)+.26*inkStep(key+.18)+.34*inkStep(key-.54));
                float glint=pow(saturate(dot(n,normalize(view+float3(-.46,.72,.51)))),28);
                lit+=float3(.51,.66,.84)*glint;
                float heat=.16+.84*_Heat;
                float flicker=1+.12*sin(_Phase*17+8*n.y)+.09*sin(_Phase*26+n.x*11);
                float leading=smoothstep(.12,.89,face);
                lit+=float3(1,.32,.055)*heat*leading*(.25+base*.48)*flicker;
                lit+=float3(1.84,.55,.06)*heat*(.34+leading)*smoothstep(.4,.87,rim)*flicker;
                lit+=float3(.27,.36,.54)*smoothstep(.63,.93,rim)*(1-leading);
                return half4(lit,1);
            }
            half4 Frag(F i, FRONT_FACE_TYPE faceSign : FRONT_FACE_SEMANTIC) : SV_Target {
                float2 p = 2*i.uv-1;
                float d = dot(p,p);
                float3 c;
                if (_Kind > 13.5) {
                    float2 q=fwidth(i.uv.x)>fwidth(i.uv.y)?p.yx:p;
                    float fade=saturate(1-q.x*q.x);
                    float stripe=exp2(-q.y*q.y*11)*fade+.18*saturate(1-d);
                    return half4(i.color.rgb*(2.6*stripe*i.color.a*_Gain),0);
                } else if (_Kind > 12.5) {
                    return Capsule(i,IS_FRONT_VFACE(faceSign,true,false));
                } else if (_Kind > 11.5) {
                    float shape=abs(p.y-.23*sin(p.x*3))+.69*p.x*p.x;
                    float alpha=(1-smoothstep(.46,.65,shape))*i.color.a;
                    return half4(i.color.rgb*(.63+.44*step(0,p.y))*alpha,alpha);
                } else if (_Kind > 10.5) {
                    float2 q=p*float2(1,1.16);
                    float curl=noise2(p*3.4+_Phase*2)+.47*noise2(p*8-_Phase*2);
                    float edge=.76-length(q)+.26*(curl-.75);
                    float alpha=smoothstep(0,.36,edge)*i.color.a;
                    float3 toner=lerp(float3(.16,.093,.051),float3(.92,.55,.25),saturate(.45+.33*p.y+.41*(curl-.7)));
                    return half4(toner*alpha,alpha);
                } else if (_Kind > 9.5) {
                    float3 n=normalize(cross(ddy(i.world),ddx(i.world)));
                    float facing=dot(n,normalize(_BlastCenter.xyz-i.world));
                    float top=saturate(.48+.5*n.y-.2*n.x);
                    float3 rock=lerp(float3(.021,.01,.008),float3(.185,.13,.082),floor(top*4)*.25);
                    rock+=float3(1.4,.31,.028)*pow(saturate(facing+.08),2)*saturate(1.3-_Phase);
                    return half4(rock,1);
                } else if (_Kind > 8.5) {
                    float2 sq=p*p;
                    float crossLight=exp2(-sq.x*9-sq.y*760)+exp2(-sq.y*6-sq.x*760);
                    float sparkle=exp2(-d*125)*2.1+.84*crossLight+.18*exp2(-d*6);
                    return half4(i.color.rgb*sparkle*_Gain*i.color.a,0);
                } else if (_Kind > 7.5) {
                    float s=i.uv.x, lateral=i.uv.y;
                    // Advect the hot core, holes and cooler boundary together.
                    // Keep the coordinates signed so opposite edges evolve differently.
                    float2 f=float2(i.flow.y*.46,lateral*1.55+i.flow.x*17);
                    float eddy=noise2(f);
                    float billow=noise2(f*2.32+float2(_Phase*2.4,eddy*1.8));
                    float lift=(eddy-.5)*.92+(billow-.5)*.48;
                    float edge=abs(lateral+.21*sin(i.flow.y+3*eddy)*s);
                    float fuel=1-edge*edge-s*(1.03-.37*i.flow.w)+lift*(.58+1.26*s);
                    float opacity=smoothstep(-.16,.28,fuel)*(1-smoothstep(.55,1,s))*i.flow.z;
                    opacity*=1-smoothstep(.66,1,abs(lateral));
                    float3 fire=lerp(float3(.72,.032,.003),float3(1.65,.21,.012),inkStep(fuel-.29));
                    fire=lerp(fire,float3(2.05,.84,.17),inkStep(fuel-.68));
                    float3 rel=i.world-_BlastCenter.xyz;
                    float radius=length(cross(rel,GetWorldSpaceNormalizeViewDir(i.world)))/max(_Radius,.001);
                    float mask=lerp(.025,1,smoothstep(.82,1.29,radius));
                    float gain=(.32+.65*_Heat)*smoothstep(0,.14,_Heat)*_Gain;
                    return half4(fire*gain*opacity*mask,0);
                } else if (_Kind > 6.5) {
                    float2 b=float2(p.x*(1.08+i.color.g*.9),p.y);
                    float shape=max(abs(b.x+.27*b.y),max(abs(b.y-.14*b.x),abs(.66*b.x-.8*b.y)));
                    float alpha=(1-smoothstep(.66,.87,shape))*i.color.a;
                    float hot=exp2(-4*_Phase)*saturate(.52+b.x-b.y)*i.color.r;
                    c=float3(.083,.003,.004)*(.6+i.color.r)+float3(1.11,.139,.018)*hot;
                    return half4(c*alpha*_Gain,alpha);
                } else if (_Kind > 5.5) {
                    float x=abs(p.x), y=abs(p.y);
                    float slash=.73-.63*y-x;
                    float alpha=inkStep(slash)*i.color.a;
                    c=lerp(float3(.086,.002,.003),float3(1.35,.44,.075),inkStep(slash-.25));
                    return half4(c*alpha*_Gain,alpha);
                } else if (_Kind > 4.5) {
                    float2 q=p*p;
                    float beam=exp2(-q.x*6-q.y*1700)+.38*exp2(-q.x*85-q.y*11);
                    c=(float3(1,.46,.095)*(1.35*exp2(-d*6)+beam*2.6)
                       +float3(1,.84,.65)*4*exp2(-d*48))*saturate(1-d);
                } else if (_Kind > 3.5) {
                    float r=length(p);
                    float f=noise2(12*p+_Phase*2);
                    float dist=abs(r-.84-.03*(f-.5));
                    float shell=exp2(-dist*dist*3100)+.32*exp2(-dist*dist*130);
                    float ripple=exp2(-pow(abs(r-.74),2)*4200);
                    c=(float3(1,.55,.15)*shell*3.4*(.52+f)+float3(1,.25,.025)*ripple*1.15
                         +float3(1,.22,.014)*.38*saturate(1-r))*saturate((1-r)*12);
                } else if (_Kind > 2.5) {
                    return Flame(i);
                } else if (_Kind < 0.5) {
                    float t = saturate(i.uv.x);
                    // White incandescent spine, narrow amber fringe and
                    // gaps in the older fragments. No whole-tail colour sweep.
                    float y=p.y;
                    float travel=t*27-_Phase*10;
                    float grain=noise2(float2(travel,y*13))+.27*noise2(float2(travel*4,y*27));
                    float fw=1+115*pow(fwidth(y),2);
                    float core=exp2(-y*y*94/fw)*rsqrt(fw);
                    float soft=exp2(-y*y*17);
                    float edge=exp2(-y*y*6)*(1-y*y);
                    float breaks=lerp(1,smoothstep(.28,.81,grain),smoothstep(.21,.66,t));
                    float spark=exp2(-y*y*8)*smoothstep(.65,1.07,grain);
                    float3 gold=float3(1.36,.67,.19);
                    float3 tint=lerp(float3(1.26,1.15,1.12),gold,smoothstep(.065,.49,t));
                    float decay=(1-smoothstep(.12,.92,t))*(1-t*.63);
                    c=tint*decay*(core*(1.86-1.2*t)*breaks+soft*(.12+.26*grain)*breaks+.065*edge);
                    c+=gold*.39*spark*(1-t);
                    c*=smoothstep(0,.022,t);
                } else {
                    float edge = saturate(1-d);
                    float2 q = p*p;
                    if (_Kind > 1.5) {
                        float along=dot(p,i.flow.xy);
                        float across=dot(p,float2(-i.flow.y,i.flow.x));
                        float glow=exp2(-4*along*along-6*across*across);
                        c=float3(1,.38,.087)*(.69*glow+.23*exp2(-3*d))*edge;
                    } else {
                        float rays = exp2(-q.x*5-q.y*200)+exp2(-q.x*200-q.y*5);
                        c = i.color.rgb*(3.3*exp2(-18*d)+0.48*rays+0.35*exp2(-3*d))*edge;
                    }
                }
                return half4(c*i.color.a*_Gain,0);
            }
            ENDHLSL
        }
    }
}


