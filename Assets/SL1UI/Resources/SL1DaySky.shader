Shader "SL1/Day Sky" {
 Properties {
  _FrontTex ("Front", 2D) = "grey" {}
  _BackTex ("Back", 2D) = "grey" {}
  _LeftTex ("Left", 2D) = "grey" {}
  _RightTex ("Right", 2D) = "grey" {}
  _UpTex ("Up", 2D) = "grey" {}
  _DownTex ("Down", 2D) = "grey" {}
 }
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off Fog { Mode Off }
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _FrontTex;
 struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
 Varyings vert(appdata_base input) {
    Varyings v;
    v.pos=mul(UNITY_MATRIX_MVP,input.vertex);
    v.uv=input.texcoord.xy;
    return v;
 }
 half4 frag(Varyings v) : SV_Target {
    half3 rgb=tex2D(_FrontTex,v.uv).rgb;
    return half4(rgb,1.0);
 }
 ENDCG
 }
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _BackTex;
 struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
 Varyings vert(appdata_base input) {
    Varyings v;
    v.pos=mul(UNITY_MATRIX_MVP,input.vertex);
    v.uv=input.texcoord.xy;
    return v;
 }
 half4 frag(Varyings v) : SV_Target {
    half3 rgb=tex2D(_BackTex,v.uv).rgb;
    return half4(rgb,1.0);
 }
 ENDCG
 }
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _LeftTex;
 struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
 Varyings vert(appdata_base input) {
    Varyings v;
    v.pos=mul(UNITY_MATRIX_MVP,input.vertex);
    v.uv=input.texcoord.xy;
    return v;
 }
 half4 frag(Varyings v) : SV_Target {
    half3 rgb=tex2D(_LeftTex,v.uv).rgb;
    return half4(rgb,1.0);
 }
 ENDCG
 }
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _RightTex;
 struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
 Varyings vert(appdata_base input) {
    Varyings v;
    v.pos=mul(UNITY_MATRIX_MVP,input.vertex);
    v.uv=input.texcoord.xy;
    return v;
 }
 half4 frag(Varyings v) : SV_Target {
    half3 rgb=tex2D(_RightTex,v.uv).rgb;
    return half4(rgb,1.0);
 }
 ENDCG
 }
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _UpTex;
 struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
 Varyings vert(appdata_base input) {
    Varyings v;
    v.pos=mul(UNITY_MATRIX_MVP,input.vertex);
    v.uv=input.texcoord.xy;
    return v;
 }
 half4 frag(Varyings v) : SV_Target {
    half3 rgb=tex2D(_UpTex,v.uv).rgb;
    return half4(rgb,1.0);
 }
 ENDCG
 }
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _DownTex;
 struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
 Varyings vert(appdata_base input) {
    Varyings v;
    v.pos=mul(UNITY_MATRIX_MVP,input.vertex);
    v.uv=input.texcoord.xy;
    return v;
 }
 half4 frag(Varyings v) : SV_Target {
    half3 rgb=tex2D(_DownTex,v.uv).rgb;
    return half4(rgb,1.0);
 }
 ENDCG
 }
 }
 Fallback Off
}
