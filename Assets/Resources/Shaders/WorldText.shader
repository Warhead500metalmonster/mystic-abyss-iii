// Dünyadaki yazılar: duvarların arkasında kalır, siste kaybolur, düşük çözünürlükte keskin durur.
Shader "MA/WorldText"
{
    Properties { _MainTex ("Yazı", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="AlphaTest+10" "RenderType"="TransparentCutout" }
        Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha Offset -1, -1
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct A { float4 v : POSITION; float2 uv : TEXCOORD0; fixed4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; fixed4 c : COLOR; float f : TEXCOORD1; };
            V vert(A i) { V o; o.p = UnityObjectToClipPos(i.v); o.uv = i.uv; o.c = i.c; o.f = exp2(-unity_FogParams.y * o.p.w); return o; }
            fixed4 frag(V i) : SV_Target { float a = smoothstep(0.25, 0.6, tex2D(_MainTex, i.uv).a) * i.c.a; clip(a - 0.05); return fixed4(lerp(unity_FogColor.rgb, i.c.rgb, i.f), a); }
            ENDHLSL
        }
    }
}
