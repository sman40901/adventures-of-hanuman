// Puts the finished 640 x 360 picture on the screen: colour mood, fades, limited colours with dithering, glow and darker corners.
Shader "Hanuman/Present"
{
    Properties { _MainTex ("Picture", 2D) = "black" {} _GlowTex ("Glow", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off ZWrite Off ZTest Always Blend One Zero
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _GlowTex; float4 _HTint, _HFade; // _HFade: fade to black, flash, shake x, shake y
            float bayer (float2 p) { float2 q = floor(fmod(p, 4.0)); float x = fmod(q.x + q.y, 2.0), y = fmod(q.y, 2.0); float2 z = floor(q / 2.0); float a = fmod(z.x + z.y, 2.0), b = fmod(z.y, 2.0); return (x * 8.0 + y * 4.0 + a * 2.0 + b + 0.5) / 16.0 - 0.5; }
            float4 frag (v2f_img i) : SV_Target
            {
                const float2 size = float2(640.0, 360.0); float2 p = floor(i.uv * size), uv = (p + 0.5 + _HFade.zw) / size; float3 mood = _HTint.rgb * (1.0 - _HFade.x);
                float3 c = saturate(tex2D(_MainTex, uv).rgb) * mood + _HFade.y * float3(0.85, 0.93, 1.0); c = floor(c * 22.0 + 0.5 + bayer(p) * 0.95) / 22.0;
                c += tex2D(_GlowTex, i.uv).rgb * mood * 0.62; float2 e = i.uv - 0.5; c *= 1.0 - dot(e, e) * 0.42; return float4(c, 1.0);
            }
            ENDCG
        }
    }
}
