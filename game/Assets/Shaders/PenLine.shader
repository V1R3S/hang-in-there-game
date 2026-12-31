// Round pen strokes made in code (the stickman). Every quad is one stroke with round ends, sharp at every resolution.
Shader "Slap/PenLine"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One OneMinusSrcAlpha
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Pen.hlsl"
            struct A { float3 pos : POSITION; float4 uv : TEXCOORD0; half4 color : COLOR; };       // uv: along, across, half length, radius
            struct V { float4 cs : SV_POSITION; float4 uv : TEXCOORD0; float2 wp : TEXCOORD1; half4 color : COLOR; };
            V vert(A i) { V o; float3 w = TransformObjectToWorld(i.pos); o.cs = TransformWorldToHClip(w); o.wp = w.xy; o.uv = i.uv; o.color = i.color; return o; }
            half4 frag(V i) : SV_Target
            {
                float d = length(float2(max(abs(i.uv.x) - i.uv.z, 0), i.uv.y)) - i.uv.w;
                float a = saturate(0.5 - d / max(fwidth(d), 1e-4)) * i.color.a;
                half3 c = i.color.rgb;
                if (c.g + c.b < 0.01 && c.r > 0.01) c = lerp(_Paper.rgb, lerp(_InkA.rgb, _InkB.rgb, FloodAt(i.wp)), c.r);      // only red means: a pale trace of the ink
                else if (c.r + c.g + c.b < 0.01) c = lerp(_InkA.rgb, _InkB.rgb, FloodAt(i.wp));      // black means: the ink of the section
                return half4(c * a, a);
            }
            ENDHLSL
        }
    }
}
