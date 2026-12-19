// Hafif retro ekran: ince tarama çizgisi, sıcak ton, yumuşak kenar kararması. _Amount = 0 kapalı.
Shader "MA/RetroScreen"
{
    Properties { _MainTex ("Tex", 2D) = "white" {} _Amount ("Miktar", Range(0,1)) = 1 _Lines ("Satır", Float) = 360 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Opaque" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _Amount, _Lines;
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(appdata_img i) { V o; o.p = UnityObjectToClipPos(i.vertex); o.uv = i.texcoord; return o; }
            fixed4 frag(V i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb;
                float f = frac(i.uv.y * _Lines);
                float scan = lerp(1.0, 0.93, step(0.5, f));
                float2 q = i.uv - 0.5; float vig = 1 - dot(q, q) * 0.42;
                float3 w = c * float3(1.035, 1.0, 0.94);
                w = lerp(dot(w, float3(0.3, 0.59, 0.11)).xxx, w, 1.06);
                return fixed4(lerp(c, w * scan * vig, _Amount), 1);
            }
            ENDHLSL
        }
    }
}
