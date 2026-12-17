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
    float t=_Time.y*(.11+.15*saturate(_Detail));
    float depth=i.data.r;
    float fall=i.data.g;
    float2 current=float2(p.x*.31,p.y*.24+t*.54);
    half3 a=tex2D(_Wave,current).rgb;
    half3 b=tex2D(_Wave,p*float2(.42,.51)+float2(t*.11,t*.82)+a.rg*.18).rgb;
    half2 normal=(a.rg+b.gr-1);
    half reflection=smoothstep(.15,.55,normal.y+normal.x*.56);
    half3 col=lerp(half3(.115,.42,.335),half3(.014,.165,.205),saturate(depth*.84+a.b*.27));
    col+=half3(.055,.125,.12)*(b.b-.42)+half3(.12,.22,.26)*reflection;
    half rock=tex2D(_Contact,i.w.xz*(6./256.)+.5+normal*.002).r;
    half foam=(1-smoothstep(.025,.25,depth))*.44+rock*.88;
    foam*=.74*smoothstep(.24,.83,b.b+normal.g*.6);
    half2 fine=tex2D(_Wave,p*float2(.85,1.96)+float2(t*.15,t*1.4)).rg;
    half glint=smoothstep(.72,.91,fine.y+normal.x*.4);
    col+=glint*half3(.22,.34,.38)*(1-fall);
    float lane=p.x+.19*(a.b-.5)+.055*sin(p.y*1.58+p.x*4+t*3);
    float streams=tex2D(_Wave,float2(lane*.165,.18)).b;
    float rate=t*1.6;
    half3 veil=tex2D(_Wave,float2(lane*.53,p.y*.057+rate)).rgb;
    half3 jet=tex2D(_Wave,float2(lane*1.05,p.y*.09+rate*1.43)).rgb;
    half strength=smoothstep(.25,.79,streams*.70+veil.b*.40+jet.g*.30-.14);
    half fallTone=smoothstep(.22,.80,.55*veil.b+.45*jet.g);
    col=lerp(col,half3(.070,.265,.305),fall*.74);
    col=lerp(col,half3(.16,.43,.45),fall*.24*fallTone);
    foam+=fall*(.016+.40*strength+.08*fallTone+.06*(jet.b-.5));
    foam+=fall*.15*smoothstep(.64,.87,jet.r+.4*(veil.b-.5));
    // Turbulent foam and broken ripples at the plunge.
    float dist=length(float2(p.x*.68,i.w.z-7.40));
    foam+=i.data.b*(.16+.52*smoothstep(.30,.78,.55*veil.b+.45*jet.g));
    float ring=frac(dist*.88-t*1.6+.15*(a.b-.5));
    float ripple=smoothstep(0,.18,1-abs(ring-.5)*2);
    foam+=.06*ripple*smoothstep(.25,.65,veil.b)*(1-smoothstep(.9,2.5,dist));
    if(_Detail>1) foam+=.18*smoothstep(.74,.93,jet.r)*fall;
    // Deeper channels between the falling sheets read as blue shadow.
    half fallVeil=fall*smoothstep(.30,.82,veil.b);
    col*=lerp(1.0,.72,fallVeil*.62);
    half opacity=saturate(.18+.60*depth+foam*.55+fall*.08);
    if(i.data.a<.5)
    {
        opacity=fall*smoothstep(.38,.82,jet.b+.20*veil.g)*.42;
        foam=.68;
    }
    return half4(lerp(col,half3(.79,.925,.94),saturate(foam)),opacity);
 }
 ENDHLSL
 }
 }
}
