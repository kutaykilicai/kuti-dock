// HM-dev3/liquid-glass v3.0 optical model, ported to ps_3_0 for Kuti Dock 1.8.3.
// s0 = sharp captured backdrop (Input implicit sampler).
// s1 = frosted downscaled backdrop (Frost sampler).
// Constants c0..c11 packed by LiquidGlassOptics.Pack.
// Center = frosted s1 + readability tint. Edge = Snell refraction + dispersion + Fresnel rim + specular.

sampler2D s0 : register(s0); // sharp backdrop
sampler2D s1 : register(s1); // frosted backdrop

float4 c0 : register(c0); // (ior, thickness, bevel, dispersion)
float4 c1 : register(c1); // (frost, caustic, lensZoom, tintDensity)
float4 c2 : register(c2); // (specular, fresnel, intensity, 0)
float4 c3 : register(c3); // lightDir.xyz
float4 c4 : register(c4); // tint.rgb + 1
float4 c5 : register(c5); // centre tint ARGB (readability floor)
float4 c6 : register(c6); // (size, cornerRadius, 0, 0)
float4 c7 : register(c7); // (band, bandMin, isMenuBar, 0)
float4 c8 : register(c8); // (1/size, size, 0, 0)
float4 c9 : register(c9); // reserved
float4 c10 : register(c10); // reserved
float4 c11 : register(c11); // reserved

float sdRoundedBox(float2 p, float2 b, float r)
{
    float2 q = abs(p) - b + r;
    return min(max(q.x, q.y), 0.0) + length(max(q, 0.0)) - r;
}

float smoothstep_(float a, float b, float t)
{
    float x = clamp((t - a) / (b - a), 0.0, 1.0);
    return x * x * (3.0 - 2.0 * x);
}

float4 sampleSharp(float2 uv)
{
    return tex2D(s0, clamp(uv, 0.002, 0.998));
}

float4 sampleFrost(float2 uv)
{
    return tex2D(s1, clamp(uv, 0.002, 0.998));
}

float4 sampleFrostBlur(float2 uv)
{
    float r = c1.x * 0.008;
    float4 acc = sampleFrost(uv) * 0.28;
    acc += sampleFrost(uv + float2( r,  0.0)) * 0.12;
    acc += sampleFrost(uv + float2(-r,  0.0)) * 0.12;
    acc += sampleFrost(uv + float2( 0.0,  r)) * 0.12;
    acc += sampleFrost(uv + float2( 0.0, -r)) * 0.12;
    acc += sampleFrost(uv + float2( r * 0.7,  r * 0.7)) * 0.06;
    acc += sampleFrost(uv + float2(-r * 0.7,  r * 0.7)) * 0.06;
    acc += sampleFrost(uv + float2( r * 0.7, -r * 0.7)) * 0.06;
    acc += sampleFrost(uv + float2(-r * 0.7, -r * 0.7)) * 0.06;
    return acc;
}

