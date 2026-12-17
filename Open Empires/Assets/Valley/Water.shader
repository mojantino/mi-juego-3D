Shader "Valley/Water"
{
 Properties { _Detail("Ripples",Float)=1 _Wave("Current",2D)="gray"{} }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 sampler2D _Wave;
 CBUFFER_START(UnityPerMaterial)
 float _Detail;
 CBUFFER_END
 struct V { float4 pos:SV_POSITION;float2 uv:TEXCOORD0; half4 data:COLOR; };
 V vert(float4 p:POSITION,float2 uv:TEXCOORD0,half4 c:COLOR)
 {
    V o;
    p.y+=.029*sin(6*uv.y+3*_Time.y+uv.x)*saturate(_Detail);
    o.pos=TransformObjectToHClip(p.xyz);
    o.uv=uv;o.data=c;return o;
 }
 half4 frag(V i):SV_Target
 {
    float fall=i.data.g;
    float t=_Time.y*.29*saturate(_Detail);
    float2 p=i.uv;
    float2 flow=float2(p.x*(.6+fall*1.9),p.y*(1.1-.86*fall)+t*(1+fall*4));
    half3 a=tex2D(_Wave,flow*.64).rgb;
    half3 b=tex2D(_Wave,p*.49+float2(-t*.22,t*.73)).rgb;
    half ripple=(a.r+b.g-1)*saturate(_Detail);
    half3 col=lerp(half3(.18,.53,.42),half3(.018,.19,.235),i.data.r);
    half glint=smoothstep(.22,.38,ripple);
    half shore=saturate(1-i.data.r*4+ripple*1.6);
    half streak=tex2D(_Wave,float2(p.x*.84,p.y*.058+t*.46)).b;
    half foam=shore+fall*saturate(.49+1.6*(streak-.5)+ripple)+i.data.b*(.84+ripple);
    if(_Detail>1) foam+=.25*smoothstep(.71,.95,tex2D(_Wave,flow*2.7).b);
    col+=half3(.12,.22,.25)*ripple+glint*.49;
    return half4(lerp(col,half3(.79,.95,1),saturate(foam)),saturate(.64+.25*i.data.r+foam*.36));
 }
 ENDHLSL
 }
 }
}
