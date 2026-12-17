Shader "Vale/Current"
{
 Properties { _Detail("Ripples",Float)=1 _Wave("Flow normals",2D)="gray"{} _Contact("Rock foam",2D)="black"{} }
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
 sampler2D _Wave,_Contact;
 CBUFFER_START(UnityPerMaterial)
 float _Detail;
 CBUFFER_END
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0; half4 data:TEXCOORD1;float3 w:TEXCOORD2;};
 V vert(float4 p:POSITION,float2 uv:TEXCOORD0,half4 c:COLOR)
 {
    V o;
    p.y+=.026*sin(4*uv.y+2*_Time.y+uv.x)*saturate(_Detail);
    o.pos=TransformObjectToHClip(p.xyz);
    o.uv=uv;o.data=c;o.w=p.xyz;return o;
 }
 half4 frag(V i):SV_Target
 {
    float2 p=i.uv;
    float t=_Time.y*(.09+.13*saturate(_Detail));
    float depth=i.data.r;
    float fall=i.data.g;
    float2 current=float2(p.x*.31,p.y*.24+t*.54);
    half3 a=tex2D(_Wave,current).rgb;
    half3 b=tex2D(_Wave,p*float2(.42,.51)+float2(t*.11,t*.82)+a.rg*.18).rgb;
    half2 normal=(a.rg+b.gr-1);
    half reflection=smoothstep(.15,.55,normal.y+normal.x*.56);
    half3 col=lerp(half3(.137,.449,.335),half3(.019,.191,.229),saturate(depth*.83+a.b*.29));
    col+=half3(.064,.14,.12)*(b.b-.42)+half3(.13,.24,.28)*reflection;
    half rock=tex2D(_Contact,i.w.xz*(6./256.)+.5+normal*.002).r;
    half foam=(1-smoothstep(.025,.25,depth))*.44+rock*.88;
    foam*=.74*smoothstep(.24,.83,b.b+normal.g*.6);
    half2 fine=tex2D(_Wave,p*float2(.85,1.96)+float2(t*.15,t*1.4)).rg;
    col+=smoothstep(.72,.91,fine.y+normal.x*.4)*half3(.24,.38,.42)*(1-fall);
    float lane=p.x+.19*(a.b-.5)+.055*sin(p.y*1.58+p.x*4+t*3);
    float streams=tex2D(_Wave,float2(lane*.165,.18)).b;
    float rate=t*1.6;
    float3 veil=tex2D(_Wave,float2(lane*.53,p.y*.057+rate)).rgb;
    float3 jet=tex2D(_Wave,float2(lane*1.05,p.y*.09+rate*1.43)).rgb;
    float strength=smoothstep(.25,.79,streams*.73+veil.b*.41+jet.g*.28-.13);
    col=lerp(col,half3(.155,.41,.42),fall*.78);
    foam+=fall*(.063+.66*strength+.26*(jet.b-.5));
    float2 dist=float2(p.x*.68,i.w.z-7.18);
    float radius=length(dist)+.075*(b.b-.5);
    float ring=frac(radius*.96-t*1.55);
    float impact=smoothstep(0,.19,1-abs(ring-.5)*2);
    foam+=i.data.b*(.27+b.b*.72)+.31*(1-impact)*(1-smoothstep(.45,2.38,radius));
    if(_Detail>1) foam+=.25*smoothstep(.72,.93,jet.r)*fall;
    half opacity=saturate(.19+.62*depth+foam*.55+fall*.15);
    if(i.data.a<.5)
    {
        opacity=fall*smoothstep(.42,.84,jet.b+.21*veil.g)*.62;
        foam=.85;
    }
    return half4(lerp(col,half3(.77,.914,.94),saturate(foam)),opacity);
 }
 ENDHLSL
 }
 }
}
