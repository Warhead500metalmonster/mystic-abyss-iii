// 3B ağacın uzaktan görünen resmini açılışta bir kez çizer (ışıksız; ışık sprite'a sonradan eklenir).
Shader "MA/Impostor"
{
    Properties { _BaseMap ("Doku", 2D) = "white" {} _Cut ("Alfa", Float) = 0 }
    SubShader
    {
        Cull Off ZWrite On ZTest LEqual
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _BaseMap; float _Cut;
            struct A { float4 v : POSITION; float2 uv : TEXCOORD0; fixed4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; fixed4 c : COLOR; };
            V vert(A i) { V o; o.p = mul(UNITY_MATRIX_VP, float4(i.v.xyz, 1)); o.uv = i.uv; o.c = i.c; return o; }
            fixed4 frag(V i) : SV_Target { fixed4 t = tex2D(_BaseMap, i.uv); clip(t.a - _Cut); return fixed4(t.rgb * i.c.rgb, 1); }
            ENDHLSL
        }
    }
}
