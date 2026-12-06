using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using KutiDock.Core;
using Xunit;

public class V183LiquidGlassTests
{
    [Fact]
    public void Presets_Count_Is8_And_IdsMatch()
    {
        Assert.Equal(8, LiquidGlassPresets.All.Count);
        string[] expected = new string[8] { "obsidian", "ios26", "crown", "hydro", "burgundy", "frosted", "daylight", "eco" };
        Assert.Equal(expected, LiquidGlassPresets.All.Select((LiquidGlassPreset p) => p.Id).ToArray());
    }

    [Theory]
    [InlineData("obsidian", 2.40, 40, 1.00, 1.00, 0.11, 1.50, 1.24, "#FFFFFF", 0.00, 0.00, 0.02, 275, 10, 0.45)]
    [InlineData("ios26", 1.72, 32, 0.92, 0.72, 0.08, 1.15, 1.32, "#FFFFFF", 0.04, 0.36, 0.42, 300, 38, 0.70)]
    [InlineData("crown", 1.54, 34, 0.88, 0.65, 0.04, 1.25, 1.20, "#FFFFFF", 0.05, 0.55, 0.48, 315, 42, 0.35)]
    [InlineData("hydro", 1.33, 42, 1.00, 0.55, 0.02, 1.40, 1.36, "#F0F9FF", 0.06, 0.48, 0.38, 295, 45, 0.85)]
    [InlineData("burgundy", 1.92, 36, 0.95, 0.85, 0.14, 1.30, 1.22, "#9E1B3B", 0.42, 0.28, 0.32, 285, 24, 0.50)]
    [InlineData("frosted", 1.48, 28, 0.72, 0.32, 0.62, 0.50, 1.12, "#F4F4F8", 0.18, 0.18, 0.24, 310, 40, 0.25)]
    [InlineData("daylight", 1.65, 32, 0.90, 0.68, 0.10, 0.95, 1.28, "#FFFFFF", 0.10, 0.44, 0.38, 305, 44, 0.55)]
    [InlineData("eco", 1.50, 24, 0.85, 0.00, 0.00, 0.60, 1.18, "#FFFFFF", 0.04, 0.16, 0.20, 285, 28, 0.30)]
    public void Preset_Values_Match_IndexHtml(string id, double ior, int thickness, double bevel, double dispersion, double frost, double caustic, double lensZoom, string tint, double tintDensity, double specular, double fresnel, int azimuth, int elevation, double liquidMotion)
    {
        LiquidGlassPreset liquidGlassPreset = Assert.IsType<LiquidGlassPreset>(LiquidGlassPresets.ById(id));
        Assert.Equal(ior, liquidGlassPreset.Ior, 6);
        Assert.Equal(thickness, liquidGlassPreset.Thickness);
        Assert.Equal(bevel, liquidGlassPreset.Bevel, 6);
        Assert.Equal(dispersion, liquidGlassPreset.Dispersion, 6);
        Assert.Equal(frost, liquidGlassPreset.Frost, 6);
        Assert.Equal(caustic, liquidGlassPreset.Caustic, 6);
        Assert.Equal(lensZoom, liquidGlassPreset.LensZoom, 6);
        Assert.Equal(tint, liquidGlassPreset.Tint, StringComparer.OrdinalIgnoreCase);
        Assert.Equal(tintDensity, liquidGlassPreset.TintDensity, 6);
        Assert.Equal(specular, liquidGlassPreset.Specular, 6);
        Assert.Equal(fresnel, liquidGlassPreset.Fresnel, 6);
        Assert.Equal(azimuth, liquidGlassPreset.LightAzimuth);
        Assert.Equal(elevation, liquidGlassPreset.LightElevation);
        Assert.Equal(liquidMotion, liquidGlassPreset.LiquidMotion, 6);
    }

    [Fact]
    public void SchlickFresnel_AtNormalIncidence_IsF0()
    {
        Assert.Equal(0.02, LiquidGlassOptics.SchlickFresnel(0.02, 1.0), 6);
    }

    [Fact]
    public void SchlickFresnel_AtGrazingAngle_ApproachesOne()
    {
        Assert.True(LiquidGlassOptics.SchlickFresnel(0.02, 0.0) > 0.98);
    }

    [Fact]
    public void SnellOffset_IsZero_AtNormalIncidence()
    {
        var (x, y) = LiquidGlassOptics.SnellOffset(1.5, new Vector3(0f, 0f, 1f), 1.0);
        Assert.Equal(0.0, x, 10);
        Assert.Equal(0.0, y, 10);
    }

    [Fact]
    public void EdgeMask_IsZero_InCentre_One_AtEdge()
    {
        // EdgeMask is 0 far outside (sdf &gt; 0), 1 deep inside (sdf &lt;= -band)
        Assert.Equal(0.0, LiquidGlassOptics.EdgeMask(8.0, 4.0), 6);
        Assert.Equal(1.0, LiquidGlassOptics.EdgeMask(-4.0, 4.0), 6);
        Assert.InRange(LiquidGlassOptics.EdgeMask(-2.0, 4.0), 0.0, 1.0);
    }

    [Theory]
    [InlineData(1.0, 40.0, false, 4.0, 14.0)]
    [InlineData(1.0, 40.0, true, 2.0, 5.0)]
    public void BandWidth_Clamps(double bevel, double thickness, bool menuBar, double min, double max)
    {
        double num = LiquidGlassOptics.BandWidth(bevel, thickness, menuBar);
        Assert.InRange(num, min, max);
    }

    [Fact]
    public void DispersionIors_MiddleIsNominal()
    {
        var (r, g, b) = LiquidGlassOptics.DispersionIors(1.5, 0.5);
        Assert.Equal(1.5, g, 6);
        Assert.True(r < g);
        Assert.True(b > g);
    }

