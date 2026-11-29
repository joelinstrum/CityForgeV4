Shader "CityForge/Experimental/Forest River"
{
 Properties { _ReflectionTex("Forest reflection",2D)="black"{} _HasReflection("Has reflection",Float)=0  _Shallow("Shallow",Color)=(.07,.17,.10,1) _Deep("Deep",Color)=(.018,.07,.055,1) }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }
  Pass
  {
   Tags { "LightMode"="UniversalForward" }
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   struct A {float4 positionOS:POSITION;};
   struct V {float4 positionCS:SV_POSITION; float3 world:TEXCOORD0; float4 screen:TEXCOORD1; float fog:TEXCOORD2;};
   TEXTURE2D(_ReflectionTex);SAMPLER(sampler_ReflectionTex);
   CBUFFER_START(UnityPerMaterial)
   half4 _Shallow,_Deep;
   float _HasReflection;
   CBUFFER_END
   V vert(A i){V o;o.world=TransformObjectToWorld(i.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.screen=ComputeScreenPos(o.positionCS);o.fog=ComputeFogFactor(o.positionCS.z);return o;}
   half4 frag(V i):SV_Target
   {
    float2 uv=i.screen.xy/i.screen.w;
    float raw=SampleSceneDepth(uv);
    float sceneZ=LinearEyeDepth(raw,_ZBufferParams);
    float waterZ=-TransformWorldToView(i.world).z;
    float depth=max(0,sceneZ-waterZ);
    float2 p=i.world.xz;
    float t=_Time.y;
    float wx=sin(p.x*3.2+p.y*.72+t*.7)+.45*sin(p.x*7.6-p.y*1.7-t*.4);
    float wz=cos(p.y*3.4+p.x*.61-t*.65)+.4*cos(p.y*8.5+p.x*2.5+t*.3);
    float3 n=normalize(float3(wx*.025,1,wz*.025));
    float3 v=GetWorldSpaceNormalizeViewDir(i.world);
    Light light=GetMainLight(TransformWorldToShadowCoord(i.world));
    float fres=pow(1-saturate(dot(n,v)),4);
    half3 col=lerp(_Shallow.rgb,_Deep.rgb,1-exp(-depth*.8));
    half3 reflection=lerp(half3(.1,.18,.16),half3(.4,.5,.43),saturate(n.z*.9+.5));
    half3 reflected=SAMPLE_TEXTURE2D(_ReflectionTex,sampler_ReflectionTex,uv+float2(wx,wz)*.0018).rgb;
    reflection=lerp(reflection,reflected,_HasReflection);
    col=lerp(col,reflection,.23+fres*.6);
    float spec=pow(saturate(dot(n,normalize(light.direction+v))),170);
    col+=light.color*spec*light.shadowAttenuation*.9;
    col*=lerp(.68,1,light.shadowAttenuation);
    col=MixFog(col,i.fog);
    return half4(col,saturate(depth*2.4)*.95);
   }
   ENDHLSL
  }
 }
}
