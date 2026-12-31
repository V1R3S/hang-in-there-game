// The paper: white, with pale brush strokes in the color of the section. Also draws the wet front of the splash.
Shader "Slap/PenPage"
{
    Properties { _MainTex ("Strokes, one channel per section", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Pen.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            half4 _PickA, _PickB; float _PageShift;
            struct A { float3 pos : POSITION; };
            struct V { float4 cs : SV_POSITION; float2 wp : TEXCOORD0; };
            V vert(A i) { V o; float3 w = TransformObjectToWorld(i.pos); o.cs = TransformWorldToHClip(w); o.wp = w.xy; return o; }
            half4 frag(V i) : SV_Target
            {
                half3 s = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(i.wp.x / 22.5 + 0.5, (i.wp.y - _PageShift) / 45.0)).rgb;
                float m = FloodAt(i.wp), n = PenNoise(i.wp * 0.06), g = PenNoise(i.wp * 0.9) - 0.5;
                half a = dot(s, _PickA.rgb), b = dot(s, _PickB.rgb);
                half3 col = lerp(_Paper.rgb, _PaleA.rgb, a * 0.15);
                half3 dry = lerp(_Paper.rgb, _PaleB.rgb, b * 0.15);
                // wet paint: strong while it runs, with a dark rim at the front, then it dries away
                float rim = saturate(1 - abs(m - 0.35) * 3) * _Flood.w;
                float wet = saturate((0.35 + 0.75 * n) * _Flood.w + rim * 0.5) * 0.4;
                dry = lerp(dry, _PaleB.rgb, wet); dry = lerp(dry, _SoftB.rgb, rim * 0.18 + wet * wet * 0.12);
                col = lerp(col, dry, m) + g * 0.012;
                return half4(col * Corner(i.cs), 1);
            }
            ENDHLSL
        }
    }
}
