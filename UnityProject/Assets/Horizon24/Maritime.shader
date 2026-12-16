Shader "Southpoint/Maritime" {
 Properties { _Sky("Original",Cube)=""{} }
 SubShader {
 Tags {"Queue"="Background" "RenderType"="Background" "RenderPipeline"="UniversalPipeline" "PreviewType"="Skybox"}
 Cull Off ZWrite Off
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma target 3.5
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURECUBE(_Sky); SAMPLER(sampler_Sky);
 float4 _SunVector, _Horizon, _Zenith;
 float _Cloud, _Clock, _Dusk;
 struct A{float4 p:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct B{float4 p:SV_POSITION;float3 d:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
 B vert(A a){
   UNITY_SETUP_INSTANCE_ID(a);B b;UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(b);
   b.p=TransformObjectToHClip(a.p.xyz);b.d=a.p.xyz;return b;
 }
 float hash(float2 p){
   float3 p3=frac(float3(p.xyx)*.1031);
   p3+=dot(p3,p3.yzx+33.33);
   return frac((p3.x+p3.y)*p3.z);
 }
 float noise(float2 p){
   float2 f=frac(p);float2 i=floor(p);f=f*f*(3-2*f);
   return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
 }
 half4 frag(B i):SV_Target{
   UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
   float3 d=normalize(i.d);
   float up=saturate(d.y);
   float sun=saturate(dot(d,_SunVector.xyz));
   float2 p=d.xz*2.9/(up+.13)+float2(.019,.007)*_Clock;
   float n=.51*noise(p)+.26*noise(p*2.17)+.14*noise(p*4.58)+.07*noise(p*9.34)+.02*noise(p*20);
   float clouds=smoothstep(.53-.33*_Cloud,.70-.25*_Cloud,n)*smoothstep(0,.14,up);
   float3 clear=lerp(_Horizon.rgb,_Zenith.rgb,pow(up,.58));
   clear+=float3(1,.74,.46)*(.48*pow(sun,13)+.63*pow(sun,290)+4*smoothstep(.99989,.99996,sun));
   clear=lerp(clear,float3(1,.945,.9)*(.69+n*.32),clouds);
   if(_Dusk>.5)clear=SAMPLE_TEXTURECUBE(_Sky,sampler_Sky,d).rgb*.93;
   float3 grey=lerp(float3(.47,.56,.63),float3(.074,.113,.169),pow(up,.65));
   grey+=smoothstep(.0,.08,up)*((n-.5)*.29+.075*pow(sun,6));
   return half4(lerp(clear,grey,_Cloud),1);
 }
 ENDHLSL
 }
 }
}
