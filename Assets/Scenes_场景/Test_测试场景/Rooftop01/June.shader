Shader "Rooftop01/June" {
Properties { _Blue ("Blue",Color)=(0.15,0.49,0.94,1) _Low ("Horizon",Color)=(0.68,0.89,1,1) }
SubShader {
Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
Cull Off ZWrite Off
Pass {
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct v2f {float4 pos:SV_POSITION; float3 d:TEXCOORD0;};
float4 _Blue,_Low;
v2f vert(float4 pos:POSITION){v2f o;o.pos=TransformObjectToHClip(pos.xyz);o.d=pos.xyz;return o;}
float hash21(float2 p){float3 a=frac(p.xyx*.1031);a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
float no(float2 p){float2 t=frac(p),i=floor(p);t=t*t*(3-2*t);return lerp(lerp(hash21(i),hash21(i+float2(1,0)),t.x),lerp(hash21(i+float2(0,1)),hash21(i+1),t.x),t.y);}
float clouds(float2 x){return no(x)*.54+no(x*2.13)*.25+no(x*4.22)*.13+no(x*9)*.055+no(x*18)*.025;}
float4 frag(v2f i):SV_Target{
float3 d=normalize(i.d);float h=saturate(d.y);
float3 sky=lerp(_Low.rgb,_Blue.rgb,smoothstep(0,.38,h));
float2 uv=d.xz/(h+.085)*.73+float2(15.7,23.1);
float a=clouds(uv);float shade=saturate(.73+(a-clouds(uv+float2(.085,.12)))*4);
float3 cl=lerp(float3(.48,.72,.97),float3(1.3,1.26,1.18),shade);
return float4(lerp(sky,cl,smoothstep(.53,.585,a)*smoothstep(.012,.085,h)),1);}
ENDHLSL
}
}
}
