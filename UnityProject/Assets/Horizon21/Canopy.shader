Shader "Southpoint/Canopy" {
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Cull Off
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
 struct App {float4 vertex:POSITION;float3 normal:NORMAL;half4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Var {float4 clip:SV_POSITION;float3 pos:TEXCOORD0;half4 col:COLOR;half fog:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
 Var vert(App v){
  UNITY_SETUP_INSTANCE_ID(v);Var o;UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
  o.pos=TransformObjectToWorld(v.vertex.xyz);o.clip=TransformWorldToHClip(o.pos);
  float3 normal=TransformObjectToWorldNormal(v.normal);
  float3 root=TransformObjectToWorld(float3(0,0,0));
  float tint=frac(dot(root.xz,float2(.719,.247)));
  float3 sun=GetMainLight().direction;
  float n=dot(normal,sun);
  float3 ambient=lerp(float3(.22,.25,.24),float3(.67,.75,.91),saturate(normal.y*.48+.54));
  float diffuse=.06+.87*saturate(n*.75+.25)+.17*saturate(-n);
  o.col.rgb=v.color.rgb*lerp(float3(.42,.65,.58),float3(.82,.89,.68),tint)*(ambient+diffuse*GetMainLight().color);
  o.col.a=1;o.fog=ComputeFogFactor(o.clip.z);return o;
 }
 half4 frag(Var i):SV_Target{
  UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
  half shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.pos));
  return half4(MixFog(i.col.rgb*(.52+.48*shade),i.fog),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}
