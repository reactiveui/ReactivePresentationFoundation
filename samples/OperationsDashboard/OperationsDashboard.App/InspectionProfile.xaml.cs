using System.Windows.Resources;

[assembly: AssemblyAssociatedContentFile("Assets/profile-gradient.bmp")]
[assembly: AssemblyAssociatedContentFile("Assets/sRGB-v2-nano.icc")]
[assembly: AssemblyAssociatedContentFile("Assets/AdobeCompat-v2.icc")]

namespace OperationsDashboard.App;

/// <summary>Loads the gallery's color-profile image from compiled XAML.</summary>
public partial class InspectionProfile : UserControl
{
    /// <summary>Initializes the profile image.</summary>
    public InspectionProfile() => InitializeComponent();

    /// <summary>Gets the converted image for the gallery.</summary>
    public ImageSource Image => ProfileImage.Source ?? throw new InvalidOperationException("The converted profile image is unavailable.");

    /// <summary>Gets the image loaded through the CLR namespace form.</summary>
    public ImageSource ClrImage => ClrProfileImage.Source ?? throw new InvalidOperationException("The CLR namespace profile image is unavailable.");

    /// <summary>Gets the decoded bitmap from an Image.Source property element.</summary>
    public ImageSource InlineBitmap => InlineBitmapHost.Source ?? throw new InvalidOperationException("The inline bitmap is unavailable.");

    /// <summary>Gets the bitmap from a static resource reference.</summary>
    public ImageSource StaticBitmap => StaticBitmapHost.Source ?? throw new InvalidOperationException("The static bitmap is unavailable.");

    /// <summary>Gets the bitmap from a dynamic resource reference.</summary>
    public ImageSource DynamicBitmap => DynamicBitmapHost.Source ?? throw new InvalidOperationException("The dynamic bitmap is unavailable.");

    /// <summary>Replaces the shared image resource with the full-size bitmap.</summary>
    public void UseNativeSharedImage() => Resources["SharedImage"] = Resources["NativeImage"];

    /// <summary>Gets the compiled image-brush resource.</summary>
    public ImageBrush Brush => (ImageBrush)Resources["ProfileBrush"];

    /// <summary>Gets the image-brush resource loaded from a relative URI.</summary>
    public ImageBrush OriginalBrush => (ImageBrush)Resources["OriginalBrush"];

    /// <summary>Gets the image brush using a shared bitmap resource.</summary>
    public ImageBrush SharedImageBrush => (ImageBrush)Resources["SharedImageBrush"];

    /// <summary>Gets the image brush preserving its bitmap's native pixel format.</summary>
    public ImageBrush NativeImageBrush => (ImageBrush)Resources["NativeImageBrush"];

    /// <summary>Gets the image brush containing a nested bitmap declaration.</summary>
    public ImageBrush NestedImageBrush => (ImageBrush)Resources["NestedImageBrush"];

    /// <summary>Gets the image brush with a cropped bitmap source.</summary>
    public ImageBrush CroppedImageBrush => (ImageBrush)Resources["CroppedImageBrush"];

    /// <summary>Gets the tiled color-converted image-brush resource.</summary>
    public ImageBrush TiledBrush => (ImageBrush)Resources["TiledBrush"];

    /// <summary>Gets the inline color-converted image brush.</summary>
    public ImageBrush InlineBrush => (ImageBrush)(InlineBrushHost.Background ?? throw new InvalidOperationException("The inline profile brush is unavailable."));

    /// <summary>Gets the inline panel background brush.</summary>
    public ImageBrush InlinePanelBrush => (ImageBrush)(InlinePanelHost.Background ?? throw new InvalidOperationException("The inline panel brush is unavailable."));

    /// <summary>Gets the inline control background brush.</summary>
    public ImageBrush InlineControlBrush => (ImageBrush)(InlineControlHost.Background ?? throw new InvalidOperationException("The inline control brush is unavailable."));

    /// <summary>Gets the inline control border brush.</summary>
    public ImageBrush InlineControlBorderBrush => (ImageBrush)(InlineControlHost.BorderBrush ?? throw new InvalidOperationException("The inline control border brush is unavailable."));

    /// <summary>Gets the inline text foreground brush.</summary>
    public ImageBrush InlineTextBrush => (ImageBrush)InlineTextHost.Foreground;

    /// <summary>Gets the inline text background brush.</summary>
    public ImageBrush InlineTextBackgroundBrush => (ImageBrush)InlineTextHost.Background;

    /// <summary>Gets the inline control foreground brush.</summary>
    public ImageBrush InlineControlForegroundBrush => (ImageBrush)InlineControlHost.Foreground;

    /// <summary>Gets the inline canvas background brush.</summary>
    public ImageBrush InlineCanvasBrush => (ImageBrush)(InlineCanvasHost.Background ?? throw new InvalidOperationException("The inline canvas brush is unavailable."));

    /// <summary>Gets the inline check box background brush.</summary>
    public ImageBrush InlineCheckBoxBrush => (ImageBrush)(InlineCheckBoxHost.Background ?? throw new InvalidOperationException("The inline check box brush is unavailable."));

    /// <summary>Gets the inline check box border brush.</summary>
    public ImageBrush InlineCheckBoxBorderBrush => (ImageBrush)(InlineCheckBoxHost.BorderBrush ?? throw new InvalidOperationException("The inline check box border brush is unavailable."));

    /// <summary>Gets the template containing inline image brushes.</summary>
    public ControlTemplate BrushTemplate => (ControlTemplate)Resources["TemplateBrush"];
}
