Shader "TP1/WeatheredStone" {
 Properties { _BaseColor("Moss",Color)=(.19,.27,.15,1) _EarthColor("Earth",Color)=(.27,.23,.16,1) _StoneColor("Stone",Color)=(.38,.39,.32,1) }
 SubShader { Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
 HLSLINCLUDE
 #include "TP1Common.hlsl"
 CBUFFER_START(UnityPerMaterial) float4 _BaseColor,_EarthColor,_StoneColor; CBUFFER_END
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
  float3 geoN=normalize(i.n);
  float2 coord=i.w.xz+i.w.y*.72;
  float n=tp1Noise(coord*.7)+.28*tp1Noise(coord*3);
  float3 base=lerp(_EarthColor.rgb,_BaseColor.rgb,smoothstep(.42,.7,n));
  // El musgo se junta arriba; las caras laterales muestran la piedra con vetas
  float top=saturate((geoN.y-.6)*1.5);
  float veins=smoothstep(.45,.5,abs(frac(i.w.y*1.7+tp1Noise(coord*1.3)*.8)-.5));
  float3 stone=_StoneColor.rgb*(1-.18*veins);
  base=lerp(stone,base,top*smoothstep(.3,.6,n));
  float grain=tp1Noise(coord*16)+.3*tp1Noise(coord*51);
  base*=.74+.35*grain;
  float near=1-smoothstep(8,35,distance(i.w,_WorldSpaceCameraPos));
  float3 norm=tp1BumpNormal(geoN,coord,3.5,.22*near);
  TP1Surface s=TP1DefaultSurface(i.w,norm,base);
  s.ambient=.85; s.shadowFloor=.06; s.wrap=.1; s.specular=.07*(1-top); s.smoothness=.45;
  return half4(MixFog(TP1Shade(s,i.p),i.fog),1);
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