    [Fact]
    public void CenterTintAlpha_Floor()
    {
        Assert.Equal(194, LiquidGlassOptics.CenterTintAlpha(dark: true));
        Assert.Equal(204, LiquidGlassOptics.CenterTintAlpha(dark: false));
    }

    [Theory]
    [InlineData("obsidian")]
    [InlineData("ios26")]
    [InlineData("crown")]
    [InlineData("hydro")]
    [InlineData("burgundy")]
    [InlineData("frosted")]
    [InlineData("daylight")]
    [InlineData("eco")]
    public void Pack_Ranges_AreFinite_AndWithinFour(string id)
    {
        LiquidGlassPreset preset = LiquidGlassPresets.ById(id)!;
        foreach (bool dark in new bool[2] { false, true })
        {
            foreach (int intensity in new int[3] { 0, 50, 100 })
            {
                float[] array = LiquidGlassOptics.Pack(preset, intensity, dark, 100.0, 6.0);
                Assert.Equal(48, array.Length);
                foreach (float num in array)
                {
                    Assert.True(float.IsFinite(num));
                    Assert.InRange(num, -4f, 4f);
                }
            }
        }
    }

    [Theory]
    [InlineData("obsidian")]
    [InlineData("ios26")]
    [InlineData("crown")]
    [InlineData("hydro")]
    [InlineData("burgundy")]
    [InlineData("frosted")]
    [InlineData("daylight")]
    [InlineData("eco")]
    public void Readability_Contrast_AtLeast4_5_ForAllPresetsIntensitiesThemes(string id)
    {
        LiquidGlassPreset preset = LiquidGlassPresets.ById(id)!;
        foreach (bool dark in new bool[2] { false, true })
        {
            uint textRgb = (dark ? uint.MaxValue : 4278190080u);
            uint worstCase = DockMaterial.WorstCaseTextBackground(dark);
            foreach (int intensity in new int[3] { 0, 50, 100 })
            {
                float[] array = LiquidGlassOptics.Pack(preset, intensity, dark, 100.0, 6.0);
                float alpha = array[20];
                float r = array[21];
                float g = array[22];
                float b = array[23];
                uint num = (uint)(255u | ((uint)(r * 255f) << 16) | ((uint)(g * 255f) << 8) | (uint)(b * 255f));
                uint bgArgb = DockMaterial.Over(num, worstCase);
                double num2 = DockMaterial.Contrast(textRgb, bgArgb & 0xFFFFFF);
                Assert.True(num2 >= 4.5, $"Preset {id}, dark={dark}, intensity={intensity}: contrast {num2:F2} < 4.5");
            }
        }
    }

    [Fact]
    public void Settings_Defaults_And_RoundTrip()
    {
        Settings settings = new Settings();
        Assert.Equal("frosted", settings.GlassPreset);
        Assert.Equal(60, settings.GlassIntensity);
        string text = JsonSerializer.Serialize(settings);
        Settings? settings2 = JsonSerializer.Deserialize<Settings>(text);
        Assert.NotNull(settings2);
        Assert.Equal("frosted", settings2!.GlassPreset);
        Assert.Equal(60, settings2.GlassIntensity);
    }

    [Fact]
    public void Settings_MissingFields_FallBackToDefaults()
    {
        Settings? settings = JsonSerializer.Deserialize<Settings>("{}");
        Assert.NotNull(settings);
        Assert.Equal("frosted", settings!.GlassPreset);
        Assert.Equal(60, settings.GlassIntensity);
    }

    [Fact]
    public void HLSL_Contains_Main_And_RegisterCount_MatchesPack()
    {
        string text = File.ReadAllText("Glass/LiquidGlass.hlsl");
        Assert.Contains("float4 main", text);
        int num = text.Split('\n').Count((string l) => l.Contains("register(c"));
        Assert.Equal(LiquidGlassOptics.Float4RegisterCount, num);
    }

    [Fact]
    public void ShouldEnableLayer_NullShader_LeavesLayerOff()
    {
        LiquidGlassPreset? preset = LiquidGlassPresets.ById("frosted");
        Assert.NotNull(preset);
        Assert.False(LiquidGlassOptics.ShouldEnableLayer(preset, shaderReady: false));
        Assert.False(LiquidGlassOptics.ShouldEnableLayer(null, shaderReady: true));
        Assert.False(LiquidGlassOptics.ShouldEnableLayer(null, shaderReady: false));
        Assert.True(LiquidGlassOptics.ShouldEnableLayer(preset, shaderReady: true));
    }

    [Fact]
    public void ApplySource_DisablesLayerWhenShaderIsNull()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "src", "KutiDock.Mac"))) dir = dir.Parent;
        Assert.NotNull(dir);
        string layer = File.ReadAllText(Path.Combine(dir!.FullName, "src", "KutiDock.Mac", "Glass", "LiquidGlassLayer.cs"));
        string shader = File.ReadAllText(Path.Combine(dir.FullName, "src", "KutiDock.Mac", "Glass", "LiquidGlassShader.cs"));
        Assert.Contains("Compiler.Compile(source, \"main\", \"LiquidGlass.hlsl\", \"ps_3_0\"", shader);
        int decide = layer.IndexOf("ShouldEnableLayer(preset, shaderReady)", StringComparison.Ordinal);
        int disable = layer.IndexOf("SetEnabled(false)", StringComparison.Ordinal);
        int enable = layer.IndexOf("SetEnabled(true)", StringComparison.Ordinal);
        Assert.True(decide > 0 && disable > decide && enable > disable);
    }
}
