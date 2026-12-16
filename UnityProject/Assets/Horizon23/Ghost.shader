Shader "Southpoint/Pace" {
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite On
 Cull Back
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A {float4 v:POSITION;float3 n:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct B {float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
 B vert(A a){
   UNITY_SETUP_INSTANCE_ID(a);B b;UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(b);
   b.w=TransformObjectToWorld(a.v.xyz);b.p=TransformWorldToHClip(b.w);
   b.n=TransformObjectToWorldNormal(a.n);return b;
 }
 half4 frag(B b):SV_Target{
   UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(b);
   float rim=pow(1-saturate(abs(dot(GetWorldSpaceNormalizeViewDir(b.w),normalize(b.n)))),2);
   return half4(lerp(float3(.015,.4,.61),float3(.35,1,1),rim),.30+.48*rim);
 }
 ENDHLSL
 }
 }
}
