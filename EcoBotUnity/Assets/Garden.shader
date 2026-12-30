Shader "EcoBot/Garden" {
Properties {
 _Glossiness("Gloss",Range(0,1))=0.1
 _Reverse("Imported normals",Float)=0
 _Surface("Surface type",Float)=0
}
SubShader {
 Tags { "RenderType"="Opaque" }
 Cull Off
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
 #pragma target 3.0
 #include "UnityCG.cginc"
 struct Input {float4 color:COLOR;float3 worldPos;};
 half _Glossiness, _Surface, _Reverse;
 float4 _BotGround;

 float hash21(float2 p){
    float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
 }
 float noise2d(float2 p){
    float2 i=floor(p),f=frac(p);
    f=f*f*(3-2*f);
    return lerp(lerp(hash21(i),hash21(i+float2(1,0)),f.x),
                lerp(hash21(i+float2(0,1)),hash21(i+1),f.x),f.y);
 }
 void vert(inout appdata_full v){
    if(_Reverse>.5)v.normal=-v.normal;
    if(_Surface==3 || _Surface==5){
        float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
        float t=_Time.y;
        float wind=sin(dot(p.xz,float2(.56,.31))+t*1.58)+.36*sin(p.z*2.5+t*3.4+p.y);
        float bend=_Surface==3?smoothstep(1.6,7.3,p.y)*.115:saturate(p.y*5)*.041;
        v.vertex.xyz+=mul((float3x3)unity_WorldToObject,float3(1,0,.39))*wind*bend;
    }
 }
 void surf(Input i,inout SurfaceOutputStandard o){
    float2 p=i.worldPos.xz;
    half3 c=i.color.rgb;
    float dist=distance(_WorldSpaceCameraPos,i.worldPos);
    half detail=1-smoothstep(10,34,dist);
    o.Smoothness=_Glossiness;
    o.Metallic=_Glossiness*.13;
    if(_Glossiness>.8){
        float t=_Time.y;
        float2 uv=float2(p.x*.8,p.y*2.1);
        float2 slope=float2(noise2d(uv+float2(t*.51,t*.19)),noise2d(uv*1.83-float2(t*.62,t*.27)))-.5;
        slope+=.22*sin(p.yx*float2(13,6)+t*float2(2.3,-1.4)+slope.yx*3);
        float3 N=normalize(float3(.22*slope.x,1,.21*slope.y));
        float3 V=normalize(_WorldSpaceCameraPos-i.worldPos);
        float3 R=reflect(-V,N);
        half rim=pow(1-saturate(dot(V,N)),3);
        half3 sky=lerp(half3(.51,.72,.79),half3(.12,.38,.66),saturate(R.y));
        half sun=pow(saturate(dot(R,normalize(_WorldSpaceLightPos0.xyz))),180);
        c=lerp(half3(.012,.137,.15),half3(.037,.31,.31),.5+slope.x*.55);
        o.Emission=sky*(.055+.51*rim)+sun*half3(1,.85,.58)*1.3;
        o.Smoothness=.66;
        o.Metallic=.08;
    }else if(_Surface==1 && c.g>c.r){
        float patchiness=noise2d(p*.43)*.65+noise2d(p*2.14)*.35;
        c=lerp(half3(.052,.158,.037),half3(.295,.50,.09),patchiness);
        c*=1+detail*.31*(noise2d(p*49)-.5);
    }else if(_Surface==2){
        float2 uv=p*float2(1.7,3.4);
        uv.x+=.5*floor(uv.y);
        float2 edge=abs(frac(uv)-.5);
        float seam=.5-max(edge.x,edge.y);
        float aa=max(.003,fwidth(seam)*.65);
        float tile=smoothstep(.022-aa,.022+aa,seam);
        c*=lerp(.94,(.84+.19*hash21(floor(uv)))*lerp(.48,1,tile),detail);
        c*=.72+.09*noise2d(p*14);
    }else if(_Surface==3){
        c*=lerp(half3(.51,.65,.55),half3(1.19,1.08,.85),smoothstep(1.4,7,i.worldPos.y));
        c*=.91+.18*noise2d(p*1.7+i.worldPos.y);
        o.Smoothness=.16;
    }else if(_Surface==4){
        c*=.83+.24*noise2d(float2(p.x*14+p.y*3,p.y*2+i.worldPos.y));
    }
    if(_Surface==1 || _Surface==2 || _Surface==4){
        float2 delta=p-_BotGround.xz;
        c*=1-.39*exp(-dot(delta,delta)*3.4);
    }
    if(_Glossiness>.55 && _Glossiness<.8)c*=.86;
    o.Albedo=c;
 }
 ENDCG
}
Fallback "Diffuse"
}
