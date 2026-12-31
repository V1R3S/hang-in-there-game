// Draws a picture of the pen tool. R = ink, G = hatching, B = watercolor, A = everything. The colors come from the section.
Shader "Slap/PenSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Drawing", 2D) = "black" {}
        _Mode ("0 paint in vertex color, 1 ink in vertex color, 2 button: red = how far pressed", Float) = 0
        _FromRenderer ("1 for SpriteRenderer, 0 for UI", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Blend One OneMinusSrcAlpha
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Pen.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _Mode, _FromRenderer; float4 _MainTex_TexelSize;
            CBUFFER_END
            float _PenWobble;      // how far the lines move, in dots of the drawing. The hand is never quite still
            struct A { float3 pos : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float2 wp : TEXCOORD1; half4 color : COLOR; };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i);
                float3 p = i.pos;
                if (_FromRenderer > 0.5) p.xy *= unity_SpriteProps.xy;
                float3 w = TransformObjectToWorld(p);
                o.cs = TransformWorldToHClip(w); o.uv = i.uv; o.wp = w.xy;
                o.color = _FromRenderer > 0.5 ? i.color * unity_SpriteColor : i.color;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                // a small wobble, five times per second: every place on the page is pushed a tiny bit, the same for all drawings there
                float2 q = i.wp * 0.35 + floor(_Time.y * 5.0) * float2(0.37, 0.61);
                float2 push = (float2(PenNoise(q), PenNoise(q + 0.43)) - 0.5) * _PenWobble * _MainTex_TexelSize.xy;
                half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + push);
                float m = FloodAt(i.wp);
                half3 ink = lerp(_InkA.rgb, _InkB.rgb, m), soft = lerp(_SoftA.rgb, _SoftB.rgb, m), paint = i.color.rgb, paper = _Paper.rgb;
                if (_Mode > 1.5) { paper = lerp(paper, soft, i.color.r * 0.45); soft = lerp(soft, ink, i.color.r * 0.6); paint = paper; }
                else if (_Mode > 0.5) { ink = i.color.rgb; soft = lerp(ink, paper, 0.4); paint = ink; }
                half rest = max(0, t.a - t.r - t.g - t.b);
                return half4((t.r * ink + t.g * soft + t.b * paint + rest * paper) * (_FromRenderer > 0.5 ? Corner(i.cs) : 1), t.a) * i.color.a;
            }
            ENDHLSL
        }
    }
}
