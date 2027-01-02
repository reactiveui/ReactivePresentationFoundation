using System.Windows.Resources;

[assembly: AssemblyAssociatedContentFile("Assets/profile-gradient.bmp")]
[assembly: AssemblyAssociatedContentFile("Assets/profile,gradient.bmp")]
[assembly: AssemblyAssociatedContentFile("Assets/embedded-profile.png")]
[assembly: AssemblyAssociatedContentFile("Assets/sRGB-v2-nano.icc")]
[assembly: AssemblyAssociatedContentFile("Assets/AdobeCompat-v2.icc")]
[assembly: AssemblyAssociatedContentFile("Assets/CGATS001Compat-synthetic-bidirectional.icc")]

namespace OperationsDashboard.App;

/// <summary>Loads the gallery's color-profile image from compiled XAML.</summary>
public partial class InspectionProfile : UserControl
{
    /// <summary>Identifies the image used by the bound brush example.</summary>
    public static readonly DependencyProperty PictureProperty = DependencyProperty.Register(nameof(Picture), typeof(ImageSource), typeof(InspectionProfile));

    /// <summary>Identifies the opacity used by the bound brush example.</summary>
    public static readonly DependencyProperty BrushOpacityValueProperty = DependencyProperty.Register(nameof(BrushOpacityValue), typeof(double), typeof(InspectionProfile));

    private readonly ImageSource _initialBoundImage;
    private readonly ImageBrush _dynamicImageBrush;
    private readonly ImageBrush _dynamicResourceBrush;
    private readonly ImageBrush _dynamicOpacityBrush;
    private readonly ImageBrush _dynamicOpacityObjectBrush;
    private readonly InspectionSelfImage _selfImage = new();

    /// <summary>Initializes the profile image.</summary>
    public InspectionProfile()
    {
        InitializeComponent();
        _dynamicImageBrush = (ImageBrush)(DynamicBrushHost.Background ?? throw new InvalidOperationException("The dynamic brush is unavailable."));

        // Microsoft WPF keeps a compiled resource tied to its dictionary after removal, so only a copy can look up resources elsewhere.
        _dynamicResourceBrush = ((ImageBrush)Resources["DynamicResourceBrush"]).Clone();
        _dynamicOpacityBrush = (ImageBrush)(DynamicOpacityBrushHost.Background ?? throw new InvalidOperationException("The dynamic opacity brush is unavailable."));
        _dynamicOpacityObjectBrush = (ImageBrush)(DynamicOpacityObjectHost.Background ?? throw new InvalidOperationException("The dynamic opacity object brush is unavailable."));
        DynamicBrushHost.Background = null;
        DynamicOpacityBrushHost.Background = null;
        DynamicOpacityObjectHost.Background = null;
        Resources.Remove("DynamicResourceBrush");
        _initialBoundImage = (ImageSource)Resources["SharedImage"];
        System.Windows.Data.BindingOperations.SetBinding(_selfImage, InspectionSelfImage.OutputProperty,
            new System.Windows.Data.Binding(nameof(InspectionSelfImage.Input)) { RelativeSource = System.Windows.Data.RelativeSource.Self });
        _selfImage.Input = _initialBoundImage;
        Picture = _initialBoundImage;
        BrushOpacityValue = 1.0;
        DataContext = this;
        BoundBrushHost.DataContext = this;
    }

    /// <summary>Gets or sets the current image for the bound brush.</summary>
    public ImageSource Picture { get => (ImageSource)GetValue(PictureProperty); set => SetValue(PictureProperty, value); }

    /// <summary>Gets or sets the opacity for the bound brush.</summary>
    public double BrushOpacityValue { get => (double)GetValue(BrushOpacityValueProperty); set => SetValue(BrushOpacityValueProperty, value); }

    /// <summary>Selects the initial or full-size image for the bound brush.</summary>
    /// <param name="native">Whether to select the full-size image.</param>
    public void SetBoundImage(bool native) => Picture = native ? (ImageSource)Resources["NativeImage"] : _initialBoundImage;

