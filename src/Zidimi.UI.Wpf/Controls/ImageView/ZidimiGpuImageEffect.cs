using System.ComponentModel;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Media.Effects;
using Zidimi.Windows.Graphics;

namespace Zidimi.UI.Wpf.Controls.ImageView;

/// <summary>
/// GPU pixel shader for the interactive image preview. The shader combines color transforms
/// and a lightweight single-pass approximation of all supported blur modes, avoiding full-frame
/// CPU bitmap materialization during slider interaction.
/// </summary>
internal sealed class ZidimiGpuImageEffect : ShaderEffect
{
    private static readonly Lazy<PixelShader?> Shader = new(CreateShader, LazyThreadSafetyMode.ExecutionAndPublication);

    public static readonly DependencyProperty InputProperty =
        RegisterPixelShaderSamplerProperty(nameof(Input), typeof(ZidimiGpuImageEffect), 0);

    public static readonly DependencyProperty BrightnessProperty =
        DependencyProperty.Register(nameof(Brightness), typeof(double), typeof(ZidimiGpuImageEffect),
            new UIPropertyMetadata(0.0, PixelShaderConstantCallback(0)));

    public static readonly DependencyProperty ContrastProperty =
        DependencyProperty.Register(nameof(Contrast), typeof(double), typeof(ZidimiGpuImageEffect),
            new UIPropertyMetadata(0.0, PixelShaderConstantCallback(1)));

    public static readonly DependencyProperty SaturationProperty =
        DependencyProperty.Register(nameof(Saturation), typeof(double), typeof(ZidimiGpuImageEffect),
            new UIPropertyMetadata(1.0, PixelShaderConstantCallback(2)));

    public static readonly DependencyProperty GrayscaleProperty =
        DependencyProperty.Register(nameof(Grayscale), typeof(double), typeof(ZidimiGpuImageEffect),
            new UIPropertyMetadata(0.0, PixelShaderConstantCallback(3)));

    public static readonly DependencyProperty SepiaProperty =
        DependencyProperty.Register(nameof(Sepia), typeof(double), typeof(ZidimiGpuImageEffect),
            new UIPropertyMetadata(0.0, PixelShaderConstantCallback(4)));

    public static readonly DependencyProperty TintProperty =
        DependencyProperty.Register(nameof(Tint), typeof(Color), typeof(ZidimiGpuImageEffect),
            new UIPropertyMetadata(Colors.Transparent, PixelShaderConstantCallback(5)));

    public static readonly DependencyProperty TintOpacityProperty =
        DependencyProperty.Register(nameof(TintOpacity), typeof(double), typeof(ZidimiGpuImageEffect),
            new UIPropertyMetadata(0.0, PixelShaderConstantCallback(6)));

    public static readonly DependencyProperty BlurRadiusProperty =
        DependencyProperty.Register(nameof(BlurRadius), typeof(double), typeof(ZidimiGpuImageEffect),
            new UIPropertyMetadata(0.0, PixelShaderConstantCallback(7)));

    public static readonly DependencyProperty TexelSizeProperty =
        DependencyProperty.Register(nameof(TexelSize), typeof(Vector), typeof(ZidimiGpuImageEffect),
            new UIPropertyMetadata(new Vector(1.0, 1.0), PixelShaderConstantCallback(8)));

    public static readonly DependencyProperty BlurModeProperty =
        DependencyProperty.Register(nameof(BlurMode), typeof(double), typeof(ZidimiGpuImageEffect),
            new UIPropertyMetadata(0.0, PixelShaderConstantCallback(9)));

    public static readonly DependencyProperty MotionAngleProperty =
        DependencyProperty.Register(nameof(MotionAngle), typeof(double), typeof(ZidimiGpuImageEffect),
            new UIPropertyMetadata(45.0, PixelShaderConstantCallback(10)));

    public Brush Input { get => (Brush)GetValue(InputProperty); set => SetValue(InputProperty, value); }
    public double Brightness { get => (double)GetValue(BrightnessProperty); set => SetValue(BrightnessProperty, value); }
    public double Contrast { get => (double)GetValue(ContrastProperty); set => SetValue(ContrastProperty, value); }
    public double Saturation { get => (double)GetValue(SaturationProperty); set => SetValue(SaturationProperty, value); }
    public double Grayscale { get => (double)GetValue(GrayscaleProperty); set => SetValue(GrayscaleProperty, value); }
    public double Sepia { get => (double)GetValue(SepiaProperty); set => SetValue(SepiaProperty, value); }
    public Color Tint { get => (Color)GetValue(TintProperty); set => SetValue(TintProperty, value); }
    public double TintOpacity { get => (double)GetValue(TintOpacityProperty); set => SetValue(TintOpacityProperty, value); }
    public double BlurRadius { get => (double)GetValue(BlurRadiusProperty); set => SetValue(BlurRadiusProperty, value); }
    public Vector TexelSize { get => (Vector)GetValue(TexelSizeProperty); set => SetValue(TexelSizeProperty, value); }
    public double BlurMode { get => (double)GetValue(BlurModeProperty); set => SetValue(BlurModeProperty, value); }
    public double MotionAngle { get => (double)GetValue(MotionAngleProperty); set => SetValue(MotionAngleProperty, value); }

    public static bool IsAvailable => Shader.Value is not null;

    public ZidimiGpuImageEffect()
    {
        PixelShader = Shader.Value ?? throw new PlatformNotSupportedException("The Direct3D pixel shader could not be compiled.");
        UpdateShaderValue(InputProperty);
        UpdateShaderValue(BrightnessProperty);
        UpdateShaderValue(ContrastProperty);
        UpdateShaderValue(SaturationProperty);
        UpdateShaderValue(GrayscaleProperty);
        UpdateShaderValue(SepiaProperty);
        UpdateShaderValue(TintProperty);
        UpdateShaderValue(TintOpacityProperty);
        UpdateShaderValue(BlurRadiusProperty);
        UpdateShaderValue(TexelSizeProperty);
        UpdateShaderValue(BlurModeProperty);
        UpdateShaderValue(MotionAngleProperty);
    }

    private static PixelShader? CreateShader()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows) || RenderCapability.Tier < 0x10000)
            return null;

        try
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(
                "Zidimi.UI.Wpf.Controls.ImageView.Shaders.ZidimiImageEffects.hlsl");
            if (stream is null) return null;

            using var reader = new StreamReader(stream);
            var source = reader.ReadToEnd();
            var bytecode = HlslCompiler.CompilePixelShader(source);
            var shader = new PixelShader();
            using var bytecodeStream = new MemoryStream(bytecode, writable: false);
            shader.SetStreamSource(bytecodeStream);
            if (shader.CanFreeze) shader.Freeze();
            return shader;
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException or Win32Exception or IOException or InvalidOperationException)
        {
            System.Diagnostics.Debug.WriteLine($"Zidimi GPU image shader unavailable: {exception.Message}");
            return null;
        }
    }
}
