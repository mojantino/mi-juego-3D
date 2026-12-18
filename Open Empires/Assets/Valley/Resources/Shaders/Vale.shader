Shader "Vale/Surface"
{
 Properties { _RiverProfile("River profile",Vector)=(0,0,0,0) _ValeOrigin("Pilot offset",Float)=0 _Quarry("Talus",Float)=0  _MainTex("Grass",2D)="white"{} _Stone("Gravel",2D)="white"{} _Loam("Leaves",2D)="white"{} _NormalTile("Detail",2D)="bump"{} _Shade("Occlusion",2D)="black"{} _Moss("Moss",2D)="gray"{} _RockDetail("Rock detail",2D)="gray"{} _RockNormal("Rock normal",2D)="bump"{} _Cobble("Cobble",2D)="gray"{} _Kind("Kind",Float)=0
 _MapMode("Map mode",Float)=0 _GroundMask("Ground mask",2D)="black"{} _MapSize("Map size",Float)=256 _WaterLevel("Water level",Float)=2.4 _FogActive("Fog active",Float)=0 _FogOfWarTex("Fog of war",2D)="black"{} _Color("Color",Color)=(1,1,1,1) _BaseColor("Base Color",Color)=(1,1,1,1) _FlashColor("Flash Color",Color)=(1,1,1,1) _FlashAmount("Flash Amount",Range(0,1))=0 _Surface("Surface",Float)=0 _Blend("Blend",Float)=0 _SrcBlend("SrcBlend",Float)=1 _DstBlend("DstBlend",Float)=0 _ZWrite("ZWrite",Float)=1 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Cull Off
 Blend [_SrcBlend] [_DstBlend]
 ZWrite [_ZWrite]
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 sampler2D _MainTex,_Stone,_Loam,_NormalTile,_Shade,_Moss,_RockDetail,_RockNormal,_Cobble;
 sampler2D _GroundMask,_FogOfWarTex;
 float _ReferenceSampling;
 half4 _ValleyAmbientSky,_ValleyAmbientGround;
 float4 _FogOfWarParams,_AerialFogColor,_AerialFogParams;
 float2 _CameraFocusXZ;
 float4 _CameraFogDir,_CloudParams,_CloudParams2,_CloudDirection;
 CBUFFER_START(UnityPerMaterial)
 float4 _RiverProfile;
 float _ValeOrigin,_Kind,_Quarry,_MapMode,_MapSize,_WaterLevel,_FogActive;
 float4 _Color,_BaseColor,_FlashColor;
 float _FlashAmount,_Surface,_Blend,_SrcBlend,_DstBlend,_ZWrite;
 CBUFFER_END
 float valleyHash(float2 p)
 {
     float3 p3=frac(float3(p.xyx)*.1031);
     p3+=dot(p3,p3.yzx+33.33);
     return frac((p3.x+p3.y)*p3.z);
 }
 float valleyNoise(float2 uv)
 {
     float2 i=floor(uv),f=frac(uv);
     f=f*f*(3.0-2.0*f);
     return lerp(lerp(valleyHash(i),valleyHash(i+float2(1,0)),f.x),
        lerp(valleyHash(i+float2(0,1)),valleyHash(i+float2(1,1)),f.x),f.y);
 }
 float valleyClouds(float2 p)
 {
     return valleyNoise(p)*.5+valleyNoise(p*2.03)*.25+valleyNoise(p*4.01)*.125+valleyNoise(p*8.05)*.0625;
 }
 half valleyCloudShadow(float2 worldXZ)
 {
     float2 wind=_CloudDirection.xy*_Time.y*_CloudParams.y*_CloudParams.x;
     float2 uv=worldXZ*_CloudParams.x+wind;
     float n=valleyClouds(uv);
     float coverage=_CloudParams.w;
     float softness=max(_CloudParams2.x,.01);
     float cloud=1.0-smoothstep(coverage-softness,coverage+softness,n);
     return 1.0-cloud*_CloudParams.z;
 }
 struct V {float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; half4 c:COLOR;};
 struct Attributes {float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;half4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
 V vert(Attributes input)
 {
    UNITY_SETUP_INSTANCE_ID(input);
    V o;
    float4 p=input.p;float3 n=input.n;float2 uv=input.uv;half4 c=input.c;
    o.world=TransformObjectToWorld(p.xyz);
    if(_Kind==4 && _Quarry>.5)
    {
        float3 w=o.world-float3(_ValeOrigin,0,_ValeOrigin);
        float gain=saturate(w.y*.65);
        o.world.x+=gain*(.145*sin(w.z*3+w.y*1.7)+.073*sin(w.x*5+w.y*3));
        o.world.z+=gain*(.13*sin(w.x*2.7+w.y)+.08*cos(w.x*5-w.y*2));
        o.world.y+=gain*.12*sin(w.x*3.1+w.z*2);
    }
    // Leaves, needles and blades anchor at the base and float at the tip.
    if(_Kind==2||_Kind==5||_Kind==7)
    {
        float phase=_Time.y*1.45+o.world.x*.71+o.world.z*.93;
        float amount=uv.y*uv.y;
        o.world.x+=(sin(phase)*.032+sin(phase*1.73+uv.x*4.1)*.008)*amount;
        o.world.z+=cos(phase*.81+uv.x*2.7)*.020*amount;
    }
    o.pos=TransformWorldToHClip(o.world);
    o.uv=uv;o.c=c;o.n=TransformObjectToWorldNormal(n);
    return o;
 }
 half4 frag(V i):SV_Target
 {
    half3 n=normalize(i.n);
    half4 tex=half4(1,1,1,1);
    if(_Kind!=0&&_Kind!=4) tex=tex2D(_MainTex,i.uv);
    half3 base=tex.rgb*i.c.rgb;
    half4 groundColor=i.c;
    if(_MapMode>.5&&_Kind==0) groundColor=tex2D(_GroundMask,i.world.xz/_MapSize);

    half gloss=0;
    if(_Kind==0)
    {
        float2 p=_MapMode>.5?i.world.xz:i.uv;
        half4 bumpDetail=tex2D(_NormalTile,p*.31);
        half2 bump=bumpDetail.rg-.5;
        half clump=bumpDetail.b;
        half3 grass=tex2D(_MainTex,p*.27).rgb;
        half3 dirt=tex2D(_Stone,p*.34).rgb;
        half3 leaf=tex2D(_Loam,p*.28).rgb;
        half macro=tex2D(_NormalTile,p*.057+float2(.13,.27)).b;
        half micro=tex2D(_NormalTile,p*.79).b;
        half3 grassTint=lerp(half3(.46,.61,.41),half3(1.05,.95,.66),saturate(macro*1.15+.15*micro-.05));
        grassTint=lerp(grassTint,half3(1.06,.99,.70),saturate((macro-.55)*1.7)*(1-saturate(groundColor.g*.6))*.45);
        grassTint*=.86+.28*clump;
        grass*=grassTint;
        base=grass;
        base=lerp(base,leaf*.62,saturate(groundColor.g*.60));

        half3 moss=tex2D(_Moss,p*.43+float2(.07,.19)).rgb;
        half mossField=saturate(macro*.70+clump*.45-.24);
        half mossBase=saturate(groundColor.g*.42+smoothstep(.30,.9,groundColor.b)*.25+.04);
        base=lerp(base,moss*half3(.82,.92,.80),smoothstep(.12,.55,mossField)*mossBase*.60);

        half4 cobble=tex2D(_Cobble,p*.31+bump*.05+float2(macro*.21,clump*.082));
        half3 trail=dirt*half3(1.18,1.02,.80);
        half joint=1-smoothstep(.15,.55,cobble.a);
        half3 pavers=cobble.rgb*half3(.92,.90,.84);
        pavers=lerp(pavers,dirt*.52,joint*.50);
        half wear=smoothstep(.24,.74,.56*micro+.44*clump);
        half fracture=1-smoothstep(.006,.026,abs(frac(p.x*.8-p.y*.57+micro*.28)-.5));
        pavers*=.82+.31*micro-.32*fracture+.29*clamp(ddx(cobble.a)+ddy(cobble.a),-.6,.6);
        pavers=lerp(pavers,grass*.68,joint*wear*.78);
        trail*=lerp(.67,1.15,wear);
        half3 path=lerp(trail,pavers,saturate(groundColor.a*1.22-.31*wear));
        base=lerp(base,path,smoothstep(.045,.94,groundColor.r+(micro-.5)*.24));

        base=lerp(base,lerp(dirt*half3(1.48,1.26,.9),dirt*.45,smoothstep(.35,.9,groundColor.b)),groundColor.b);
        half3 rockFace=dirt*half3(.70,.78,.84)*(.72+.35*macro);
        base=lerp(base,rockFace,smoothstep(.19,.62,1-n.y));

        if(_Quarry>.5)
        {
            half4 turf=tex2D(_Moss,p*.51+bump*.062);
            half4 shale=tex2D(_RockDetail,p*.88);
            half grains=smoothstep(.35,.68,turf.g+.23*(micro-.5));
            half moist=smoothstep(.39,.92,groundColor.b+.46*(macro-.5)+.22*(turf.b-.5));
            half soil=smoothstep(.32,.68,groundColor.r)*(1-groundColor.a);
            half3 gravel=lerp(dirt*.78,shale.rgb*.96,grains);
            base=lerp(base,gravel,.44*soil);
            base=lerp(base,dirt*half3(1.48,1.31,1.06)*(.75+.46*grains),smoothstep(.21,.72,groundColor.b));
            base=lerp(base,lerp(dirt*.42,shale.rgb*.72,grains*.61),moist);
            base*=.69+.38*turf.r+.28*turf.g;
            base*=lerp(half3(.84,.91,.72),half3(1.13,1.02,.87),smoothstep(.27,.75,turf.b));
            gloss=.06*moist;
            bump+=.52*(turf.ga-.5);
        }
        n=normalize(n+half3(bump.x,0,bump.y)*.52);
        half contact=_MapMode>.5?tex2D(_Shade,i.world.xz/_MapSize).r:tex2D(_Shade,i.uv/64+.5).r;
        base=lerp(base,leaf*.49,contact*.38*groundColor.g);
        base*=(1-.61*contact)*(1-.22*smoothstep(.24,.83,groundColor.g));
    }
    else if(_Kind==4 && _Quarry>.5)
    {
        float3 w=i.world-float3(_ValeOrigin,0,_ValeOrigin);
        half3 weights=pow(abs(n),4);
        weights/=max(.001,weights.x+weights.y+weights.z);
        float tilt=.13*sin(w.x*1.4+w.z*1.6)+.041*sin(w.x*4.8+w.y*3);
        float2 xy=float2(w.x,w.y+w.x*.092+tilt)*.39;
        float2 zy=float2(w.z,w.y+w.z*.072)*.39;
        float2 xz=w.xz*.39;
        half4 sand=tex2D(_RockDetail,xy)*weights.z+tex2D(_RockDetail,zy)*weights.x+tex2D(_RockDetail,xz)*weights.y;
        half4 a=tex2D(_RockNormal,xy),b=tex2D(_RockNormal,zy),c=tex2D(_RockNormal,xz);
        half4 map=a*weights.z+b*weights.x+c*weights.y;
        half3 slope=half3(a.r-.5,a.g-.5,0)*weights.z+half3(0,b.g-.5,b.r-.5)*weights.x+half3(c.r-.5,0,c.g-.5)*weights.y;
        half4 l=tex2D(_Moss,(xy+zy*.51+xz*.62)*1.32);
        half shade=1-saturate(dot(n,half3(-.48,.67,-.56)));
        half water;
        if(_MapMode>.5)
        {
            half wetNoise=tex2D(_Moss,w.xz*.23).g;
            water=(1-smoothstep(_WaterLevel,_WaterLevel+2.7,w.y))*(.55+.45*wetNoise);
        }
        else
        {
            half stream=abs(w.x-8.4-1.64*sin(.35*w.z)-.92*sin(.63*w.z+.3)-_RiverProfile.x*(.55+.72*sin(w.z*.175+_RiverProfile.y)));
            water=(1-smoothstep(1.6,4.5,stream))*(1-smoothstep(-.3,1.35,w.y));
        }
        half wet=saturate(water*.76+map.a*.31+shade*.22);
        half cavity=1-sand.a;
        half habitat=saturate(n.y)*.58+wet*.31+cavity*.68+shade*.13+map.a*.46;
        half moss=smoothstep(.722,.83,habitat+(l.r-.5)*1.66+(l.g-.5)*.49);
        half3 green=lerp(half3(.039,.061,.012),half3(.255,.31,.033),smoothstep(.26,.76,l.g*.72+l.b*.28));
        half3 block=sand.rgb*lerp(half3(.66,.68,.78),half3(1.08,.96,.78),map.a);
        half strata=.57+.18*sin(.68*w.x+1.6*w.z)+.18*(map.a-.5);
        half footing=smoothstep(.04,1.2,w.y);
        half fault=1-smoothstep(.012,.036,abs(frac(w.x*.36+w.z*.26-w.y*.08+.18*l.b+.05*l.r)-.5));
        half ao=clamp(.76+.24*footing-.28*fault-.61*cavity,.38,1);
        base=lerp(block*strata*(1-.27*wet),green*(.38+1.07*l.a),moss)*sand.a*ao;
        base*=.77+.23*smoothstep(.07,.82,frac(w.y*.79+w.x*.12+tilt*.61+map.a*.27));
        base=lerp(base,sand.rgb*.76,smoothstep(.04,.55,-w.y)*.86);
        n=normalize(n+slope*.81+moss*half3(l.a-.5,0,l.g-.5));
        half rough=lerp(map.b*(1-.6*wet),.94,moss);
        gloss=.29*(1-rough)*(1-rough);
    }
    else if(_Kind==4)
    {
        float3 w=i.world-float3(_ValeOrigin,0,_ValeOrigin);
        half up=saturate(n.y);
        float2 wall=float2(w.x*.72+w.z*.69,w.y+.16*w.x-.08*w.z);
        float2 top=w.xz;
        float2 uv=wall;
        half topWeight=smoothstep(.48,.83,up);
        half4 rd=lerp(tex2D(_RockDetail,wall*.52),tex2D(_RockDetail,top*.52),topWeight);
        half3 grainTex=tex2D(_NormalTile,wall*.37).rgb;
        half3 gravel=tex2D(_MainTex,wall*.45).rgb;
        half3 mossField=tex2D(_Moss,(top+wall*.37)*.48).rgb;

        half tone=saturate(.18+.34*rd.g+.22*gravel.g+.18*grainTex.b);
        half3 granite=lerp(half3(.045,.036,.030),half3(.245,.215,.194),tone);
        granite*=lerp(half3(.56,.54,.51),half3(1.08,1.00,.90),saturate(rd.r*1.30));

        // Sedimentary beds with thickness that changes across the face, plus
        // two crossing fracture sets. The changing bed thickness breaks the
        // horizontal stripes that previously read as stacked discs.
        float bed=w.y*(.95+.30*rd.g+.18*sin(w.x*.47+w.z*.39))
            +.30*sin(w.x*.61+w.z*.73+rd.g*2.7)+.18*sin(w.z*1.9+w.x*.27)
            +.34*(rd.b-.5)+.16*grainTex.b;
        half seam=1-smoothstep(.0,.052,abs(frac(bed)-.5));
        half bedColor=smoothstep(.12,.88,frac(bed+.37));
        float jf=w.x*.47+w.z*.39+.13*sin(w.y*1.4+rd.g*3.1)+.08*grainTex.r;
        half joint=1-smoothstep(.0,.034,abs(frac(jf)-.5));
        float jf2=w.x*.28-w.z*.35+.10*sin(w.y*2.1+rd.b*2.4)+.06*grainTex.g;
        half joint2=1-smoothstep(.0,.030,abs(frac(jf2)-.5));
        half wallMask=1-up*.65;
        half crevice=saturate((seam*.38+joint*.85+joint2*.55)*wallMask+(1-rd.a)*.42);

        granite*=lerp(half3(.84,.84,.84),half3(1.10,1.02,.90),bedColor);
        granite*=(1-.57*crevice)*(.86+.26*grainTex.b);
        granite*=lerp(.80,1.14,saturate(rd.a*1.1));

        half patch=.5+.5*sin(w.x*.43+w.z*.27+1.3*sin(w.x*.17+w.z*.21));
        half patch2=.5+.5*sin(w.x*1.17-w.z*.93+2.0*sin(w.x*.31+w.z*.43));
        half mossUp=smoothstep(.55,.89,up*.81+patch*.38+(rd.g-.5)*.20+patch2*.18-.08);
        half mossJoint=crevice*smoothstep(.30,.72,patch2*.77+patch*.31);
        half sideMoss=saturate((joint*1.10+joint2*.75+seam*.30)*mossJoint);
        half mossAmount=saturate(mossUp+.55*sideMoss+.30*mossJoint);
        mossAmount*=.80+.35*smoothstep(.20,.80,mossField.g);
        half3 mossCol=mossField*lerp(half3(.62,.80,.58),half3(.95,.95,.74),patch);
        granite=lerp(granite,mossCol,saturate(mossAmount*.82));

        half2 micro=grainTex.rg-.5;
        half2 rn=lerp(tex2D(_RockNormal,wall*.69).rg,tex2D(_RockNormal,top*.69).rg,topWeight)*2-1;
        half topBlend=smoothstep(.55,.90,up);
        half3 tangentU=normalize(lerp(half3(.72,0,.69),half3(1,0,0),topBlend));
        half3 tangentV=normalize(lerp(half3(0,1,0),half3(0,0,1),topBlend));
        n=normalize(n+tangentU*rn.x*.76+tangentV*rn.y*.76+half3(micro.x*.38,-crevice*.20,micro.y*.38));
        half roughness=saturate(.64+.24*rd.a+.22*mossAmount);
        half sheen=pow(saturate(dot(n,half3(-.25,.84,-.48))),10)*(1-roughness);
        base=granite+.072*sheen;
    }
    else if(_Kind==6)
    {
        half3 bark=tex2D(_MainTex,i.uv).rgb*i.c.rgb;
        half2 grain=tex2D(_NormalTile,i.uv*float2(1.30,.23)+float2(.11,.37)).rg-.5;
        n=normalize(n+half3(grain.x,0,grain.y)*.32);
        half groove=tex2D(_NormalTile,i.uv*float2(5.2,.53)).b;
        base=bark*(.67+.4*tex.g+.39*groove);
        base*=lerp(half3(.57,.48,.42),half3(1.14,1.06,.94),smoothstep(.18,.69,groove));
        base=lerp(base,half3(.083,.108,.021),saturate(n.y)*smoothstep(.47,.67,groove)*.82);
    }
    else if(_Kind==8)
    {
        // Ore / berry material: vertex-coloured, opaque, with a soft mineral sheen.
        gloss=.34;
    }
    else if(_Kind>=2)
    {
        if(_Kind==7) clip(tex.a-.175);
        if(_Kind==2) clip(tex.a-.43);
        else if(_Kind==3)
        {
            if(_ReferenceSampling<.5)
            {
                tex=tex2Dbias(_MainTex,float4(i.uv,0,-.52));
                tex.rgb*=half3(1.29,1.22,1.12);
            }
            clip(tex.a-.69);
        }
        base=tex.rgb*i.c.rgb;
    }

    base*=_BaseColor.rgb;
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    if(_Kind==2||_Kind==5||_Kind==7) n=normalize(half3(n.x*.50,1,n.z*.50));
    else if(_Kind==3) n=half3(0,1,0);
    half cloudShadow=_MapMode>.5?valleyCloudShadow(i.world.xz):1.0;
    half lit=saturate(dot(n,sun.direction))*sun.shadowAttenuation;
    half3 ambient=lerp(_ValleyAmbientGround.rgb,_ValleyAmbientSky.rgb,saturate(n.y*.5+.5));
    half3 result=base*(ambient+sun.color*lit*cloudShadow);
    if(gloss>0) result+=gloss*sun.color*lit*cloudShadow*pow(saturate(dot(n,normalize(sun.direction+GetWorldSpaceNormalizeViewDir(i.world)))),18);
    result=lerp(result,_FlashColor.rgb,saturate(_FlashAmount));
    if(_MapMode>.5)
    {
        float2 deltaXZ=i.world.xz-_CameraFocusXZ;
        float dirDist=dot(deltaXZ,_CameraFogDir.xy);
        float radialDist=length(deltaXZ);
        float dist=max(dirDist,radialDist*_AerialFogParams.w);
        float aerialFog=saturate((dist-_AerialFogParams.x)*_AerialFogParams.y)*_AerialFogParams.z;
        result=lerp(result,_AerialFogColor.rgb,aerialFog);
        if(_FogActive>.5)
        {
            float2 fogUV=i.world.xz/_FogOfWarParams.xy;
            half fogAlpha=tex2D(_FogOfWarTex,fogUV).a;
            if(_Kind!=0) clip(.95-fogAlpha);
            result=lerp(result,half3(0,0,0),fogAlpha);
        }
    }
    else
    {
        result=lerp(result,half3(.38,.44,.53),.086*smoothstep(6,23,i.world.z-_ValeOrigin));
        if(_FogActive>.5) result*=1-tex2D(_FogOfWarTex,i.world.xz/_FogOfWarParams.xy).a;
    }
    return half4(result,_BaseColor.a);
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
 half4 shadow(V i):SV_Target {if(_Kind==7) clip(tex2D(_MainTex,i.uv).a-.175);if(_Kind==2||_Kind==3) clip(tex2D(_MainTex,i.uv).a-.43); return 0;}
 ENDHLSL
 }
 }
}
