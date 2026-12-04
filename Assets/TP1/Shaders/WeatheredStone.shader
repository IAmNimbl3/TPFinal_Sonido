Shader "TP1/WeatheredStone" {
 Properties { _BaseColor("Moss",Color)=(.19,.27,.15,1) _EarthColor("Earth",Color)=(.27,.23,.16,1) _StoneColor("Stone",Color)=(.38,.39,.32,1) }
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
 CBUFFER_START(UnityPerMaterial) float4 _BaseColor,_EarthColor,_StoneColor; CBUFFER_END
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 V vert(A a){V o;o.w=TransformObjectToWorld(a.p.xyz);o.p=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(a.n);o.fog=ComputeFogFactor(o.p.z);return o;}
 half4 frag(V i):SV_Target {
  float2 coord=i.w.xz+i.w.y*.72; float n=noise(coord*.7)+.28*noise(coord*3);
  float3 base=lerp(_EarthColor.rgb,_BaseColor.rgb,smoothstep(.42,.7,n));
  base=lerp(base,_StoneColor.rgb,saturate((normalize(i.n).y-.6)*1.5));
  float grain=noise(coord*16)+.3*noise(coord*51);
  base*=.74+.35*grain;
  float2 leafCell=frac(i.w.xz*11)-.5;
  float leaf=step(.95,hash(floor(i.w.xz*11)))*(1-smoothstep(.12,.28,length(leafCell*float2(1,2.3))));
  
  Light l=GetMainLight(TransformWorldToShadowCoord(i.w));float3 norm=normalize(i.n);
  float3 lit=SampleSH(norm)*.85+l.color*saturate(dot(norm,l.direction))*lerp(.08,1,l.shadowAttenuation);
  return half4(MixFog(base*lit,i.fog),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 } }

