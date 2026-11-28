Shader "D122/BallFace" {
Properties { _BaseMap("Illustration",2D)="white" {} }
SubShader { Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"} Pass { Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;};
struct V{float4 pos:SV_POSITION;float3 normal:TEXCOORD0;float2 uv:TEXCOORD1;};
V vert(A i){V o;o.pos=TransformObjectToHClip(i.positionOS.xyz);o.normal=i.normalOS;o.uv=i.uv;return o;}
half4 frag(V i):SV_Target {
 half3 c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
 float2 p=(i.uv-.5)*2;float r=length(p);
 float shade=.94+.15*dot(normalize(i.normal),normalize(float3(-.7,1,.6)))-.15*pow(saturate(r),3);
 float gloss=exp(-dot((p-float2(-.28,.42))*float2(3.5,6),(p-float2(-.28,.42))*float2(3.5,6)))*.34;
 float rim=pow(saturate(1-abs(r-.89)*22),2)*saturate(p.y*.6-p.x*.4)*.10;
 return half4(c*shade+half3(1,.94,.78)*(gloss+rim),1);
}
ENDHLSL
} } }
