Shader "Southpoint/R7Glass" {
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A{float4 v:POSITION;float3 n:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct B{float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
 B vert(A a){
 UNITY_SETUP_INSTANCE_ID(a);B b;UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(b);
 b.w=TransformObjectToWorld(a.v.xyz);b.p=TransformWorldToHClip(b.w);b.n=TransformObjectToWorldNormal(a.n);return b;
 }
 half4 frag(B b):SV_Target{
 UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(b);
 float3 eye=GetWorldSpaceNormalizeViewDir(b.w);float3 n=normalize(b.n);
 float3 refl=reflect(-eye,n);
 float3 tint=lerp(float3(.025,.07,.09),float3(.24,.39,.48),saturate(refl.y));
 float r=pow(1-abs(dot(n,eye)),3);
 return half4(tint,.18+r*.53);
 }
 ENDHLSL
 }
 }
}