    /// <summary>Gets the image projected by a Freezable's self binding.</summary>
    public ImageSource SelfBoundImage => _selfImage.Output ?? throw new InvalidOperationException("The self-bound image is unavailable.");

    /// <summary>Changes the source property of the self-bound Freezable.</summary>
    /// <param name="native">Whether to select the full-size image.</param>
    public void SetSelfBoundImage(bool native) => _selfImage.Input = native ? (ImageSource)Resources["NativeImage"] : _initialBoundImage;

    /// <summary>Enables or clears the image-size validation example.</summary>
    /// <param name="reject">Whether to reject the full-size image.</param>
    public void SetBoundValidation(bool reject)
    {
        var binding = System.Windows.Data.BindingOperations.GetBinding(BoundImageBrush, ImageBrush.ImageSourceProperty)
            ?? throw new InvalidOperationException("The brush binding is unavailable.");
        var rule = binding.ValidationRules.OfType<InspectionImageRule>().Single();
        rule.RejectFullSize = reject;
        SetBoundImage(reject);
    }

    /// <summary>Gets the converted image for the gallery.</summary>
    public ImageSource Image => ProfileImage.Source ?? throw new InvalidOperationException("The converted profile image is unavailable.");

    /// <summary>Gets the image loaded through the CLR namespace form.</summary>
    public ImageSource ClrImage => ClrProfileImage.Source ?? throw new InvalidOperationException("The CLR namespace profile image is unavailable.");

    /// <summary>Gets the image whose color-conversion arguments come from a resource.</summary>
    public ImageSource ResourceImage => ResourceProfileImage.Source ?? throw new InvalidOperationException("The resource profile image is unavailable.");

    /// <summary>Gets the image whose color-conversion arguments come from a static member.</summary>
    public ImageSource StaticImage => StaticProfileImage.Source ?? throw new InvalidOperationException("The static profile image is unavailable.");

    /// <summary>Gets the converted image stored as button content.</summary>
    public ImageSource ContentImage => (ImageSource)ContentProfileHost.Content;

    /// <summary>Gets the converted image stored as checkbox content.</summary>
    public ImageSource CheckBoxContentImage => (ImageSource)CheckBoxProfileHost.Content;

    /// <summary>Gets the converted image stored as a group header.</summary>
    public ImageSource HeaderImage => HeaderProfileHost.Header as ImageSource ?? throw new InvalidOperationException("The header profile image is unavailable.");

    /// <summary>Gets the converted image held by an application-defined property.</summary>
    public ImageSource CustomImage => CustomProfileHost.Picture ?? throw new InvalidOperationException("The custom profile image is unavailable.");

    /// <summary>Gets an image from a bitmap-typed application property.</summary>
    /// <param name="converted">Whether to use the specific converted bitmap property.</param>
    /// <returns>The image held by the selected property.</returns>
    public ImageSource TypedCustomImage(bool converted) => (converted ? TypedProfileHost.ConvertedPicture : TypedProfileHost.BitmapPicture)
        ?? throw new InvalidOperationException("The typed custom profile image is unavailable.");

    /// <summary>Creates a profile-mismatch example with compatible image properties.</summary>
    /// <returns>The loaded fallback example.</returns>
    public InspectionImageReceiver CreateFallbackImage() => (InspectionImageReceiver)((DataTemplate)Resources["FallbackImageTemplate"]).LoadContent();

    /// <summary>Gets the template whose specific property cannot accept the fallback image.</summary>
    public DataTemplate IncompatibleFallbackTemplate => (DataTemplate)Resources["IncompatibleFallbackTemplate"];

    /// <summary>Gets the decoded bitmap from an Image.Source property element.</summary>
    public ImageSource InlineBitmap => InlineBitmapHost.Source ?? throw new InvalidOperationException("The inline bitmap is unavailable.");

