using System;
using System.Collections.Generic;
using System.Linq;

namespace KutiDock.Core;

public sealed record LiquidGlassPreset(
    string Id,
    string Name,
    string Dot,
    double Ior,
    double Thickness,
    double Bevel,
    double Dispersion,
    double Frost,
    double Caustic,
    double LensZoom,
    string Tint,
    double TintDensity,
    double Specular,
    double Fresnel,
    double LightAzimuth,
    double LightElevation,
    double LiquidMotion)
{
}

public static class LiquidGlassPresets
{
    public static IReadOnlyList<LiquidGlassPreset> All { get; } = new LiquidGlassPreset[]
    {
        new("obsidian", "Obsidian", "#18181D",
            2.40, 40, 1.00, 1.00, 0.11, 1.50, 1.24,
            "#FFFFFF", 0.00, 0.00, 0.02, 275, 10, 0.45),
        new("ios26", "iOS Bubble", "#E4E4EC",
            1.72, 32, 0.92, 0.72, 0.08, 1.15, 1.32,
            "#FFFFFF", 0.04, 0.36, 0.42, 300, 38, 0.70),
        new("crown", "Crystal", "#D0E4F8",
            1.54, 34, 0.88, 0.65, 0.04, 1.25, 1.20,
            "#FFFFFF", 0.05, 0.55, 0.48, 315, 42, 0.35),
        new("hydro", "Hydro", "#93C5FD",
            1.33, 42, 1.00, 0.55, 0.02, 1.40, 1.36,
            "#F0F9FF", 0.06, 0.48, 0.38, 295, 45, 0.85),
        new("burgundy", "Burgundy", "#9E1B3B",
            1.92, 36, 0.95, 0.85, 0.14, 1.30, 1.22,
            "#9E1B3B", 0.42, 0.28, 0.32, 285, 24, 0.50),
        new("frosted", "Frosted", "#A1A1AA",
            1.48, 28, 0.72, 0.32, 0.62, 0.50, 1.12,
            "#F4F4F8", 0.18, 0.18, 0.24, 310, 40, 0.25),
        new("daylight", "Daylight", "#F4F4F6",
            1.65, 32, 0.90, 0.68, 0.10, 0.95, 1.28,
            "#FFFFFF", 0.10, 0.44, 0.38, 305, 44, 0.55),
        new("eco", "Feather Eco", "#36D399",
            1.50, 24, 0.85, 0.00, 0.00, 0.60, 1.18,
            "#FFFFFF", 0.04, 0.16, 0.20, 285, 28, 0.30)
    };

    public static LiquidGlassPreset? ById(string id)
    {
        return All.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));
    }
}
