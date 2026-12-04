Shader "TP1/River" {
 Properties {_BaseColor("Deep water",Color)=(.055,.24,.24,1) _FoamColor("Ripples",Color)=(.5,.7,.62,1)}
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Cull Off
 Pass {Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct A {float4 p:POSITION;float2 uv:TEXCOORD0;}; struct V {float4 p:SV_POSITION;float3 w:TEXCOORD0;float2 uv:TEXCOORD1;float fog:TEXCOORD2;};
 CBUFFER_START(UnityPerMaterial) float4 _BaseColor;float4 _FoamColor;CBUFFER_END
 V vert(A a){V o;float3 w=TransformObjectToWorld(a.p.xyz);w.y+=sin(w.z*2+_Time.y*1.3)*.025+sin(w.x*3+w.z*1.7+_Time.y)*.015;o.w=w;o.p=TransformWorldToHClip(w);o.uv=a.uv;o.fog=ComputeFogFactor(o.p.z);return o;}
 half4 frag(V i):SV_Target{float t=_Time.y;float rip=sin(i.w.z*9-i.w.x*1.4+t*2+sin(i.w.x*5+i.w.z*.7))*sin(i.w.x*7+i.w.z*2-t);float f=pow(saturate(rip),14);float3 eye=normalize(GetWorldSpaceViewDir(i.w));float fres=pow(1-saturate(eye.y),4);float edge=pow(abs(i.uv.x*2-1),22);float3 col=lerp(_BaseColor.rgb,float3(.35,.51,.50),fres*.7);col+=_FoamColor.rgb*(f*.55+edge*.3);return half4(MixFog(col,i.fog),1);}
 ENDHLSL
 } } }
