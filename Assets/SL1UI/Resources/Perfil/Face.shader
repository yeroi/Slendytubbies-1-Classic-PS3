Shader "SL1/Profile Face" {
 Properties { _MainTex("Face",2D)="white"{} _Exposure("Exposure",Float)=1 _Hood("Hood",Color)=(1,1,1,1) }
 SubShader { Tags {"RenderType"="Opaque"} Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _Hood;
 float _Exposure;
 struct vary {float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
 vary vert(appdata_base input){vary o;o.p=mul(UNITY_MATRIX_MVP,input.vertex);o.uv=input.texcoord.xy;return o;}
 float4 frag(vary i):SV_Target{
 float3 col=tex2D(_MainTex,i.uv).rgb;
 float2 d=(frac(i.uv)-float2(.504,.495))*float2(1.0,1.04);
 float mask=smoothstep(.24,.275,length(d));
 float3 warm=col*lerp(float3(1,1,1),_Hood.rgb,0.22);
 float luminance=dot(col,float3(.299,.587,.114));
 float3 fabric=luminance*_Hood.rgb*1.08;
 return float4(lerp(warm,fabric,mask)*_Exposure,1.0);
 }
 ENDCG
 } }
 Fallback "Diffuse"
}