    /// <summary>Gets the bitmap from a static resource reference.</summary>
    public ImageSource StaticBitmap => StaticBitmapHost.Source ?? throw new InvalidOperationException("The static bitmap is unavailable.");

    /// <summary>Gets the bitmap from a dynamic resource reference.</summary>
    public ImageSource DynamicBitmap => DynamicBitmapHost.Source ?? throw new InvalidOperationException("The dynamic bitmap is unavailable.");

    /// <summary>Replaces the shared image resource with the full-size bitmap.</summary>
    public void UseNativeSharedImage() => Resources["SharedImage"] = Resources["NativeImage"];

    /// <summary>Selects an image for the dynamic image brushes.</summary>
    /// <param name="native">Whether to select the full-size image.</param>
    /// <returns>The selected image resource.</returns>
    public ImageSource DynamicBrushImage(bool native) => native ? (ImageSource)Resources["NativeImage"] : _initialBoundImage;

    /// <summary>Gets the compiled image-brush resource.</summary>
    public ImageBrush Brush => (ImageBrush)Resources["ProfileBrush"];

    /// <summary>Gets the brush whose arguments come from its own or an enclosing resource scope.</summary>
    /// <param name="local">Whether to select the locally shadowed arguments.</param>
    /// <returns>The scoped image brush.</returns>
    public ImageBrush ScopedBrush(bool local) => (ImageBrush)((local ? LocalScopeBrushHost.Background : ParentScopeBrushHost.Background)
        ?? throw new InvalidOperationException("The scoped image brush is unavailable."));

    /// <summary>Gets an image brush using a local or enclosing bitmap resource.</summary>
    /// <param name="local">Whether to select the locally shadowed bitmap.</param>
    /// <returns>The scoped image brush.</returns>
    public ImageBrush ScopedImageBrush(bool local) => (ImageBrush)((local ? LocalScopedImageHost.Background : ParentScopedImageHost.Background)
        ?? throw new InvalidOperationException("The scoped bitmap brush is unavailable."));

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

    /// <summary>Gets the inline brush with a named static-resource key.</summary>
    public ImageBrush NamedStaticBrush => (ImageBrush)(NamedStaticBrushHost.Background ?? throw new InvalidOperationException("The named static brush is unavailable."));

    /// <summary>Gets the inline brush whose image source is bound.</summary>
    public ImageBrush BoundImageBrush => (ImageBrush)(BoundBrushHost.Background ?? throw new InvalidOperationException("The bound brush is unavailable."));

    /// <summary>Gets the inline brush with an owner-qualified image-source binding.</summary>
    public ImageBrush QualifiedBoundImageBrush => (ImageBrush)(QualifiedBoundBrushHost.Background ?? throw new InvalidOperationException("The qualified bound brush is unavailable."));

    /// <summary>Gets the inline image brush with a dynamic resource.</summary>
    public ImageBrush DynamicImageBrush => _dynamicImageBrush;

    /// <summary>Gets the keyed image brush with a dynamic resource.</summary>
    public ImageBrush DynamicResourceBrush => _dynamicResourceBrush;

    /// <summary>Gets the image brush with dynamically resolved opacity.</summary>
    public ImageBrush DynamicOpacityBrush => _dynamicOpacityBrush;

    /// <summary>Gets the image brush with a dynamic opacity resource object.</summary>
    public ImageBrush DynamicOpacityObjectBrush => _dynamicOpacityObjectBrush;

    /// <summary>Gets the keyed brush with static opacity.</summary>
    public ImageBrush StaticOpacityBrush => (ImageBrush)Resources["StaticOpacityBrush"];

    /// <summary>Gets the keyed brush with a static opacity resource object.</summary>
    public ImageBrush StaticOpacityObjectBrush => (ImageBrush)Resources["StaticOpacityObjectBrush"];

    /// <summary>Gets the inline brush with static opacity.</summary>
    public ImageBrush InlineStaticOpacityBrush => (ImageBrush)(StaticOpacityBrushHost.Background ?? throw new InvalidOperationException("The static opacity brush is unavailable."));

