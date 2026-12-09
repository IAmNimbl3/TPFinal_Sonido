Shader "TP1/ForestGrass" {
 Properties { _BaseColor("Tint",Color)=(1,1,1,1) _TipColor("Dry tips",Color)=(.78,.66,.32,1) }
 SubShader { Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" } Cull Off
 HLSLINCLUDE
 #include "TP1Common.hlsl"
 CBUFFER_START(UnityPerMaterial) float4 _BaseColor,_TipColor; CBUFFER_END
 ENDHLSL

 Pass { Name "ForwardLit" Tags { "LightMode"="UniversalForwardOnly" }
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include_with_pragmas "TP1ForwardPragmas.hlsl"
 struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 color:COLOR;float2 uv:TEXCOORD0;};
 struct V {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;float4 color:COLOR;float fog:TEXCOORD2;float h:TEXCOORD3;};
 V vert(A a){V o;float3 w=TransformObjectToWorld(a.positionOS.xyz);
  // viento: ráfagas lentas que recorren el prado más un temblor fino
  float gust=.6+.4*sin(_Time.y*.6+w.x*.08+w.z*.05);
  w.x+=sin(w.x*.7+w.z*.4+_Time.y*1.4)*a.uv.y*a.uv.y*.12*gust;
  w.z+=cos(w.x*.5+_Time.y)*a.uv.y*.06*gust;
  o.positionWS=w;o.positionCS=TransformWorldToHClip(w);o.normalWS=TransformObjectToWorldNormal(a.normalOS);o.color=a.color*_BaseColor;o.fog=ComputeFogFactor(o.positionCS.z);o.h=a.uv.y;return o;}
 half4 frag(V i, bool front:SV_IsFrontFace):SV_Target {
  float h=saturate(i.h);
  float patch=tp1Noise(i.positionWS.xz*.15);
  float3 col=i.color.rgb*lerp(.32,.85,h);
  col*=.85+.3*tp1Hash(floor(i.positionWS.xz*2.3));
  col=lerp(col,_TipColor.rgb*.42,h*h*(.12+.38*patch));
  float luma=dot(col,float3(.3,.59,.11)); col=max(lerp(luma,col,1.35),0); // compensa el sol naranja
  float3 n=normalize(i.normalWS)*(front?1:-1);
  n=normalize(lerp(n,float3(0,1,0),.6));
  TP1Surface s=TP1DefaultSurface(i.positionWS,n,col);
  s.ambient=.75; s.shadowFloor=.1; s.wrap=.2; s.translucency=.45*h; s.specular=.03*h; s.smoothness=.4;
  return half4(MixFog(TP1Shade(s,i.positionCS),i.fog),1);
 }
 ENDHLSL
 } } }
