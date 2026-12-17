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
    half3 col=lerp(half3(.122,.327,.278),half3(.012,.115,.157),saturate(depth*.84+a.b*.27));
    col+=half3(.043,.078,.073)*(b.b-.42)+half3(.10,.17,.22)*reflection;
    half rock=tex2D(_Contact,i.w.xz*(6./256.)+.5+normal*.002).r;
    half shoal=1-smoothstep(.012,.19,depth);
    half wave=smoothstep(.38,.72,b.b+.13*normal.x);
    half foam=shoal*.16*wave+rock*(.24+.64*wave);
    float2 drift=p*float2(1.48,2.52)+float2(.036*sin(p.y),t*1.07);
    half fleck=tex2D(_Wave,drift+normal*.093).b;
    half thread=1-smoothstep(.017,.079,abs(fleck-.54));
    foam*=.22+1.14*thread;
    foam*=smoothstep(.21,.72,b.b+normal.g*.38);
    half2 fine=tex2D(_Wave,p*float2(.85,1.96)+float2(t*.15,t*1.4)).rg;
    half glint=smoothstep(.66,.88,fine.y+normal.x*.4);
    col+=glint*half3(.29,.41,.47)*(1-fall);
    float lane=p.x+.19*(a.b-.5)+.055*sin(p.y*1.58+p.x*4+t*3);
    float streams=tex2D(_Wave,float2(lane*.165,.18)).b;
    float rate=t*1.6;
    half3 veil=tex2D(_Wave,float2(lane*.53,p.y*.057+rate)).rgb;
    half3 jet=tex2D(_Wave,float2(lane*1.05,p.y*.09+rate*1.43)).rgb;
    half strength=smoothstep(.25,.79,streams*.70+veil.b*.40+jet.g*.30-.14);
    half fallTone=smoothstep(.22,.80,.55*veil.b+.45*jet.g);
    col=lerp(col,half3(.060,.235,.280),fall*.76);
    col=lerp(col,half3(.15,.41,.43),fall*.22*fallTone);
    foam+=fall*(.012+.16*strength+.035*fallTone+.04*(jet.b-.5));
    foam+=fall*.13*smoothstep(.66,.88,jet.r+.4*(veil.b-.5));
    float ribbons=tex2D(_Wave,float2(lane*.64+t*.015,p.y*.019+rate*.19)).b;
    float chute=smoothstep(.34,.62,.75*ribbons+.25*jet.b);
    foam+=fall*chute*(.34+.42*thread);
    col*=lerp(1,.42,fall*(1-chute));
    // Turbulent foam and broken ripples at the plunge.
    float dist=length(float2(p.x*.68,i.w.z-7.40));
    foam+=i.data.b*(.28+.68*smoothstep(.30,.78,.55*veil.b+.45*jet.g));
    float ring=frac(dist*.88-t*1.6+.15*(a.b-.5));
    float ripple=smoothstep(0,.18,1-abs(ring-.5)*2);
    foam+=.16*thread*ripple*smoothstep(.25,.65,veil.b)*(1-smoothstep(.9,2.5,dist));
    if(_Detail>1) foam+=.18*smoothstep(.74,.93,jet.r)*fall;
    // Deeper channels between the falling sheets read as blue shadow.
    half fallVeil=fall*smoothstep(.30,.82,veil.b);
    col*=lerp(1.0,.62,fallVeil*.68);
    // Preserve narrow shaded channels even where shore and spray masks overlap.
    half channel=smoothstep(.15,.83,chute*.52+strength*.23+.32*sin(13*lane+3*streams+veil.g));
    foam=lerp(foam,.035+.68*channel+.10*fallTone,fall*(1-i.data.b));
    half opacity=saturate(.05+.82*smoothstep(.18,1.08,depth)+foam*.47+fall*.08);
    opacity=max(opacity,fall*.94);
    if(i.data.a<.5)
    {
        opacity=fall*smoothstep(.38,.82,jet.b+.20*veil.g)*.15;
        foam=.52;
    }
    return half4(lerp(col,half3(.76,.90,.93),saturate(foam)),opacity);
 }
 ENDHLSL
 }
 }
}
