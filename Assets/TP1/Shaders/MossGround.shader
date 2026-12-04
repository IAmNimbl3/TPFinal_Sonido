Shader "TP1/MossGround" {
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
  float n=noise(i.w.xz*.19)+.24*noise(i.w.xz*.9);
  float3 base=lerp(_EarthColor.rgb,_BaseColor.rgb,smoothstep(.42,.7,n));
  base=lerp(base,_StoneColor.rgb,saturate((1-normalize(i.n).y)*3));
  float grain=noise(i.w.xz*9)+.35*noise(i.w.xz*37);
  base*=.74+.35*grain;
  float2 leafCell=frac(i.w.xz*11)-.5;
  float leaf=step(.95,hash(floor(i.w.xz*11)))*(1-smoothstep(.12,.28,length(leafCell*float2(1,2.3))));
  base=lerp(base,float3(.30,.19,.075),leaf*.28);
  float desert=smoothstep(29,45,-i.w.x);
  float sandPhase=i.w.x*17+i.w.z*9+noise(i.w.xz*.5)*4;
  float sandFade=1-smoothstep(12,45,distance(i.w,_WorldSpaceCameraPos));
  float3 sand=float3(.56,.356,.153)*(.86+.26*noise(i.w.xz*.16));
  sand=lerp(sand,float3(.254,.125,.06),saturate((1-i.n.y)*3)*.65);
  sand*=.93+.09*noise(i.w.xz*35)+sin(sandPhase)*.025*sandFade;
  base=lerp(base,sand,desert);
  Light l=GetMainLight(TransformWorldToShadowCoord(i.w));float3 norm=normalize(i.n+desert*float3(cos(sandPhase)*.075*sandFade,0,cos(sandPhase)*.04*sandFade));
  float3 lit=SampleSH(norm)*lerp(.85,.9,desert)+l.color*saturate(dot(norm,l.direction))*lerp(.08,1,l.shadowAttenuation);
  return half4(MixFog(base*lit,i.fog),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 } }

