Shader "TaskForce/Art/Feedback45"
{
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+15" "RenderType"="Transparent"}
  Pass
  {
   Blend SrcAlpha OneMinusSrcAlpha
   Cull Off ZWrite Off ZTest LEqual
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct A{float4 positionOS:POSITION;float4 color:COLOR;}; struct V{float4 positionHCS:SV_POSITION;float4 color:COLOR;};
   V vert(A a){V o;o.positionHCS=TransformObjectToHClip(a.positionOS.xyz);o.color=a.color;return o;}
   half4 frag(V i):SV_Target{return i.color;}
   ENDHLSL
  }
 }
}