    /// <summary>Gets the keyed brush with literal property-element opacity.</summary>
    public ImageBrush LiteralOpacityBrush => (ImageBrush)Resources["LiteralOpacityBrush"];

    /// <summary>Gets the inline brush with a numeric opacity object.</summary>
    public ImageBrush ObjectOpacityBrush => (ImageBrush)(ObjectOpacityBrushHost.Background ?? throw new InvalidOperationException("The numeric opacity brush is unavailable."));

    /// <summary>Gets the image brush with bound opacity.</summary>
    public ImageBrush BoundOpacityBrush => (ImageBrush)(BoundOpacityBrushHost.Background ?? throw new InvalidOperationException("The bound opacity brush is unavailable."));

    /// <summary>Gets the image brush with an opacity binding object.</summary>
    public ImageBrush ObjectBoundOpacityBrush => (ImageBrush)(ObjectBoundOpacityBrushHost.Background ?? throw new InvalidOperationException("The object-bound opacity brush is unavailable."));

    /// <summary>Gets the bound image brush declared as a resource.</summary>
    public ImageBrush BoundResourceBrush => (ImageBrush)(BoundResourceBrushHost.Background ?? throw new InvalidOperationException("The bound resource brush is unavailable."));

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

    /// <summary>Gets the template containing a dynamic-resource image brush.</summary>
    public ControlTemplate DynamicBrushTemplate => (ControlTemplate)Resources["DynamicBrushTemplate"];
}

/// <summary>Supplies the gallery's static color-conversion arguments.</summary>
public static class InspectionImageValues
{
    /// <summary>Gets the image and color profile paths.</summary>
    public static string Arguments => "Assets/profile-gradient.bmp Assets/sRGB-v2-nano.icc Assets/AdobeCompat-v2.icc";
}

/// <summary>Holds an image and projects it through a binding to itself.</summary>
public sealed class InspectionSelfImage : Freezable
{
    /// <summary>Identifies the source image.</summary>
    public static readonly DependencyProperty InputProperty = DependencyProperty.Register(nameof(Input), typeof(ImageSource), typeof(InspectionSelfImage));

    /// <summary>Identifies the projected image.</summary>
    public static readonly DependencyProperty OutputProperty = DependencyProperty.Register(nameof(Output), typeof(ImageSource), typeof(InspectionSelfImage));

    /// <summary>Gets or sets the source image.</summary>
    public ImageSource? Input { get => (ImageSource?)GetValue(InputProperty); set => SetValue(InputProperty, value); }

    /// <summary>Gets the projected image.</summary>
    public ImageSource? Output => (ImageSource?)GetValue(OutputProperty);

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new InspectionSelfImage();
}

/// <summary>Passes images through while counting binding conversions for the gallery.</summary>
public sealed class InspectionImageConverter : System.Windows.Data.IValueConverter
{
    /// <summary>Gets the number of conversions performed.</summary>
    public int Calls { get; private set; }

    /// <inheritdoc/>
    public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
    {
        Calls++;
        return value;
    }

    /// <inheritdoc/>
    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => System.Windows.Data.Binding.DoNothing;
}

/// <summary>Accepts image values and counts target-update validation calls.</summary>
public sealed class InspectionImageRule : System.Windows.Controls.ValidationRule
{
    /// <summary>Gets the number of validations performed.</summary>
    public int Calls { get; private set; }

    /// <summary>Gets or sets whether full-size images are rejected.</summary>
    public bool RejectFullSize { get; set; }

    /// <inheritdoc/>
    public override System.Windows.Controls.ValidationResult Validate(object value, System.Globalization.CultureInfo cultureInfo)
    {
        Calls++;
        return RejectFullSize && value is System.Windows.Media.Imaging.BitmapSource { PixelWidth: > 80 }
            ? new System.Windows.Controls.ValidationResult(false, "Image exceeds the preview size.")
            : System.Windows.Controls.ValidationResult.ValidResult;
    }
}
