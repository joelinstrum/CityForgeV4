Shader "CityForge/Experimental/Overcast Morning"
{
 Properties { _SunDirection("Sun direction",Vector)=(.4,.4,.8,0) }
 SubShader
 {
  Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
  Cull Off ZWrite Off
  Pass
  {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 _SunDirection;
   struct V {float4 pos:SV_POSITION;float3 direction:TEXCOORD0;};
   V vert(float4 pos:POSITION){V o;o.pos=TransformObjectToHClip(pos.xyz);o.direction=pos.xyz;return o;}
   half4 frag(V i):SV_Target
   {
    float3 d=normalize(i.direction);float h=saturate(d.y);
    half3 col=lerp(half3(.53,.58,.53),half3(.32,.40,.41),pow(h,.55));
    float angle=1-dot(d,normalize(_SunDirection.xyz));
    col+=half3(1,.91,.73)*(.34*exp(-angle*24)+1.7*exp(-angle*2400));
    return half4(col,1);
   }
   ENDHLSL
  }
 }
}
