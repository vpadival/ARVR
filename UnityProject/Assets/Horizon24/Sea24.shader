Shader "Southpoint/Sea24" {
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Pass {
 Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.5
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float4 _SunVector,_SeaMist;float _Cloud;
 struct App {float4 vertex:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Var {float4 clip:SV_POSITION;float3 pos:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
 Var vert(App v){
  UNITY_SETUP_INSTANCE_ID(v);Var o;UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
  o.pos=TransformObjectToWorld(v.vertex.xyz);o.clip=TransformWorldToHClip(o.pos);return o;
 }
 half4 frag(Var i):SV_Target{
  UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
  float3 view=GetWorldSpaceNormalizeViewDir(i.pos);
  float2 q=i.pos.xz;
  float t=_Time.y;
  float wave=sin(dot(q,float2(.53,.31))+t*1.2+sin(q.y*.18))*.45+sin(dot(q,float2(-.26,.99))-t*.68)*.3+sin(dot(q,float2(.29,1.75))+t*.96)*.25;
  float3 sun=_SunVector.xyz;
  float3 n=normalize(float3(wave*.085,1,.04*sin(q.x*.43+q.y*.81+t)));
  float glint=pow(saturate(dot(reflect(-view,n),sun)),180);
  float facing=saturate(view.y);
  float3 c=lerp(float3(.32,.46,.53),float3(.016,.205,.229),saturate(facing*3.25));
  c+=lerp(float3(.95,.53,.21),float3(1,.97,.88),saturate(sun.y*2-.45))*(1-_Cloud)*glint*(1.1+wave*.8)+wave*.027;
  return half4(lerp(c*(1-_Cloud*.44),_SeaMist.rgb,.88*exp(-facing*8)),1);
 }
 ENDHLSL
 }
}
}
