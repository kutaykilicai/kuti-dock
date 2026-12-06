using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Numerics;
using KutiDock.Core;
using KutiDock.Mac.Core;
using Vortice.D3DCompiler;
using Vortice.Direct3D;

namespace KutiDock.Mac.Glass;

internal sealed class LiquidGlassEffect : ShaderEffect
{
    public static readonly DependencyProperty InputProperty = RegisterPixelShaderSamplerProperty("Input", typeof(LiquidGlassEffect), 0);

    public static readonly DependencyProperty FrostProperty = RegisterPixelShaderSamplerProperty("Frost", typeof(LiquidGlassEffect), 1);

    public static readonly DependencyProperty C0Property = DependencyProperty.Register("C0", typeof(Vector4), typeof(LiquidGlassEffect), new UIPropertyMetadata(new Vector4(0f, 0f, 0f, 0f), PixelShaderConstantCallback(0)));

    public static readonly DependencyProperty C1Property = DependencyProperty.Register("C1", typeof(Vector4), typeof(LiquidGlassEffect), new UIPropertyMetadata(new Vector4(0f, 0f, 0f, 0f), PixelShaderConstantCallback(1)));

    public static readonly DependencyProperty C2Property = DependencyProperty.Register("C2", typeof(Vector4), typeof(LiquidGlassEffect), new UIPropertyMetadata(new Vector4(0f, 0f, 0f, 0f), PixelShaderConstantCallback(2)));

    public static readonly DependencyProperty C3Property = DependencyProperty.Register("C3", typeof(Vector4), typeof(LiquidGlassEffect), new UIPropertyMetadata(new Vector4(0f, 0f, 0f, 0f), PixelShaderConstantCallback(3)));

    public static readonly DependencyProperty C4Property = DependencyProperty.Register("C4", typeof(Vector4), typeof(LiquidGlassEffect), new UIPropertyMetadata(new Vector4(0f, 0f, 0f, 0f), PixelShaderConstantCallback(4)));

    public static readonly DependencyProperty C5Property = DependencyProperty.Register("C5", typeof(Vector4), typeof(LiquidGlassEffect), new UIPropertyMetadata(new Vector4(0f, 0f, 0f, 0f), PixelShaderConstantCallback(5)));

    public static readonly DependencyProperty C6Property = DependencyProperty.Register("C6", typeof(Vector4), typeof(LiquidGlassEffect), new UIPropertyMetadata(new Vector4(0f, 0f, 0f, 0f), PixelShaderConstantCallback(6)));

    public static readonly DependencyProperty C7Property = DependencyProperty.Register("C7", typeof(Vector4), typeof(LiquidGlassEffect), new UIPropertyMetadata(new Vector4(0f, 0f, 0f, 0f), PixelShaderConstantCallback(7)));

    public static readonly DependencyProperty C8Property = DependencyProperty.Register("C8", typeof(Vector4), typeof(LiquidGlassEffect), new UIPropertyMetadata(new Vector4(0f, 0f, 0f, 0f), PixelShaderConstantCallback(8)));

    public static readonly DependencyProperty C9Property = DependencyProperty.Register("C9", typeof(Vector4), typeof(LiquidGlassEffect), new UIPropertyMetadata(new Vector4(0f, 0f, 0f, 0f), PixelShaderConstantCallback(9)));

    public static readonly DependencyProperty C10Property = DependencyProperty.Register("C10", typeof(Vector4), typeof(LiquidGlassEffect), new UIPropertyMetadata(new Vector4(0f, 0f, 0f, 0f), PixelShaderConstantCallback(10)));

    public static readonly DependencyProperty C11Property = DependencyProperty.Register("C11", typeof(Vector4), typeof(LiquidGlassEffect), new UIPropertyMetadata(new Vector4(0f, 0f, 0f, 0f), PixelShaderConstantCallback(11)));

    public LiquidGlassEffect()
    {
        PixelShader pixelShader = LiquidGlassShader.LoadPixelShader();
        pixelShader?.SetStreamSource(new MemoryStream(LiquidGlassShader.Bytecode ?? Array.Empty<byte>()));
        base.PixelShader = pixelShader;
        UpdateShaderValue(InputProperty);
        UpdateShaderValue(FrostProperty);
        for (int i = 0; i <= 11; i++)
        {
            UpdateShaderValue(GetCProperty(i));
        }
    }

    public Brush Input
    {
        get => (Brush)GetValue(InputProperty);
        set => SetValue(InputProperty, value);
    }

    public Brush Frost
    {
        get => (Brush)GetValue(FrostProperty);
        set => SetValue(FrostProperty, value);
    }

    public void SetConstants(float[] constants)
    {
        if (constants == null || constants.Length < 48)
        {
            return;
        }
        for (int i = 0; i < 12; i++)
        {
            SetValue(GetCProperty(i), new Vector4(constants[i * 4], constants[i * 4 + 1], constants[i * 4 + 2], constants[i * 4 + 3]));
        }
    }

    private static DependencyProperty GetCProperty(int index) => index switch
    {
        0 => C0Property,
        1 => C1Property,
        2 => C2Property,
        3 => C3Property,
        4 => C4Property,
        5 => C5Property,
        6 => C6Property,
        7 => C7Property,
        8 => C8Property,
        9 => C9Property,
        10 => C10Property,
        11 => C11Property,
        _ => C0Property
    };
}

internal static class LiquidGlassShader
{
    public static byte[]? Bytecode { get; private set; }

    public static PixelShader? LoadPixelShader()
    {
        if (Bytecode != null)
        {
            PixelShader pixelShader = new PixelShader();
            pixelShader.SetStreamSource(new MemoryStream(Bytecode));
            return pixelShader;
        }
        try
        {
            Assembly assembly = typeof(LiquidGlassShader).Assembly;
            string name = "KutiDock.Mac.Glass.LiquidGlass.hlsl";
            using Stream? stream = assembly.GetManifestResourceStream(name);
            if (stream == null)
            {
                Log.Info($"LiquidGlass shader resource not found: {name}");
                return null;
            }
            using StreamReader streamReader = new StreamReader(stream);
            string source = streamReader.ReadToEnd();
            ReadOnlyMemory<byte> code = Compiler.Compile(source, "main", "LiquidGlass.hlsl", "ps_3_0", ShaderFlags.None, EffectFlags.None);
            if (code.IsEmpty)
            {
                Log.Info("LiquidGlass shader compile produced no bytecode.");
                return null;
            }
            byte[] array = code.ToArray();
            Bytecode = array;
            PixelShader pixelShader2 = new PixelShader();
            pixelShader2.SetStreamSource(new MemoryStream(array));
            return pixelShader2;
        }
        catch (Exception ex)
        {
            Log.Info($"LiquidGlass shader compile failed: {ex.Message}");
            return null;
        }
    }
}
