Shader "CityForge/Experimental/Forest Foliage"
{
 Properties { _BaseMap("Leaves",2D)="white"{} _BaseColor("Tint",Color)=(1,1,1,1) _Cutoff("Cutoff",Range(0,1))=.3 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout"}
  Cull Off
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
  CBUFFER_START(UnityPerMaterial)
  float4 _BaseMap_ST;half4 _BaseColor;float _Cutoff;
  CBUFFER_END
  struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;};
  struct V {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float2 uv:TEXCOORD2;float fog:TEXCOORD3;};
  V vert(A i){V o;o.world=TransformObjectToWorld(i.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(i.normalOS);o.uv=TRANSFORM_TEX(i.uv,_BaseMap);o.fog=ComputeFogFactor(o.positionCS.z);return o;}
  ENDHLSL
  Pass
  {
   Tags {"LightMode"="UniversalForwardOnly"}
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   half4 frag(V i):SV_Target
   {
    half4 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv)*_BaseColor;clip(tex.a-_Cutoff);
    float3 n=normalize(i.normal);Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    half3 ambient=max(SampleSH(float3(0,.8,0)),half3(.12,.15,.10));
    float diffuse=.25+.75*abs(dot(n,sun.direction));
    float transmission=pow(saturate(dot(-sun.direction,GetWorldSpaceNormalizeViewDir(i.world))),3)*.25;
    half3 color=tex.rgb*(ambient+sun.color*(diffuse+transmission)*sun.shadowAttenuation*.68);
    return half4(MixFog(color,i.fog),1);
   }
   ENDHLSL
  }
  Pass
  {
   Tags {"LightMode"="ShadowCaster"} ColorMask 0 ZWrite On
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   half4 frag(V i):SV_Target {clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).a*_BaseColor.a-_Cutoff);return 0;}
   ENDHLSL
  }
  Pass
  {
   Tags {"LightMode"="DepthOnly"} ColorMask R ZWrite On
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   half4 frag(V i):SV_Target {clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).a*_BaseColor.a-_Cutoff);return 0;}
   ENDHLSL
  }
 }
}
