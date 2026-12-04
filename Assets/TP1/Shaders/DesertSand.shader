Shader "TP1/DesertSand" {
 Properties { _BaseColor("Sand",Color)=(.62,.43,.24,1) _RockColor("Rock",Color)=(.40,.26,.14,1) }
 SubShader { Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
 Pass { Tags { "LightMode"="UniversalForwardOnly" }
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct A {float4 p:POSITION;float3 n:NORMAL;};
 struct V {float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float fog:TEXCOORD2;};
 CBUFFER_START(UnityPerMaterial) float4 _BaseColor,_RockColor; CBUFFER_END
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 V vert(A a){V o;o.w=TransformObjectToWorld(a.p.xyz);o.p=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(a.n);o.fog=ComputeFogFactor(o.p.z);return o;}
 half4 frag(V i):SV_Target {
  float n=noise(i.w.xz*.16), grain=noise(i.w.xz*35);
  float phase=i.w.x*17+i.w.z*9+noise(i.w.xz*.5)*4;
  float ripple=sin(phase), fade=1-smoothstep(12,45,distance(i.w,_WorldSpaceCameraPos));
  float3 norm=normalize(i.n+float3(cos(phase)*.075*fade,0,cos(phase)*.04*fade));
  float3 base=lerp(_BaseColor.rgb*.86,_BaseColor.rgb*1.12,n);
  base=lerp(base,_RockColor.rgb,saturate((1-i.n.y)*3)*.65);
  base*=.93+.09*grain+ripple*.025*fade;
  Light l=GetMainLight(TransformWorldToShadowCoord(i.w));
  float3 lit=SampleSH(norm)*.9+l.color*saturate(dot(norm,l.direction))*lerp(.08,1,l.shadowAttenuation);
  return half4(MixFog(base*lit,i.fog),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 } }
