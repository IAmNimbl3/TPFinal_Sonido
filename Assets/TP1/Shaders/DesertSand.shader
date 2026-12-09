Shader "TP1/DesertSand" {
 Properties { _BaseColor("Sand",Color)=(.62,.43,.24,1) _RockColor("Rock",Color)=(.40,.26,.14,1) }
 SubShader { Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
 HLSLINCLUDE
 #include "TP1Common.hlsl"
 CBUFFER_START(UnityPerMaterial) float4 _BaseColor,_RockColor; CBUFFER_END
 ENDHLSL

 Pass { Name "ForwardLit" Tags { "LightMode"="UniversalForwardOnly" }
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include_with_pragmas "TP1ForwardPragmas.hlsl"
 struct A {float4 p:POSITION;float3 n:NORMAL;};
 struct V {float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float fog:TEXCOORD2;};
 V vert(A a){V o;o.w=TransformObjectToWorld(a.p.xyz);o.p=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(a.n);o.fog=ComputeFogFactor(o.p.z);return o;}
 half4 frag(V i):SV_Target {
  float n=tp1Noise(i.w.xz*.16), grain=tp1Noise(i.w.xz*35);
  float phase=i.w.x*17+i.w.z*9+tp1Noise(i.w.xz*.5)*4;
  float ripple=sin(phase), fade=1-smoothstep(12,45,distance(i.w,_WorldSpaceCameraPos));
  float3 norm=normalize(i.n+float3(cos(phase)*.075*fade,0,cos(phase)*.04*fade));
  float3 base=lerp(_BaseColor.rgb*.86,_BaseColor.rgb*1.12,n);
  base=lerp(base,_RockColor.rgb,saturate((1-i.n.y)*3)*.65);
  base*=.93+.09*grain+ripple*.025*fade;
  TP1Surface s=TP1DefaultSurface(i.w,norm,base);
  s.ambient=.9; s.shadowFloor=.08; s.wrap=.1; s.specular=.08; s.smoothness=.3;
  half3 col=TP1Shade(s,i.p);
  // Destellos de granos de arena al sol
  Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
  float3 v=GetWorldSpaceNormalizeViewDir(i.w);
  float glint=step(.993,tp1Hash(floor(i.w.xz*55)))*pow(saturate(dot(reflect(-sun.direction,norm),v)),12);
  col+=glint*sun.color*sun.shadowAttenuation*fade*1.6;
  return half4(MixFog(col,i.fog),1);
 }
 ENDHLSL
 }

 Pass { Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZWrite On ZTest LEqual ColorMask 0
 HLSLPROGRAM
 #pragma vertex TP1ShadowVert
 #pragma fragment TP1ShadowFrag
 #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
 ENDHLSL
 }
 Pass { Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ZWrite On ColorMask R
 HLSLPROGRAM
 #pragma vertex TP1DepthVert
 #pragma fragment TP1DepthFrag
 ENDHLSL
 }
 Pass { Name "DepthNormals" Tags { "LightMode"="DepthNormals" } ZWrite On
 HLSLPROGRAM
 #pragma vertex TP1DepthVert
 #pragma fragment TP1DepthNormalsFrag
 ENDHLSL
 }
 } }
