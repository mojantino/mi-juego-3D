Shader "Valley/Air"
{
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 c:COLOR;float2 info:TEXCOORD1;};
 V vert(float4 p:POSITION,float2 uv:TEXCOORD0,float4 c:COLOR)
 {
    V o;
    float k=c.a;
    float size=k==1?.42:k==2?.067:k==3?.075:k==4?.19:k==5?.022:k==6?.095:.34;
    float phase=round((p.x-(uv.x*2-1)*size)*100)*.41;
    float t=_Time.y;
    float u=frac(phase+t*(k==2?1.9:k==3?.25:.63));
    if(k==1||k==4) p.xyz+=float3(u*.57,u*.86,-u*.43);
    if(k==2) p.xyz+=float3(sin(phase)*u*.5,u*(1-u)*2,-u*.58);
    if(k==3) p.xyz+=float3(sin(t+phase)*.7,3*(1-u),.5*u);
    if(k>=5) p.xyz+=float3(sin(t+phase),.22*cos(2*t+phase),sin(phase+t*.73))*(k==5?.3:1);
    if(k==7) p.x+=14*sin(t*.23);
    o.pos=TransformObjectToHClip(p.xyz);
    o.uv=uv*2-1;o.c=c;o.info=float2(k,u);return o;
 }
 half4 frag(V i):SV_Target
 {
    float2 q=i.uv;
    float k=i.info.x;
    float alpha=saturate(1-dot(q,q));
    if(k<=4) alpha*=sin(i.info.y*3.14159);
    if(k==1||k==4) alpha*=.22;
    if(k>=6) alpha=smoothstep(.22,0,abs(q.y-abs(q.x)*sin(_Time.y*(k==7?6:15))*.7))*(1-pow(abs(q.x),4));
    return half4(i.c.rgb,alpha);
 }
 ENDHLSL
 }
 }
}
