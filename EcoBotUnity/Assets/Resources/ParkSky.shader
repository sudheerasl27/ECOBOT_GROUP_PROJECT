Shader "EcoBot/ParkSky" {
SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 struct skyData { float4 pos:SV_POSITION; float3 dir:TEXCOORD0; };
 skyData vert(float4 vertex:POSITION){
     skyData o;o.pos=UnityObjectToClipPos(vertex);o.dir=vertex.xyz;return o;
 }
 float hash(float2 p){
     float3 q=frac(p.xyx*float3(.1031,.103,.0973));
     q+=dot(q,q.yzx+33.33);
     return frac((q.x+q.y)*q.z);
 }
 float n(float2 p){
     float2 i=floor(p),f=frac(p);
     f=f*f*(3-2*f);
     return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
 }
 half4 frag(skyData i):SV_Target{
     float3 d=normalize(i.dir);
     float h=saturate(d.y);
     float3 color=lerp(unity_FogColor.rgb,float3(.063,.26,.59),1-exp(-h*3.7));
     float2 uv=d.xz/max(.08,h)*1.6+float2(_Time.y*.017,0);
     float cloud=n(uv)*.54+n(uv*2.13)*.26+n(uv*4.2)*.13+n(uv*9)*.07;
     color=lerp(color,float3(.93,.94,.96),smoothstep(.49,.73,cloud)*smoothstep(.055,.28,h)*.84);
     float sun=saturate(dot(d,normalize(_WorldSpaceLightPos0.xyz)));
     color+=float3(1,.82,.54)*(.42*pow(sun,32)+2*smoothstep(.9996,.9999,sun));
     return half4(color,1);
 }
 ENDCG
 }
}
}
