Shader "Southpoint/Hills" {
 Properties {
  _BaseMap ("Land", 2D) = "white" {}
  _Shade ("Roots", 2D) = "white" {}
  _Detail ("Detail",2D) = "white" {}
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Pass {
 Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.5
 #pragma multi_compile_instancing
 #pragma multi_compile_fog
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
 TEXTURE2D(_Shade);SAMPLER(sampler_Shade);
 TEXTURE2D(_Detail);SAMPLER(sampler_Detail);
 struct App {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Var {float4 clip:SV_POSITION;float3 pos:TEXCOORD0;float2 uv:TEXCOORD1;half fog:TEXCOORD2;half3 normal:TEXCOORD3;UNITY_VERTEX_OUTPUT_STEREO};
 Var vert(App v){
  UNITY_SETUP_INSTANCE_ID(v);Var o;UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
  o.pos=TransformObjectToWorld(v.vertex.xyz);o.clip=TransformWorldToHClip(o.pos);
  o.normal=TransformObjectToWorldNormal(v.normal);o.uv=v.uv;
  o.fog=ComputeFogFactor(o.clip.z);return o;
 }
 half4 frag(Var i):SV_Target{
  UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
  float3 N=normalize(i.normal);
  float3 land=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
  float ao=SAMPLE_TEXTURE2D(_Shade,sampler_Shade,i.uv).r;
  float2 p=i.pos.xz+i.pos.y*float2(.31,.79);
  float fine=SAMPLE_TEXTURE2D(_Detail,sampler_Detail,p*.047).g;
  float coarse=SAMPLE_TEXTURE2D(_Detail,sampler_Detail,p*.0048).g;
  float detail=clamp(1+(fine-.052)*6+(coarse-.052)*7,.58,1.43);
  float3 base=lerp(float3(.12,.104,.087),land*float3(.67,.80,.67),smoothstep(.40,.84,N.y));
  Light key=GetMainLight();
  half shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.pos));
  float3 light=float3(.48,.56,.63)+key.color*(saturate(dot(N,key.direction))*.72+.08)*shade;
  return half4(MixFog(base*light*detail*ao,i.fog),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}
