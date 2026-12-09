Shader "TP1/River" {
 Properties {
  _BaseColor("Deep water",Color)=(.055,.24,.24,1)
  _FoamColor("Ripples",Color)=(.5,.7,.62,1)
  _ShallowColor("Shallow tint",Color)=(.62,.82,.74,1)
  _Absorption("Absorption",Range(.1,4))=1.1
  _Flow("Flow (xz dir, speed)",Vector)=(0,1,.35,0)
  _Refraction("Refraction",Range(0,.08))=.035
 }
 SubShader { Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
 HLSLINCLUDE
 #include "TP1Common.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
 CBUFFER_START(UnityPerMaterial) float4 _BaseColor,_FoamColor,_ShallowColor,_Flow; float _Absorption,_Refraction; CBUFFER_END
 ENDHLSL

 Pass { Name "ForwardLit" Tags { "LightMode"="UniversalForwardOnly" } Cull Off ZWrite Off Blend Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include_with_pragmas "TP1ForwardPragmas.hlsl"
 #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
 #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
 #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
 struct A {float4 p:POSITION;float2 uv:TEXCOORD0;};
 struct V {float4 p:SV_POSITION;float3 w:TEXCOORD0;float2 uv:TEXCOORD1;float fog:TEXCOORD2;};
 V vert(A a){V o;float3 w=TransformObjectToWorld(a.p.xyz);w.y+=sin(w.z*2+_Time.y*1.3)*.025+sin(w.x*3+w.z*1.7+_Time.y)*.015;o.w=w;o.p=TransformWorldToHClip(w);o.uv=a.uv;o.fog=ComputeFogFactor(o.p.z);return o;}

 // altura de las ondas: dos capas de ruido que corren con la corriente, en sentidos cruzados
 float waveHeight(float2 xz,float t){
  float2 dir=normalize(_Flow.xy+1e-4); float sp=_Flow.z;
  return tp1Noise(xz*1.6-dir*t*sp*1.6)*.6+tp1Noise(xz*3.7-dir*t*sp*2.4+float2(t*.15,0))*.3+tp1Noise(xz*9.0-dir*t*sp*3.5)*.04;
 }
 float3 waveNormal(float2 xz,float t,float strength){
  const float e=.05; float h=waveHeight(xz,t);
  float3 g=float3(waveHeight(xz+float2(e,0),t)-h,0,waveHeight(xz+float2(0,e),t)-h)/e;
  return normalize(float3(0,1,0)-g*strength);
 }

 half4 frag(V i):SV_Target{
  float t=_Time.y;
  float2 suv=GetNormalizedScreenSpaceUV(i.p);
  float surfDepth=LinearEyeDepth(i.p.z,_ZBufferParams);
  float sceneDepth=LinearEyeDepth(SampleSceneDepth(suv),_ZBufferParams);
  float thick=max(sceneDepth-surfDepth,0);

  float camDist=distance(i.w,_WorldSpaceCameraPos);
  float near=1-smoothstep(15,60,camDist);
  float3 n=waveNormal(i.w.xz,t,lerp(.04,.11,near)*saturate(thick*3));
  float3 v=GetWorldSpaceNormalizeViewDir(i.w);

  // refracción: desplaza la imagen de abajo, sin traer lo que está delante del agua
  float2 ruv=suv+n.xz*_Refraction*saturate(thick);
  float rDepth=LinearEyeDepth(SampleSceneDepth(ruv),_ZBufferParams);
  if(rDepth<surfDepth) ruv=suv;
  float rThick=max(LinearEyeDepth(SampleSceneDepth(ruv),_ZBufferParams)-surfDepth,0);
  float3 below=SampleSceneColor(ruv);

  // absorción: lo poco profundo deja ver el fondo, lo hondo toma el color del agua
  Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
  float3 waterLit=_BaseColor.rgb*(SampleSH(float3(0,1,0))*.9+sun.color*.25*sun.shadowAttenuation);
  float absorb=1-exp(-rThick*_Absorption);
  float3 col=lerp(below*_ShallowColor.rgb,waterLit,absorb);

  // reflejo del cielo / sonda con Fresnel
  float ndv=saturate(dot(n,v));
  float fres=.02+.98*pow(1-ndv,5);
  float3 refl=GlossyEnvironmentReflection(reflect(-v,n),i.w,.08,1,suv);
  col=lerp(col,refl*float3(.92,.95,.9),fres*.6);

  // destellos del sol
  float3 h=SafeNormalize(sun.direction+v);
  float spec=pow(saturate(dot(n,h)),420)*6+pow(saturate(dot(n,h)),60)*.25;
  col+=spec*sun.color*sun.shadowAttenuation;

  // espuma en la orilla y alrededor de las piedras
  float foamN=tp1Noise(i.w.xz*4-normalize(_Flow.xy+1e-4)*t*_Flow.z*3);
  float shore=1-smoothstep(0,.35,thick);
  float foam=saturate(shore*1.4-foamN*.8)*(1-smoothstep(25,60,camDist));
  float edge=pow(abs(i.uv.x*2-1),28);
  float3 foamLit=_FoamColor.rgb*(SampleSH(float3(0,1,0))+sun.color*sun.shadowAttenuation*.8);
  col=lerp(col,foamLit,saturate(foam*.75+edge*.25));

  return half4(MixFog(col,i.fog),1);
 }
 ENDHLSL
 } } }
