// The sky picture with a burning sun drawn into it.
Shader "Hanuman/Sky"
{
    Properties { _MainTex ("Sky", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off ZTest Always Blend One Zero
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _HSun; float _HTime;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 px : TEXCOORD1; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.px = float2(v.vertex.x, -v.vertex.y); return o; }

            float rnd (float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float noise (float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f); return lerp(lerp(rnd(i), rnd(i + float2(1, 0)), f.x), lerp(rnd(i + float2(0, 1)), rnd(i + float2(1, 1)), f.x), f.y); }
            float fbm (float2 p) { float a = 0.0, k = 0.5; for (int i = 0; i < 5; i++) { a += noise(p) * k; p = p * 2.03 + 7.1; k *= 0.5; } return a; }

            float4 frag (v2f i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb; float t = _HTime; float2 d = (i.px - _HSun.xy) / max(1.0, _HSun.z); float r = length(d);
                // Flames around the disc, then a warm glow over the whole sky.
                float an = abs(atan2(d.y, d.x + 0.00001)) + fbm(d * 2.2 + t * 0.15) * 0.8;
                float flame = fbm(float2(an * 3.0, r * 2.6 - t * 0.9)) * fbm(float2(an * 7.0, r * 4.0 - t * 1.6)); flame = pow(max(0.0, flame * 2.3), 1.6) * (1.0 - smoothstep(0.96, 1.95, r));
                float3 lit = c + lerp(float3(1.0, 0.28, 0.06), float3(1.0, 0.86, 0.4), smoothstep(0.15, 0.9, flame)) * flame * 1.25 + float3(1.0, 0.42, 0.16) * 0.32 / (0.55 + r * r * 0.8);
                // The disc: boiling plasma on a sphere, darker at the rim.
                float z = sqrt(max(0.0, 1.0 - r * r)); float2 w = d / (0.35 + z * 0.65); float f = fbm(w * 3.2 + float2(t * 0.12, -t * 0.05) + fbm(w * 4.0 - t * 0.16) * 1.5), k = fbm(w * 9.0 + t * 0.3);
                float e = saturate(f * 1.05 + k * 0.35 - 0.2 + z * 0.24); float3 s = e < 0.45 ? lerp(float3(0.62, 0.1, 0.03), float3(0.98, 0.4, 0.07), e / 0.45) : lerp(float3(0.98, 0.4, 0.07), float3(1.0, 0.95, 0.6), (e - 0.45) / 0.55);
                s = s * (0.62 + z * 0.55) + float3(1.0, 0.55, 0.2) * pow(1.0 - z, 3.0) * 0.7; lit = lerp(lit, s, step(r, 1.0));
                return float4(lerp(c, lit, saturate(_HSun.w)), 1.0);
            }
            ENDCG
        }
    }
}
