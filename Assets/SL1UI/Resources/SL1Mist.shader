Shader "SL1/Camera Mist" {
 Properties { _Mist("Color",Color)=(0,0,0,1) }
 SubShader {
 Tags { "Queue"="Transparent-100" "RenderType"="Transparent" "DisableBatching"="True" }
 Pass {
 Cull Off ZWrite Off ZTest LEqual
 Blend SrcAlpha OneMinusSrcAlpha
 ColorMask RGB
 Fog { Mode Off }
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float4 _Mist;
 float4 _Elevation;
 struct inputData { float4 vertex : POSITION; float4 color : COLOR; };
 struct outputData { float4 pos : SV_POSITION; float2 info : TEXCOORD0; };
 outputData vert(inputData v) {
    outputData o;
    float4 clipPos=mul(UNITY_MATRIX_P,float4(0.0,0.0,-v.vertex.z,1.0));
    o.pos=float4(v.vertex.xy*clipPos.w,clipPos.z,clipPos.w);
    float elevation=dot(float3(v.vertex.x,v.vertex.y*_ProjectionParams.x,1.0),_Elevation.xyz);
    o.info=float2(v.color.a,elevation);
    return o;
 }
 float4 frag(outputData i) : SV_Target {
    float fade=saturate((i.info.y-0.12)*2.1);
    float veil=1.0-0.98*fade*fade*(3.0-2.0*fade);
    return float4(_Mist.rgb,i.info.x*veil);
 }
 ENDCG
 }
 }
}