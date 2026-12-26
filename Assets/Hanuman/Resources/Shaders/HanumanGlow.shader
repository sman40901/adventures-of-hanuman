// One direction of a blur. The first pass also keeps only the bright parts.
Shader "Hanuman/Glow"
{
    Properties { _MainTex ("Picture", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _HBlur; // xy: step, z: how bright a point must be to glow, w: strength
            float4 frag (v2f_img i) : SV_Target
            {
                float3 s = 0; float k = 0;
                for (int n = -6; n <= 6; n++) { float w = exp(-n * n / 14.0); float2 p = i.uv + _HBlur.xy * n; float3 c = (tex2D(_MainTex, p + _HBlur.xy * 0.25).rgb + tex2D(_MainTex, p - _HBlur.xy * 0.25).rgb) * 0.5; s += max(0.0, c - _HBlur.z) * w; k += w; }
                return float4(s / k * _HBlur.w, 1.0);
            }
            ENDCG
        }
    }
}
