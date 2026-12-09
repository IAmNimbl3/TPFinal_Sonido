// Partículas de ambiente del TP1: hojas, polvo al sol, arena, luciérnagas.
// _Lit = 1 las ilumina el sol (con su sombra) y el cielo; 0 brillan por su cuenta.
// Suaves contra la geometría (leen el depth texture) y con la niebla de la escena.
Shader "TP1/AmbientParticle" {
 Properties {
  _BaseMap("Texture",2D)="white"{}
  _BaseColor("Color",Color)=(1,1,1,1)
  _Lit("Lit by sun",Range(0,1))=1
  _Translucency("Backlit glow",Range(0,2))=.6
  _SoftDistance("Soft distance",Float)=.4
  [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend("Src",Float)=5
  [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Dst",Float)=10
 }
 SubShader { Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
 Pass { Tags { "LightMode"="UniversalForwardOnly" } Blend [_SrcBlend] [_DstBlend] ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
 TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
 CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST,_BaseColor; float _Lit,_Translucency,_SoftDistance,_SrcBlend,_DstBlend; CBUFFER_END
 struct A {float4 p:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
 struct V {float4 p:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;float3 w:TEXCOORD1;float fog:TEXCOORD2;};
 V vert(A a){V o;o.w=TransformObjectToWorld(a.p.xyz);o.p=TransformWorldToHClip(o.w);o.color=a.color;o.uv=TRANSFORM_TEX(a.uv,_BaseMap);o.fog=ComputeFogFactor(o.p.z);return o;}
 half4 frag(V i):SV_Target{
  half4 c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv)*_BaseColor*i.color;
  float2 suv=GetNormalizedScreenSpaceUV(i.p);
  float scene=LinearEyeDepth(SampleSceneDepth(suv),_ZBufferParams);
  float self=LinearEyeDepth(i.p.z,_ZBufferParams);
  c.a*=saturate((scene-self)/max(_SoftDistance,1e-3))*saturate((self-_ProjectionParams.y)*2);
  Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
  float3 v=GetWorldSpaceNormalizeViewDir(i.w);
  float back=pow(saturate(dot(v,-sun.direction)),6)*_Translucency;
  half3 lit=SampleSH(float3(0,1,0))*.8+sun.color*sun.shadowAttenuation*(.55+back);
  c.rgb*=lerp(half3(1,1,1),lit,_Lit);
  // aditivo (Dst=One): la niebla apaga el brillo; mezcla normal: toma el color de la niebla
  if(_DstBlend==1) c.rgb*=ComputeFogIntensity(i.fog); else c.rgb=MixFog(c.rgb,i.fog);
  if(_DstBlend==1) c.rgb*=c.a;
  return c;
 }
 ENDHLSL
 } } }
