using System;
using System.Numerics;

namespace KutiDock.Core;

/// <summary>
/// Pure, WPF-free optics helpers shared between the HLSL constant packer and the CPU-side tests.
/// Ported from HM-dev3/liquid-glass v3.0 (MIT).
/// </summary>
public static class LiquidGlassOptics
{
    public const int Float4RegisterCount = 12;

    /// <summary>Schlick Fresnel: F0 + (1-F0)*(1-cosTheta)^5.</summary>
    public static double SchlickFresnel(double f0, double cosTheta)
    {
        double num = Math.Clamp(cosTheta, 0.0, 1.0);
        double num2 = 1.0 - num;
        double num3 = num2 * num2 * num2 * num2 * num2;
        return f0 + (1.0 - f0) * num3;
    }

    /// <summary>
    /// Snell 2D offset in UV space, returned as (dx, dy). For ps_3_0 we pack only xy.
    /// eta = n1/n2. At normal incidence the offset is zero.
    /// </summary>
    public static (double X, double Y) SnellOffset(double ior, Vector3 normal, double strength)
    {
        // View vector is (0,0,1) for normal incidence.
        double nz = Math.Max(normal.Z, 0.0001);
        // Approximate 2D offset from the refracted ray projected on the surface.
        double scale = strength * (1.0 / Math.Max(ior, 1.01)) / nz;
        return (normal.X * scale, normal.Y * scale);
    }

    /// <summary>Rounded rectangle SDF. Distance negative inside, positive outside.</summary>
    public static double RoundedRectSdf(double px, double py, double width, double height, double radius)
    {
        double num = Math.Abs(px) - (width * 0.5 - radius);
        double num2 = Math.Abs(py) - (height * 0.5 - radius);
        double num3 = Math.Min(Math.Max(num, num2), 0.0) + Math.Max(Math.Sqrt(num * num + num2 * num2), 0.0) - radius;
        return num3;
    }

    /// <summary>
    /// Edge mask m in [0,1] from SDF distance d and band width b.
    /// Deep inside the shape (sdf &lt;= -band) the mask is 0; in the band it rises to 1 at the outer boundary (sdf = 0).
    /// </summary>
    public static double EdgeMask(double sdf, double band)
    {
        if (band <= 0.0)
        {
            return 0.0;
        }
        double edgeDist = Math.Clamp(-sdf / band, 0.0, 1.0);
        double t = Math.Clamp(edgeDist, 0.0, 1.0);
        return t * t * (3.0 - 2.0 * t);
    }

    /// <summary>
    /// Three RGB IOR offsets for chromatic dispersion. Middle is the nominal IOR.
    /// Returns (iorR, iorG, iorB) where dispersionScale is the preset dispersion value.
    /// </summary>
    public static (double R, double G, double B) DispersionIors(double ior, double dispersionScale)
    {
        double disp = dispersionScale * 0.055;
        return (
            Math.Max(1.01, ior - disp),
            Math.Max(1.01, ior),
            Math.Max(1.01, ior + disp)
        );
    }

    /// <summary>
    /// Computes the edge band width in device-independent pixels.
    /// R6: dock clamp(bevel*thickness*0.35, 4, 14), menu bar clamp(..., 2, 5).
    /// </summary>
    public static double BandWidth(double bevel, double thickness, bool menuBar)
    {
        double val = bevel * thickness * 0.35;
        if (menuBar)
        {
            return Math.Clamp(val, 2.0, 5.0);
        }
        return Math.Clamp(val, 4.0, 14.0);
    }

    /// <summary>
    /// Minimum centre tint alpha for readability (R5).
    /// Dark 194/255, light 204/255.
    /// </summary>
    public static byte CenterTintAlpha(bool dark)
    {
        return dark ? (byte)194 : (byte)204;
    }

    /// <summary>
    /// Layer is on only when a preset is selected and the pixel shader loaded.
    /// A missing shader must keep the existing acrylic material (no WDA, no effect).
    /// </summary>
    public static bool ShouldEnableLayer(LiquidGlassPreset? preset, bool shaderReady)
    {
        return preset != null && shaderReady;
    }

    /// <summary>
    /// Converts a hex colour string (#RRGGBB or #AARRGGBB) to ARGB components in [0,1].
    /// </summary>
    public static (float A, float R, float G, float B) ParseHex(string? hex)
    {
        if (string.IsNullOrEmpty(hex))
        {
            return (1f, 1f, 1f, 1f);
        }

        ReadOnlySpan<char> span = hex.AsSpan();
        if (span.Length > 0 && span[0] == '#')
        {
            span = span.Slice(1);
        }

        uint num = 0;
        foreach (char c in span)
        {
            num = (num << 4) | (uint)HexValue(c);
        }

        if (span.Length == 6)
        {
            return (1f, (num >> 16) / 255f, ((num >> 8) & 0xFF) / 255f, (num & 0xFF) / 255f);
        }
        if (span.Length == 8)
        {
            return ((num >> 24) / 255f, ((num >> 16) & 0xFF) / 255f, ((num >> 8) & 0xFF) / 255f, (num & 0xFF) / 255f);
        }

        return (1f, 1f, 1f, 1f);
    }

