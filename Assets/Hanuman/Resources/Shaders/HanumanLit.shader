// Draws the pictures of a frame and lights them with one key light and up to 16 lamps.
// Normal maps: red and green hold the direction (green points down the screen), blue holds the shine. Blue at full means "do not light this".
// Colours leave multiplied by their opacity, so one blend mode serves solid pictures and added light alike.
// It is a plain pass with no pipeline-specific code, so it works in the Built-in pipeline and in URP.
Shader "Hanuman/Lit"
{
    Properties { _MainTex ("Colour", 2D) = "white" {} _NormalTex ("Normal and shine", 2D) = "bump" {} }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _NormalTex;
            float4 _HAmbient, _HKey, _HKeyDir, _HLamp[16], _HLampColor[16];
            float _HLampCount, _HRim;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 mode : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 mode : TEXCOORD1; float2 px : TEXCOORD2; };

            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.color = v.color; o.uv = v.uv; o.mode = v.mode; // mode.x: 1 = unlit, 2 = added light, mode.y: -1 = mirrored
                o.px = float2(v.vertex.x, -v.vertex.y); return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv); float4 m = tex2D(_NormalTex, i.uv); c.rgb *= i.color.rgb; c.a *= i.color.a;
                if (i.mode.x < 0.5 && m.b < 0.975)
                {
                    float3 q = float3(m.rg * 2.0 - 1.004, 0); q.x *= i.mode.y; q.z = sqrt(max(0.02, 1.0 - dot(q.xy, q.xy))); float shine = m.b / 0.9;
                    float3 light = _HAmbient.rgb + _HKey.rgb * max(0.0, dot(q, _HKeyDir.xyz));
                    float3 spec = _HKey.rgb * pow(max(0.0, dot(q, normalize(_HKeyDir.xyz + float3(0, 0, 1)))), 26.0) * shine;
                    // Rim light: edges that turn away from the viewer and towards a light catch it.
                    float edge = pow(1.0 - q.z, 2.0) * 1.5 * _HRim; float3 rim = _HKey.rgb * saturate(dot(q.xy, normalize(_HKeyDir.xy + 0.0001))) * edge;
                    for (int k = 0; k < 16; k++)
                    {
                        float2 d = _HLamp[k].xy - i.px; float r = saturate(1.0 - length(d) / max(1.0, _HLamp[k].z)) * step(k + 0.5, _HLampCount);
                        float3 w = normalize(float3(d, _HLamp[k].w)); light += _HLampColor[k].rgb * r * r * (max(0.0, dot(q, w)) * 1.25 + 0.12);
                        spec += _HLampColor[k].rgb * r * pow(max(0.0, dot(q, normalize(w + float3(0, 0, 1)))), 22.0) * shine;
                        rim += _HLampColor[k].rgb * r * r * saturate(dot(q.xy, normalize(d + 0.0001))) * edge * 0.8;
                    }
                    c.rgb = c.rgb * light + spec * 0.75 + rim * (c.rgb * 0.8 + 0.2);
                }
                return float4(c.rgb * c.a, i.mode.x > 1.5 ? 0.0 : c.a);
            }
            ENDCG
        }
    }
}
