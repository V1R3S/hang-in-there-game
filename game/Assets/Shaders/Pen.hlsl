#ifndef PEN_INCLUDED
#define PEN_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// The pen of the old section (A) and of the new one (B), and the watercolor splash that turns A into B.
half4 _InkA, _InkB, _SoftA, _SoftB, _PaleA, _PaleB, _Paper;
float4 _Flood;                 // x, y = where it starts (world), z = how far it is, w = wetness of the page 0..1
TEXTURE2D(_PenNoise); SAMPLER(sampler_PenNoise);

float PenNoise(float2 p) { return SAMPLE_TEXTURE2D(_PenNoise, sampler_PenNoise, p).r; }

// the paper gets a little darker to the corners, like a photo of a page
half Corner(float4 cs) { float2 q = cs.xy / _ScaledScreenParams.xy - 0.5; q.x *= 0.8; return 1 - 0.045 * smoothstep(0.12, 0.62, dot(q, q) * 1.6); }

// 0 = still the old pen, 1 = already the new pen
float FloodAt(float2 wp)
{
    float2 d = wp - _Flood.xy; d.y *= 0.8;
    float n = PenNoise(wp * 0.045) * 0.7 + PenNoise(wp * 0.21 + 0.37) * 0.3;
    return saturate((_Flood.z - length(d) + (n - 0.5) * 9.0) * 1.6);
}
#endif
