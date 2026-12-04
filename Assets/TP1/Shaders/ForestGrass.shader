Shader "TP1/ForestGrass" {
 Properties { _BaseColor("Tint",Color)=(1,1,1,1) }
 SubShader { Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" } Cull Off
 Pass { Tags { "LightMode"="UniversalForwardOnly" }
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 color:COLOR;float2 uv:TEXCOORD0;};
 struct V {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;float4 color:COLOR;float fog:TEXCOORD2;};
 CBUFFER_START(UnityPerMaterial) float4 _BaseColor; CBUFFER_END
 V vert(A a){V o;float3 w=TransformObjectToWorld(a.positionOS.xyz);w.x+=sin(w.x*.7+w.z*.4+_Time.y*1.4)*a.uv.y*a.uv.y*.12;w.z+=cos(w.x*.5+_Time.y)*a.uv.y*.06;o.positionWS=w;o.positionCS=TransformWorldToHClip(w);o.normalWS=TransformObjectToWorldNormal(a.normalOS);o.color=a.color*_BaseColor;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
 half4 frag(V i):SV_Target {Light l=GetMainLight(TransformWorldToShadowCoord(i.positionWS));half ndl=.25+.55*abs(dot(normalize(i.normalWS),l.direction));half3 c=i.color.rgb*(SampleSH(float3(0,1,0))*.6+l.color*ndl*lerp(.25,1,l.shadowAttenuation));return half4(MixFog(c,i.fog),1);}
 ENDHLSL
 } } }