    /// <summary>
    /// Packs the constants the HLSL shader expects as float4 registers c0..c11.
    /// The CPU-side layout must match LiquidGlass.hlsl exactly.
    /// </summary>
    public static float[] Pack(LiquidGlassPreset preset, double intensityPercent, bool dark, double size, double cornerRadius)
    {
        double intensity = Math.Clamp(intensityPercent, 0.0, 100.0) / 100.0;

        // Intensity scales edge effects only (R5). Centre readability floor is separate.
        float ior = (float)preset.Ior;
        float thickness = (float)preset.Thickness;
        float bevel = (float)preset.Bevel;
        float dispersion = (float)preset.Dispersion;
        float frost = (float)preset.Frost;
        float caustic = (float)preset.Caustic;
        float lensZoom = (float)preset.LensZoom;
        var (a, r, g, b) = ParseHex(preset.Tint);
        float tintDensity = (float)preset.TintDensity;
        float specular = (float)preset.Specular;
        float fresnel = (float)preset.Fresnel;

        float azimuthRad = (float)(preset.LightAzimuth * Math.PI / 180.0);
        float elevationRad = (float)(preset.LightElevation * Math.PI / 180.0);
        float lightX = (float)(Math.Cos(azimuthRad) * Math.Cos(elevationRad));
        float lightY = (float)(Math.Sin(azimuthRad) * Math.Cos(elevationRad));
        float lightZ = (float)Math.Sin(elevationRad);

        byte alpha = CenterTintAlpha(dark);
        float alphaNorm = alpha / 255f;

        bool menuBar = size <= 30.0;
        float band = (float)BandWidth(preset.Bevel, preset.Thickness, menuBar);
        float bandMin = menuBar ? 2f : 4f;

        float[] regs = new float[Float4RegisterCount * 4];
        void Set(int reg, int comp, float value) => regs[reg * 4 + comp] = value;

        // c0: normalized (ior, thickness, bevel, dispersion) within ps_3_0 safe range
        Set(0, 0, ior / 4f);
        Set(0, 1, thickness / 64f);
        Set(0, 2, bevel);
        Set(0, 3, dispersion);

        // c1: (frost, caustic, lensZoom, tintDensity)
        Set(1, 0, frost);
        Set(1, 1, caustic);
        Set(1, 2, lensZoom);
        Set(1, 3, tintDensity);

        // c2: (specular, fresnel, intensity, pad)
        Set(2, 0, specular);
        Set(2, 1, fresnel);
        Set(2, 2, (float)intensity);
        Set(2, 3, 0f);

        // c3: lightDir.xyz
        Set(3, 0, lightX);
        Set(3, 1, lightY);
        Set(3, 2, lightZ);
        Set(3, 3, 0f);

        // c4: tint.rgb + density used in shader
        Set(4, 0, r);
        Set(4, 1, g);
        Set(4, 2, b);
        Set(4, 3, 1f); // alpha of tint (presets use opaque tint)

        // c5: centre tint colour ARGB (readability floor)
        Set(5, 0, alphaNorm);
        Set(5, 1, dark ? 20f / 255f : 246f / 255f);
        Set(5, 2, dark ? 24f / 255f : 247f / 255f);
        Set(5, 3, dark ? 34f / 255f : 250f / 255f);

        // c6: plate size in DIP and corner radius (normalized)
        Set(6, 0, (float)size / 256f);
        Set(6, 1, (float)cornerRadius / 32f);
        Set(6, 2, 0f);
        Set(6, 3, 0f);

        // c7: band width and clamps (normalized)
        Set(7, 0, band / 16f);
        Set(7, 1, bandMin / 16f);
        Set(7, 2, menuBar ? 1f : 0f);
        Set(7, 3, 0f);

        // c8: (1/size, size) for shader (normalized)
        Set(8, 0, 256f / Math.Max((float)size, 1f));
        Set(8, 1, (float)size / 256f);
        Set(8, 2, 0f);
        Set(8, 3, 0f);

        // c9..c11 reserved zero
        return regs;
    }

    private static int HexValue(char c)
    {
        if (c >= '0' && c <= '9')
        {
            return c - '0';
        }
        if (c >= 'a' && c <= 'f')
        {
            return c - 'a' + 10;
        }
        if (c >= 'A' && c <= 'F')
        {
            return c - 'A' + 10;
        }
        return 0;
    }
}