float4 main(float2 uv : TEXCOORD) : COLOR
{
    float2 size = c6.xy;
    float radius = c6.y;
    float2 aspectScale = float2(max(size.x / max(size.y, 1.0), 0.05), 1.0);
    float2 p = (uv - 0.5) * aspectScale;
    float2 halfExt = float2(aspectScale.x * 0.5, 0.5);
    float rad = min(radius / max(size.y, 1.0), 0.49);

    float d = sdRoundedBox(p, halfExt, rad);
    float band = max(c7.x, 0.02);
    float edgeDist = clamp(-d / band, 0.0, 1.0);
    float m = edgeDist * edgeDist * (3.0 - 2.0 * edgeDist);

    float thickScale = c0.y / 16.0;
    float refrStrength = 0.068 * thickScale * c2.z;
    float disp = c0.w * 0.055;
    float iorBase = max(c0.x, 1.01);

    float interiorFade = 1.0 - smoothstep_(0.65, 1.0, edgeDist);
    float slope = pow(1.0 - edgeDist, 1.35) * interiorFade * 0.90;

    // approximate 2D normal from SDF gradient (analytic rounded-box gradient)
    float2 q = abs(p) - halfExt + rad;
    float insideMask = (max(q.x, q.y) < 0.0) ? 1.0 : 0.0;
    float2 grad = (length(p) > 0.0001) ? normalize(p * sign(p) * (1.0 - insideMask) + sign(p) * insideMask) : float2(0.0, 0.0);
    float3 N = normalize(float3(grad * slope, sqrt(max(0.08, 1.0 - slope * slope))));

    float3 V = normalize(float3(0.0, 0.0, 1.0));
    float2 baseUV = uv;

    if (c1.z > 1.005)
    {
        float pullAmt = clamp((c1.z - 1.0) * 0.24, 0.0, 0.16) * (1.0 - edgeDist * 0.38);
        baseUV += (uv - 0.5) * size * -pullAmt / size;
    }

    float3 col;
    if (disp < 0.001)
    {
        float eta = 1.0 / iorBase;
        float2 refr = N.xy * (refrStrength * eta / max(N.z, 0.0001));
        col = sampleSharp(baseUV + refr * m).rgb;
    }
    else
    {
        float2 refrR = N.xy * (refrStrength * (1.0 / max(iorBase - disp, 1.01)) / max(N.z, 0.0001));
        float2 refrG = N.xy * (refrStrength * (1.0 / iorBase) / max(N.z, 0.0001));
        float2 refrB = N.xy * (refrStrength * (1.0 / max(iorBase + disp, 1.01)) / max(N.z, 0.0001));
        col.r = sampleSharp(baseUV + refrR * m).r;
        col.g = sampleSharp(baseUV + refrG * m).g;
        col.b = sampleSharp(baseUV + refrB * m).b;
    }

    // Frost: calm frosted center
    float4 frost = sampleFrostBlur(baseUV);
    float frostMix = 1.0 - m;
    col = lerp(col, frost.rgb, frostMix);

    // Tint at the edge (preset density)
    float wallFactor = pow(1.0 - edgeDist, 1.45);
    float opticalPath = lerp(0.18, 1.0, wallFactor) * c1.w * (0.65 + 0.35 * thickScale);
    if (opticalPath > 0.001)
    {
        float3 tint = c4.rgb;
        col = col * exp(-(float3(1.0, 1.0, 1.0) - tint) * opticalPath * 2.8) + tint * (opticalPath * 0.22);
    }

    // Centre readability tint (calm Apple-dock surface)
    float3 centreTint = c5.gba;
    float centreAlpha = c5.r;
    col = lerp(col, centreTint, centreAlpha * frostMix);

    // Specular + Fresnel rim (edge only)
    float3 L = normalize(c3.xyz);
    float3 H = normalize(L + V);
    float specPow = 84.0;
    float spec1 = pow(max(dot(N, H), 0.0), specPow) * 1.05 * c2.x;
    float3 L2 = normalize(float3(-c3.x, -c3.y, c3.z * 0.75));
    float3 H2 = normalize(L2 + V);
    float spec2 = pow(max(dot(N, H2), 0.0), 34.0) * 0.30 * c2.x;

    float NdotV = max(dot(N, V), 0.0);
    float fresnel = pow(1.0 - NdotV, 3.0) * c2.y;

    col += float3(0.98, 0.99, 1.0) * fresnel * 0.55 * m;
    col += (spec1 + spec2) * m;

    // Caustic arc highlight for high-caustic presets
    if (c1.y > 0.5)
    {
        float causticArc = pow(max(dot(N, normalize(float3(-L.xy, 0.45))), 0.0), 6.0) * (1.0 - edgeDist);
        col += lerp(float3(1.0, 1.0, 1.0), c4.rgb, 0.25) * causticArc * 0.28 * c1.y * m;
    }

    col = clamp(col, 0.0, 1.0);
    return float4(col, 1.0);
}
