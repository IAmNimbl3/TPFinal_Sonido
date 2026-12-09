Shader "TP1/MossGround" {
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
  float camDist=distance(i.w,_WorldSpaceCameraPos);
  float near=1-smoothstep(10,40,camDist);

  // Musgo, tierra y piedra
  float n=tp1Noise(i.w.xz*.19)+.24*tp1Noise(i.w.xz*.9);
  float3 base=lerp(_EarthColor.rgb,_BaseColor.rgb,smoothstep(.36,.66,n));
  base=lerp(base,_StoneColor.rgb,saturate((1-geoN.y)*3));
  float grain=tp1Noise(i.w.xz*9)+.35*tp1Noise(i.w.xz*37);
  base*=.74+.35*grain;

  // Hojarasca de otoño: manchones bajo los árboles, hojas rotadas de varios tonos
  float desert=smoothstep(29,45,-i.w.x);
  float2 id=floor(i.w.xz*3.6); float2 cell=frac(i.w.xz*3.6)-.5;
  float ang=tp1Hash(id+3.1)*6.2832; float2x2 rot=float2x2(cos(ang),-sin(ang),sin(ang),cos(ang));
  float2 lc=mul(rot,cell+(float2(tp1Hash(id+1.7),tp1Hash(id+9.2))-.5)*.35);
  float leafShape=1-smoothstep(.16,.2,length(lc*float2(1,2.3)));
  float litter=smoothstep(.35,.75,tp1Noise(i.w.xz*.09+4.0));
  float leafMask=step(1-(.10+.45*litter),tp1Hash(id))*leafShape*(1-desert)*saturate(geoN.y*2-1);
  float tone=tp1Hash(id+5.3);
  float3 leafCol=tone<.35?float3(.50,.16,.05):(tone<.75?float3(.66,.33,.07):float3(.72,.55,.16));
  base=lerp(base,leafCol*(.8+.35*grain),leafMask*.85);
  base=lerp(base,base*float3(1.05,.92,.80),litter*.35*(1-desert));

  // Arena del cañón
  float sandPhase=i.w.x*17+i.w.z*9+tp1Noise(i.w.xz*.5)*4;
  float3 sand=float3(.56,.356,.153)*(.86+.26*tp1Noise(i.w.xz*.16));
  sand=lerp(sand,float3(.254,.125,.06),saturate((1-i.n.y)*3)*.65);
  sand*=.93+.09*tp1Noise(i.w.xz*35)+sin(sandPhase)*.025*near;
  base=lerp(base,sand,desert);

  float3 norm=tp1BumpNormal(geoN,i.w.xz,2.2,.18*near*(1-desert));
  norm=normalize(norm+desert*float3(cos(sandPhase)*.075*near,0,cos(sandPhase)*.04*near));

  TP1Surface s=TP1DefaultSurface(i.w,norm,base);
  s.ambient=lerp(.85,.9,desert); s.shadowFloor=.06; s.wrap=.15;
  s.specular=lerp(.04,.08,desert); s.smoothness=.35;
  half3 col=TP1Shade(s,i.p);

  // Destellos de granos de arena al sol
  Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
  float3 v=GetWorldSpaceNormalizeViewDir(i.w);
  float glint=step(.993,tp1Hash(floor(i.w.xz*55)))*pow(saturate(dot(reflect(-sun.direction,norm),v)),12);
  col+=glint*sun.color*sun.shadowAttenuation*desert*near*1.6;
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
