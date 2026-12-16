Shader "Southpoint/Shower" {
 SubShader {
 Tags {"Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float _Clock,_Density;
 float4 _Velocity;
 struct A{float4 p:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct B{float4 p:SV_POSITION;float3 uv:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
 B vert(A a){
   UNITY_SETUP_INSTANCE_ID(a);B b;UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(b);
   float3 eye=unity_ObjectToWorld._m03_m13_m23;
   float3 cell=float3(26,13,26);
   float3 drift=float3(3,-17-a.p.x*6,1);
   float3 diff=(frac(a.p.xyz+(drift*_Clock-eye)/cell)-.5)*cell;
   float3 streak=drift-_Velocity.xyz;
   float3 edge=normalize(cross(streak,diff)+.0001);
   float3 w=eye+diff+streak*(a.uv.y-.5)*.019+edge*(a.uv.x-.5)*.018;
   float dist=length(diff);
   b.p=TransformWorldToHClip(w);
   b.uv=float3(a.uv,smoothstep(1.6,3,dist)*(1-smoothstep(9,13,dist))*_Density);
   return b;
 }
 half4 frag(B b):SV_Target{
   float2 shape=1-abs(2*b.uv.xy-1);
   return half4(.77,.88,1,.57*b.uv.z*shape.x*shape.y);
 }
 ENDHLSL
 }
 }
}
