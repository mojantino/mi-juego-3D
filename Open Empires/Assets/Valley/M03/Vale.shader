Shader "Vale/Surface"
{
 Properties { _MainTex("Grass",2D)="white"{} _Stone("Gravel",2D)="white"{} _Loam("Leaves",2D)="white"{} _NormalTile("Detail",2D)="bump"{} _Shade("Occlusion",2D)="black"{} _Kind("Kind",Float)=0 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Cull Off
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 sampler2D _MainTex,_Stone,_Loam,_NormalTile,_Shade;
 CBUFFER_START(UnityPerMaterial)
 float _Kind;
 CBUFFER_END
 struct V {float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; half4 c:COLOR;};
 struct Attributes {float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;half4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
 V vert(Attributes input)
 {
    UNITY_SETUP_INSTANCE_ID(input);
    V o;
    float4 p=input.p;float3 n=input.n;float2 uv=input.uv;half4 c=input.c;
    o.world=TransformObjectToWorld(p.xyz);
    if(_Kind==2||_Kind==5) o.world.x+=sin(_Time.y*1.6+o.world.x+o.world.z)*.036*uv.y;
    o.pos=TransformWorldToHClip(o.world);
    o.uv=uv;o.c=c;o.n=TransformObjectToWorldNormal(n);
    return o;
 }
 half4 frag(V i):SV_Target
 {
    half4 tex=tex2D(_MainTex,i.uv);
    half3 base=tex.rgb*i.c.rgb;
    half3 n=normalize(i.n);
    if(_Kind==0)
    {
        float2 p=i.uv;
        half3 grass=tex2D(_MainTex,p*.27).rgb;
        half3 dirt=tex2D(_Stone,p*.34).rgb;
        half3 leaf=tex2D(_Loam,p*.28).rgb;
        half dry=tex2D(_NormalTile,p*.083).b*.82;
        grass*=.79+.41*tex2D(_NormalTile,p*.79).b;
        base=grass*lerp(half3(.42,.89,.54),half3(1.32,1.1,.72),saturate(dry*2));
        base=lerp(base,leaf*.68,i.c.g*.57);
        half3 trail=dirt*half3(1.25,1,.78);
        half2 bump=tex2D(_NormalTile,p*.31).rg-.5;
        float2 grid=p*float2(2.1,3.2)+bump*.19;
        grid.x+=floor(grid.y)*.5;
        half2 q=abs(frac(grid)-.5);
        half stone=1-smoothstep(.35,.52,length(q*q)*2);
        trail=lerp(trail,lerp(dirt*.44,half3(.39,.32,.28)*(.67+dirt.g),stone),i.c.a);
        base=lerp(base,trail,saturate(i.c.r+(bump.x+bump.y)*i.c.r*(1-i.c.r)*2));
        n=normalize(n+half3(bump.x,0,bump.y)*.46);
        base=lerp(base,lerp(dirt*1.55,dirt*.46,smoothstep(.55,1,i.c.b)),i.c.b);
        base=lerp(base,tex2D(_Stone,float2(p.x,i.world.y)*.34).rgb*half3(.61,.74,.85),smoothstep(.19,.62,1-n.y));
    }
    else if(_Kind==4)
    {
        float3 w=i.world;
        float2 wall=float2(w.x*.72+w.z*.69,w.y+.16*w.x-.08*w.z);
        half3 grit=tex2D(_MainTex,wall*.45).rgb;
        half3 grain=tex2D(_NormalTile,wall*.29).rgb;
        float layer=wall.y*1.43+.64*grain.b+.24*sin(w.x*1.5+w.z)+.31*cos(w.z*3.1+w.x);
        float edge=abs(frac(layer)-.5);
        half seam=1-smoothstep(.02,.095,edge);
        half joints=1-smoothstep(.006,.036,abs(frac(w.x*.78+w.z*.54+w.y*.21+.095*grain.r)-.5));
        half3 granite=lerp(half3(.067,.046,.039),half3(.32,.233,.185),saturate(grit.g*.82+grain.b*.56));
        granite*=(1-.28*seam-.42*joints)*(.73+.54*tex2D(_NormalTile,wall*2.7).b);
        half moss=smoothstep(.66,1.04,n.y+.48*(grain.b-.5)+.22*sin(w.x+w.z));
        base=lerp(granite,tex2D(_Loam,w.xz*.58).rgb*half3(.59,.78,.62),moss*.71);
        n=normalize(n+half3(grain.r-.5,-seam*.25,grain.g-.5)*.49);
        half roughness=.56+.38*grain.b;
        base+=.036*pow(saturate(dot(n,normalize(half3(-.4,.85,-.6)))),lerp(24,5,roughness));
    }
    else if(_Kind>=2) clip(tex.a-(_Kind==3?.76:.43));
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    if(_Kind==2||_Kind==5) n=normalize(half3(n.x*.56,1,n.z*.52)); if(_Kind==3) n=half3(0,1,0); half lit=saturate(dot(n,sun.direction))*sun.shadowAttenuation;
    half3 result=base*(half3(.255,.317,.425)+sun.color*lit);
    if(_Kind==0) result*=(1-.24*smoothstep(.24,.83,i.c.g))*(1-tex2D(_Shade,i.uv/64+.5).r);
    return half4(lerp(result,half3(.38,.44,.53),.086*smoothstep(6,23,i.world.z)),1);
 }
 ENDHLSL
 Pass {
 HLSLPROGRAM
 #pragma target 3.5
 #pragma multi_compile_instancing
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 ENDHLSL
 }
 Pass {
 Tags {"LightMode"="ShadowCaster"}
 ColorMask 0
 HLSLPROGRAM
 #pragma target 3.5
 #pragma multi_compile_instancing
 #pragma vertex vert
 #pragma fragment shadow
 half4 shadow(V i):SV_Target {if(_Kind==2||_Kind==3) clip(tex2D(_MainTex,i.uv).a-.43); return 0;}
 ENDHLSL
 }
 }
}


