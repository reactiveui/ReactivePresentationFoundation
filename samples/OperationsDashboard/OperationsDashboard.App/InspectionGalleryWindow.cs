using System.Windows.Media.Imaging;
using OperationsDashboard.DataService;

namespace OperationsDashboard.App;

/// <summary>Displays offline inspection images with real image sizing and scrollable magnification.</summary>
public sealed class InspectionGalleryWindow : Window
{
    private const string PngTitleQuery = "/tEXt/{str=Title}";
    private const string JpegMakerQuery = "/app1/ifd/{ushort=271}";
    private const string TiffMakerQuery = "/ifd/{ushort=271}";
    private const string GifDelayQuery = "/grctlext/Delay";
    private const ushort InitialGifDelay = 10;
    private const ushort UpdatedGifDelay = 20;
    private readonly InspectionGallery _gallery = new();
    private readonly Image _image = new() { Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly Border _imageFrame = new() { ClipToBounds = true };
    private readonly ScrollViewer _scroll = new() { Tag = "GalleryImageViewport" };
    private readonly TextBlock _description = new() { Foreground = Brushes.Black, Margin = new Thickness(0, 8, 0, 8) };
    private readonly TextBlock _status = new() { Foreground = Brushes.Black, Margin = new Thickness(0, 8, 0, 0) };
    private readonly CheckBox _monochrome = new() { Content = "Grayscale", Foreground = Brushes.Black, Margin = new Thickness(0, 8, 6, 6), Tag = "GalleryGrayscale" };
    private readonly CheckBox _crop = new() { Content = "Center crop", Foreground = Brushes.Black, Margin = new Thickness(0, 8, 6, 6), Tag = "GalleryCrop" };
    private readonly Border _profileSwatch = new() { Width = 80, Height = 32, BorderBrush = Brushes.Black, BorderThickness = new Thickness(1), Tag = "GalleryProfileSwatch" };
    private readonly Button _templateSwatch = new() { Width = 80, Height = 32, Tag = "GalleryTemplateSwatch" };
    private readonly TextBlock _profileText = new() { Text = "Profile", FontSize = 22, Foreground = Brushes.Black, Tag = "GalleryProfileText" };
    private int _zoom = 1;
    private int _inlineBrushIndex;
    private bool _frameSizing = true;
    private bool _boundNative;
    private bool _dynamicBrushNative;
    private bool _dynamicOpacityDim;
    private bool _dynamicOpacityObjectDim;
    private bool _staticOpacityResource;
    private bool _literalOpacityResource;
    private bool _boundOpacityDim;
    private bool _dynamicTemplateNative;
    private bool _rejectBoundImage;
    private bool _selfNative;
    private bool _localProfileScope;
    private bool _localImageScope;
    private InspectionProfile? _profile;
    private BitmapDecoder? _deferredDecoder;
    private MemoryStream? _deferredStream;

    private InspectionProfile Profile => _profile ??= new InspectionProfile();

    /// <summary>Initializes an offline inspection gallery.</summary>
    public InspectionGalleryWindow()
    {
        Title = "Nexus Operations · inspection gallery";
        Width = 820;
        Height = 620;
        Background = Brushes.WhiteSmoke;
        var panel = new DockPanel { Margin = new Thickness(16) };
        var header = new StackPanel();
        header.Children.Add(new TextBlock { Text = "Inspection gallery · deterministic sample imagery", Foreground = Brushes.Black, FontSize = 22 });
        header.Children.Add(_description);
        var actions = new WrapPanel();
        AddAction(actions, "Previous image", (_, _) => Move(-1));
        AddAction(actions, "Next image", (_, _) => Move(1));
        AddAction(actions, "Color profile example", (_, _) => ShowProfileExample());
        AddAction(actions, "Color profile (CLR XAML)", (_, _) => ShowProfileExample(useClr: true));
        AddAction(actions, "Color profile (resource)", (_, _) => ShowResourceProfileExample());
        AddAction(actions, "Color profile (static)", (_, _) => ShowStaticProfileExample());
        AddAction(actions, "Color profile (content)", (_, _) => ShowContentProfileExample());
        AddAction(actions, "Color profile (checkbox)", (_, _) => ShowContentProfileExample(checkbox: true));
        AddAction(actions, "Color profile (header)", (_, _) => ShowHeaderProfileExample());
        AddAction(actions, "Color profile (custom)", (_, _) => ShowCustomProfileExample());
        AddAction(actions, "Color profile (bitmap property)", (_, _) => ShowTypedProfileExample(converted: false));
        AddAction(actions, "Color profile (converted property)", (_, _) => ShowTypedProfileExample(converted: true));
        AddAction(actions, "Color profile (fallback)", (_, _) => ShowFallbackProfileExample());
        AddAction(actions, "Color profile (signed component)", (_, _) => ShowSignedComponentProfile());
        AddAction(actions, "Color profile (semicolon resource)", (_, _) => ShowSignedComponentProfile(";"));
        AddAction(actions, "Color profile (escaped resource)", (_, _) => ShowSignedComponentProfile("%3B"));
        AddAction(actions, "Decoded bitmap", (_, _) => ShowInlineBitmap());
        AddAction(actions, "Deferred PNG", (_, _) => ShowDeferredPng());
        AddAction(actions, "Grayscale TIFF", (_, _) => ShowGrayscaleTiff());
        AddAction(actions, "Grayscale TIFF with alpha", (_, _) => ShowGrayscaleTiff(alpha: true));
        AddAction(actions, "Inverted grayscale TIFF", (_, _) => ShowInvertedGrayscaleTiff());
        AddAction(actions, "Planar RGB TIFF", (_, _) => ShowPlanarTiff());
        AddAction(actions, "Planar RGBA TIFF", (_, _) => ShowPlanarTiff(alpha: true));
        AddAction(actions, "Planar grayscale TIFF", (_, _) => ShowPlanarGrayscaleTiff());
        AddAction(actions, "PackBits TIFF", (_, _) => ShowPackBitsTiff());
        AddAction(actions, "PackBits RGBA TIFF", (_, _) => ShowPackBitsAlphaTiff());
        AddAction(actions, "PackBits planar TIFF", (_, _) => ShowPackBitsPlanarTiff());
        AddAction(actions, "Predicted TIFF", (_, _) => ShowPredictedTiff());
        AddAction(actions, "Deflate TIFF", (_, _) => ShowDeflateTiff());
        AddAction(actions, "Legacy Deflate TIFF", (_, _) => ShowDeflateTiff(legacy: true));
        AddAction(actions, "LZW TIFF", (_, _) => ShowLzwTiff());
        AddAction(actions, "LZW RGBA TIFF", (_, _) => ShowLzwTiff(rgba: true));
        AddAction(actions, "Palette TIFF", (_, _) => ShowPaletteTiff());
        AddAction(actions, "Packed palette TIFF", (_, _) => ShowPaletteTiff(packed: true));
        AddAction(actions, "Low-order palette TIFF", (_, _) => ShowLowOrderPaletteTiff());
        AddAction(actions, "Low-order grayscale TIFF", (_, _) => ShowLowOrderGrayscaleTiff());
        AddAction(actions, "Edit PNG metadata", (_, _) => ShowPngMetadataEdit());
        AddAction(actions, "Edit JPEG metadata", (_, _) => ShowExifMetadataEdit(tiff: false));
        AddAction(actions, "Edit TIFF metadata", (_, _) => ShowExifMetadataEdit(tiff: true));
        AddAction(actions, "Edit GIF timing", (_, _) => ShowGifMetadataEdit());
        AddAction(actions, "Embedded color profile", (_, _) => ShowEmbeddedProfile());
        AddAction(actions, "Resource bitmap", (_, _) => ShowResourceBitmap(dynamicResource: false));
        AddAction(actions, "Dynamic bitmap", (_, _) => ShowResourceBitmap(dynamicResource: true));
        AddAction(actions, "Color profile (brush)", (_, _) => ShowProfileBrush());
        AddAction(actions, "Color profile (scopes)", (_, _) => ShowScopedProfileBrush());
        AddAction(actions, "Image brush (scopes)", (_, _) => ShowScopedImageBrush());
        AddAction(actions, "Original image (brush)", (_, _) => ShowProfileBrush(original: true));
        AddAction(actions, "Shared image (brush)", (_, _) => ShowSharedImageBrush());
        AddAction(actions, "Dynamic image (brush)", (_, _) => ShowDynamicImageBrush());
        AddAction(actions, "Dynamic resource (brush)", (_, _) => ShowDynamicImageBrush(resource: true));
        AddAction(actions, "Dynamic opacity (brush)", (_, _) => ShowDynamicOpacityBrush());
        AddAction(actions, "Dynamic opacity (object)", (_, _) => ShowDynamicOpacityObjectBrush());
        AddAction(actions, "Static opacity (brush)", (_, _) => ShowStaticOpacityBrush());
        AddAction(actions, "Static opacity (object)", (_, _) => ShowStaticOpacityObjectBrush());
        AddAction(actions, "Literal opacity (brush)", (_, _) => ShowLiteralOpacityBrush());
        AddAction(actions, "Bound opacity (brush)", (_, _) => ShowBoundOpacityBrush());
        AddAction(actions, "Bound opacity (object)", (_, _) => ShowBoundOpacityBrush(objectBinding: true));
        AddAction(actions, "Native image (brush)", (_, _) => ShowNativeImageBrush());
        AddAction(actions, "Named resource (brush)", (_, _) => ShowNamedStaticBrush());
        AddAction(actions, "Nested image (brush)", (_, _) => ShowNestedImageBrush());
        AddAction(actions, "Cropped image (brush)", (_, _) => ShowCroppedImageBrush());
        AddAction(actions, "Color profile (tiled)", (_, _) => ShowTiledProfileBrush());
        AddAction(actions, "Color profile (inline)", (_, _) => ShowInlineProfileBrush());
        AddAction(actions, "Bound image (brush)", (_, _) => ShowBoundImageBrush());
        AddAction(actions, "Bound resource (brush)", (_, _) => ShowBoundImageBrush(resource: true));
        AddAction(actions, "Bound qualified (brush)", (_, _) => ShowQualifiedBoundImageBrush());
        AddAction(actions, "Validate bound image", (_, _) => ShowBoundValidation());
        AddAction(actions, "Self-bound image", (_, _) => ShowSelfBoundImage());
        AddAction(actions, "Color profile (template)", (_, _) => ShowTemplateProfileBrush());
        AddAction(actions, "Dynamic image (template)", (_, _) => ShowDynamicTemplateBrush());
        AddAction(actions, "Fit frame", (_, _) => SetStretch(Stretch.Uniform));
        AddAction(actions, "Fill frame", (_, _) => SetStretch(Stretch.UniformToFill));
        AddAction(actions, "Actual pixels", (_, _) => SetStretch(Stretch.None));
        AddAction(actions, "Zoom 1× / 2× / 3×", (_, _) => { _zoom = _zoom % 3 + 1; _frameSizing = false; _image.Stretch = Stretch.Uniform; RefreshSize(); });
        _monochrome.Checked += (_, _) => RefreshImage();
        _monochrome.Unchecked += (_, _) => RefreshImage();
        actions.Children.Add(_monochrome);
        _crop.Checked += (_, _) => RefreshImage();
        _crop.Unchecked += (_, _) => RefreshImage();
        actions.Children.Add(_crop);
        actions.Children.Add(_profileSwatch);
        actions.Children.Add(_templateSwatch);
        actions.Children.Add(_profileText);
        header.Children.Add(new ScrollViewer
        {
            Content = actions,
            MaxHeight = 180,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        });
        header.Children.Add(new TextBlock { Text = "Synthetic inspection data · no camera, network or files required. Scroll to inspect enlarged imagery.", Foreground = Brushes.Black, Margin = new Thickness(0, 8, 0, 8) });
        DockPanel.SetDock(header, Dock.Top);
        panel.Children.Add(header);
        DockPanel.SetDock(_status, Dock.Bottom);
        panel.Children.Add(_status);
        _imageFrame.Child = _image;
        _scroll.Content = new Border { Background = Brushes.Black, Padding = new Thickness(8), Child = _imageFrame };
        _scroll.ScrollChanged += (_, args) =>
        {
            if (_frameSizing && (args.ViewportWidthChange != 0 || args.ViewportHeightChange != 0)) RefreshSize();
        };
        panel.Children.Add(_scroll);
        Content = panel;
        Closed += (_, _) => _deferredStream?.Dispose();
        RefreshImage();
    }

    private static void AddAction(Panel panel, string text, RoutedEventHandler click)
    {
        var button = new Button { Content = new TextBlock { Text = text, Foreground = Brushes.Black }, Foreground = Brushes.Black, Background = Brushes.White, Padding = new Thickness(8), Margin = new Thickness(0, 0, 6, 6) };
        button.Click += click;
        panel.Children.Add(button);
    }

    private void Move(int offset)
    {
        _gallery.Move(offset);
        RefreshImage();
    }

    private void RefreshImage()
    {
        var original = CreateGalleryBitmap();
        BitmapSource selected = _monochrome.IsChecked == true
            ? new FormatConvertedBitmap(original, PixelFormats.Gray8, null, 0)
            : original;
        _image.Source = _crop.IsChecked == true
            ? new CroppedBitmap(selected, new Int32Rect(120, 67, 240, 135))
            : selected;
        _description.Text = $"{_gallery.SelectedIndex + 1} / {InspectionGallery.Count} · {_gallery.Title}";
        RefreshSize();
    }

    private void SetStretch(Stretch stretch)
    {
        _image.Stretch = stretch;
        _frameSizing = stretch != Stretch.None;
        _zoom = 1;
        RefreshSize();
    }

    private void ShowProfileExample(bool useClr = false)
    {
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        var profile = Profile;
        _image.Source = useClr ? profile.ClrImage : profile.Image;
        _description.Text = useClr ? "Color profile example · CLR namespace" : "Color profile example · sRGB to Adobe-compatible RGB";
        RefreshSize();
    }

    private void ShowProfileBrush(bool original = false)
    {
        var profile = Profile;
        _profileSwatch.Background = original ? profile.OriginalBrush : profile.Brush;
        _description.Text = original ? "Original image · image brush" : "Color profile example · image brush";
    }

    private void ShowScopedProfileBrush()
    {
        _localProfileScope = !_localProfileScope;
        _profileSwatch.Background = Profile.ScopedBrush(_localProfileScope);
        _description.Text = _localProfileScope ? "Color profile · local resource" : "Color profile · enclosing resource";
    }

    private void ShowScopedImageBrush()
    {
        _localImageScope = !_localImageScope;
        _profileSwatch.Background = Profile.ScopedImageBrush(_localImageScope);
        _description.Text = _localImageScope ? "Image brush · local resource" : "Image brush · enclosing resource";
    }

    private void ShowResourceProfileExample()
    {
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = Profile.ResourceImage;
        _description.Text = "Color profile example · resource arguments";
        RefreshSize();
    }

    private void ShowStaticProfileExample()
    {
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = Profile.StaticImage;
        _description.Text = "Color profile example · static arguments";
        RefreshSize();
    }

    private void ShowContentProfileExample(bool checkbox = false)
    {
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = checkbox ? Profile.CheckBoxContentImage : Profile.ContentImage;
        _description.Text = checkbox ? "Color profile example · checkbox content" : "Color profile example · button content";
        RefreshSize();
    }

    private void ShowHeaderProfileExample()
    {
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = Profile.HeaderImage;
        _description.Text = "Color profile example · group header";
        RefreshSize();
    }

    private void ShowCustomProfileExample()
    {
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = Profile.CustomImage;
        _description.Text = "Color profile example · custom property";
        RefreshSize();
    }

    private void ShowTypedProfileExample(bool converted)
    {
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = Profile.TypedCustomImage(converted);
        _description.Text = converted ? "Color profile example · converted bitmap property" : "Color profile example · bitmap property";
        RefreshSize();
    }

    private void ShowFallbackProfileExample()
    {
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = Profile.CreateFallbackImage().FallbackBitmap ?? throw new InvalidOperationException("The fallback image is unavailable.");
        _description.Text = "Color profile mismatch · format-converted fallback";
        RefreshSize();
    }

    private void ShowSignedComponentProfile(string separator = "-")
    {
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        var identity = typeof(RPF.BitmapSignedComponentFixture.SignedBitmapMarker).Assembly.GetName();
        string token = Convert.ToHexString(identity.GetPublicKeyToken() ?? throw new InvalidOperationException("The component has no public key token."));
        string component = $"{identity.Name};v{identity.Version};{token};component";
        var package = new Uri("application:///");
        string imagePart = separator == "-" ? RPF.BitmapSignedComponentFixture.SignedBitmapMarker.ImagePart : $"rpf{separator}generated-image.bmp";
        var imageUri = System.IO.Packaging.PackUriHelper.Create(package, new($"/{component}/{imagePart}", UriKind.Relative));
        var profileUri = System.IO.Packaging.PackUriHelper.Create(package, new($"/{component}/rpf{separator}generated-profile.icc", UriKind.Relative));
        var pageUri = System.IO.Packaging.PackUriHelper.Create(package, new("/gallery.xaml", UriKind.Relative));
        using var services = new System.ComponentModel.Design.ServiceContainer();
        services.AddService(typeof(System.Windows.Markup.IUriContext), new System.Windows.Markup.ParserContext { BaseUri = new Uri(pageUri, ".") });
        _image.Source = (ImageSource)new ColorConvertedBitmapExtension($"{imageUri.AbsoluteUri} {profileUri.AbsoluteUri} {profileUri.AbsoluteUri}").ProvideValue(services);
        _description.Text = "Color profile example · signed component resource";
        RefreshSize();
    }

    private void ShowInlineBitmap()
    {
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = Profile.InlineBitmap;
        _description.Text = "Image source · decoded at 80 pixels wide";
        RefreshSize();
    }

    private void ShowDeferredPng()
    {
        if (_deferredDecoder is null)
        {
            PrepareDeferredPng();
            return;
        }

        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = _deferredDecoder.Frames[0];
        _deferredDecoder = null;
        _description.Text = "Deferred decode · PNG frame displayed";
        RefreshSize();
    }

    private void PrepareDeferredPng()
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(CreateGalleryBitmap()));
        var stream = new MemoryStream();
        try
        {
            encoder.Save(stream);
            stream.Position = 0;
            _deferredDecoder = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.OnLoad);
        }
        catch
        {
            stream.Dispose();
            throw;
        }

        _deferredStream?.Dispose();
        _deferredStream = stream;
        _description.Text = "Deferred decode · PNG ready; press again to display";
    }

    private BitmapSource CreateGalleryBitmap() => BitmapSource.Create(
        InspectionGallery.Width, InspectionGallery.Height, 96, 96, PixelFormats.Bgra32, null, _gallery.CreatePixels(), InspectionGallery.Width * 4);

    private void ShowGrayscaleTiff(bool alpha = false)
    {
        byte[] bytes = Convert.FromHexString(alpha
            ? "49492A00080000000A00" +
            "000104000100000002000000" +
            "010104000100000002000000" +
            "020103000200000008000800" +
            "030103000100000001000000" +
            "060103000100000001000000" +
            "110104000100000086000000" +
            "150103000100000002000000" +
            "160104000100000002000000" +
            "170104000100000008000000" +
            "520103000100000002000000" +
            "00000000008040FF8080FF40"
            : "49492A00080000000900" +
            "000104000100000002000000" +
            "010104000100000002000000" +
            "020103000100000008000000" +
            "030103000100000001000000" +
            "060103000100000001000000" +
            "11010400010000007A000000" +
            "150103000100000001000000" +
            "160104000100000002000000" +
            "170104000100000004000000" +
            "00000000004080FF");
        using var stream = new MemoryStream(bytes);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = frame;
        _description.Text = alpha ? "Grayscale TIFF · straight alpha" : "Grayscale TIFF · four intensity levels";
        RefreshSize();
    }

    private void ShowInvertedGrayscaleTiff()
    {
        byte[] bytes = Convert.FromHexString(
            "4D4D002A000000080009" +
            "010000040000000100000002" +
            "010100040000000100000002" +
            "010200030000000100080000" +
            "010300030000000100010000" +
            "010600030000000100000000" +
            "01110004000000020000007A" +
            "011500030000000100010000" +
            "011600040000000100000001" +
            "011700040000000200000082" +
            "000000000000008A0000008C0000000200000002004080FF");
        using var stream = new MemoryStream(bytes);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = frame;
        _description.Text = "Grayscale TIFF · white is zero";
        RefreshSize();
    }

    private void ShowPlanarTiff(bool alpha = false)
    {
        byte[] bytes = Convert.FromHexString(alpha
            ? "4D4D002A00000008000B" +
            "010000040000000100000002" +
            "010100040000000100000002" +
            "010200030000000400000092" +
            "010300030000000100010000" +
            "010600030000000100020000" +
            "01110004000000080000009A" +
            "011500030000000100040000" +
            "011600040000000100000001" +
            "0117000400000008000000BA" +
            "011C00030000000100020000" +
            "015200030000000100020000" +
            "000000000008000800080008" +
            "000000DA000000DC000000DE000000E0000000E2000000E4000000E6000000E8" +
            "0000000200000002000000020000000200000002000000020000000200000002" +
            "FF00004000FF00200000FF1080FF4000"
            : "4D4D002A00000008000A" +
            "010000040000000100000002" +
            "010100040000000100000002" +
            "010200030000000300000086" +
            "010300030000000100010000" +
            "010600030000000100020000" +
            "01110004000000060000008C" +
            "011500030000000100030000" +
            "011600040000000100000001" +
            "0117000400000006000000A4" +
            "011C00030000000100020000" +
            "00000000000800080008" +
            "000000BC000000BE000000C0000000C2000000C4000000C6" +
            "000000020000000200000002000000020000000200000002" +
            "FF00004000FF00200000FF10");
        using var stream = new MemoryStream(bytes);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = frame;
        _description.Text = alpha ? "Planar TIFF · separate RGBA channels" : "Planar TIFF · separate RGB channels";
        RefreshSize();
    }

    private void ShowPlanarGrayscaleTiff()
    {
        byte[] bytes = Convert.FromHexString(
            "4D4D002A00000008000B" +
            "010000040000000100000002" +
            "010100040000000100000002" +
            "010200030000000200080008" +
            "010300030000000100010000" +
            "010600030000000100000000" +
            "011100040000000400000092" +
            "011500030000000100020000" +
            "011600040000000100000001" +
            "0117000400000004000000A2" +
            "011C00030000000100020000" +
            "015200030000000100020000" +
            "00000000" +
            "000000B2000000B4000000B6000000B8" +
            "00000002000000020000000200000002" +
            "004080FF80FF4000");
        using var stream = new MemoryStream(bytes);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = frame;
        _description.Text = "Planar TIFF · grayscale and alpha";
        RefreshSize();
    }

    private void ShowPackBitsTiff()
    {
        byte[] bytes = Convert.FromHexString(
            "49492A00080000000900" +
            "000104000100000002000000" +
            "010104000100000002000000" +
            "020103000100000008000000" +
            "030103000100000005800000" +
            "060103000100000001000000" +
            "11010400010000007A000000" +
            "150103000100000001000000" +
            "160104000100000002000000" +
            "170104000100000006000000" +
            "00000000FF00800140FF");
        using var stream = new MemoryStream(bytes);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = frame;
        _description.Text = "PackBits TIFF · compressed grayscale";
        RefreshSize();
    }

    private void ShowPackBitsAlphaTiff()
    {
        byte[] bytes = Convert.FromHexString(
            "49492A00080000000A00" +
            "000104000100000002000000" +
            "010104000100000002000000" +
            "020103000400000086000000" +
            "030103000100000005800000" +
            "060103000100000002000000" +
            "11010400020000008E000000" +
            "150103000100000004000000" +
            "160104000100000001000000" +
            "170104000200000096000000" +
            "520103000100000002000000" +
            "000000000800080008000800" +
            "9E000000A70000000900000009000000" +
            "07FF00008000FF00FF070000FF40402010FF");
        using var stream = new MemoryStream(bytes);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = frame;
        _description.Text = "PackBits TIFF · RGBA in separate strips";
        RefreshSize();
    }

    private void ShowPackBitsPlanarTiff()
    {
        byte[] bytes = Convert.FromHexString(
            "4D4D002A00000008000A" +
            "010000040000000100000002" +
            "010100040000000100000002" +
            "010200030000000300000086" +
            "010300030000000180050000" +
            "010600030000000100020000" +
            "01110004000000060000008C" +
            "011500030000000100030000" +
            "011600040000000100000001" +
            "0117000400000006000000A4" +
            "011C00030000000100020000" +
            "00000000000800080008" +
            "000000BC000000BF000000C2000000C5000000C8000000CB" +
            "000000030000000300000003000000030000000300000003" +
            "01FF000100400100FF01002001000001FF10");
        using var stream = new MemoryStream(bytes);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = frame;
        _description.Text = "PackBits TIFF · planar RGB strips";
        RefreshSize();
    }

    private void ShowPredictedTiff()
    {
        byte[] bytes = Convert.FromHexString(
            "4D4D002A00000008000B" +
            "010000040000000100000002" +
            "010100040000000100000002" +
            "010200030000000300000092" +
            "010300030000000180050000" +
            "010600030000000100020000" +
            "011100040000000600000098" +
            "011500030000000100030000" +
            "011600040000000100000001" +
            "0117000400000006000000B0" +
            "011C00030000000100020000" +
            "013D00030000000100020000" +
            "00000000000800080008" +
            "000000C8000000CB000000CE000000D1000000D4000000D7" +
            "000000030000000300000003000000030000000300000003" +
            "01FF010100400100FF01002001000001FF11");
        using var stream = new MemoryStream(bytes);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = frame;
        _description.Text = "TIFF predictor · horizontal differences";
        RefreshSize();
    }

    private void ShowDeflateTiff(bool legacy = false)
    {
        const int CompressionValueOffset = 54;
        const ushort LegacyDeflate = 32_946;
        byte[] bytes = Convert.FromHexString(
            "49492A00080000000900" +
            "000104000100000002000000" +
            "010104000100000002000000" +
            "020103000100000008000000" +
            "030103000100000008000000" +
            "060103000100000001000000" +
            "11010400010000007A000000" +
            "150103000100000001000000" +
            "160104000100000002000000" +
            "17010400010000000C000000" +
            "00000000789C637068F80F0002C301C0");
        if (legacy)
        {
            System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(CompressionValueOffset), LegacyDeflate);
        }

        using var stream = new MemoryStream(bytes);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = frame;
        _description.Text = legacy ? "Legacy Deflate TIFF · compressed grayscale" : "Deflate TIFF · compressed grayscale";
        RefreshSize();
    }

    private void ShowLzwTiff(bool rgba = false)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Assets", rgba ? "lzw-rgba.tiff" : "lzw-reference.tiff");
        using var stream = File.OpenRead(path);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = frame;
        _description.Text = rgba ? "LZW TIFF · multi-strip RGBA" : "LZW TIFF · independently encoded grayscale";
        RefreshSize();
    }

    private void ShowPaletteTiff(bool packed = false)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Assets", packed ? "palette4-lzw.tiff" : "palette-lzw.tiff");
        using var stream = File.OpenRead(path);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = frame;
        _description.Text = packed ? "Palette TIFF · packed 4-bit indices" : "Palette TIFF · 256 indexed colors";
        RefreshSize();
    }

    private void ShowLowOrderPaletteTiff()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Assets", "palette4-low-raw.tiff");
        using var stream = File.OpenRead(path);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = frame;
        _description.Text = "Palette TIFF · low-order-first packed indices";
        RefreshSize();
    }

    private void ShowLowOrderGrayscaleTiff()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Assets", "gray8-low-lzw.tiff");
        using var stream = File.OpenRead(path);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = frame;
        _description.Text = "Grayscale TIFF · low-order-first LZW strips";
        RefreshSize();
    }

    private void ShowPngMetadataEdit()
    {
        var metadata = new BitmapMetadata("png");
        metadata.SetQuery(PngTitleQuery, "Pending");
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(CreateGalleryBitmap(), null, metadata, null));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        long length = stream.Length;
        stream.Position = 0;
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnDemand);
        var writer = decoder.Frames[0].CreateInPlaceBitmapMetadataWriter();
        if (writer is null)
        {
            _description.Text = "PNG metadata · in-place editing unavailable";
            return;
        }

        writer.SetQuery(PngTitleQuery, "Checked");
        if (!writer.TrySave() || stream.Length != length)
        {
            _description.Text = "PNG metadata · in-place save did not succeed";
            return;
        }

        stream.Position = 0;
        var updated = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = updated;
        _description.Text = (updated.Metadata as BitmapMetadata)?.GetQuery(PngTitleQuery) is "Checked"
            ? "PNG metadata · Pending → Checked in place"
            : "PNG metadata · saved title could not be read";
        RefreshSize();
    }

    private void ShowExifMetadataEdit(bool tiff)
    {
        string format = tiff ? "TIFF" : "JPEG";
        string query = tiff ? TiffMakerQuery : JpegMakerQuery;
        var metadata = new BitmapMetadata(tiff ? "tiff" : "jpg");
        metadata.SetQuery(query, "Contoso");
        BitmapEncoder encoder = tiff ? new TiffBitmapEncoder() : new JpegBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(CreateGalleryBitmap(), null, metadata, null));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        long length = stream.Length;
        stream.Position = 0;
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnDemand);
        var original = decoder.Frames[0];
        byte[] originalPixels = ReadBgraPixels(original);
        var writer = original.CreateInPlaceBitmapMetadataWriter();
        if (writer is null)
        {
            _description.Text = $"{format} metadata · in-place editing unavailable";
            return;
        }

        writer.SetQuery(query, "Nexus01");
        if (!writer.TrySave() || stream.Length != length)
        {
            _description.Text = $"{format} metadata · in-place save did not succeed";
            return;
        }

        stream.Position = 0;
        var updated = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = updated;
        _description.Text = (updated.Metadata as BitmapMetadata)?.GetQuery(query) is "Nexus01" && originalPixels.SequenceEqual(ReadBgraPixels(updated))
            ? $"{format} metadata · Contoso → Nexus01 in place"
            : $"{format} metadata · saved image could not be verified";
        RefreshSize();
    }

    private static byte[] ReadBgraPixels(BitmapSource source)
    {
        int stride = checked(source.PixelWidth * 4);
        var pixels = new byte[checked(stride * source.PixelHeight)];
        new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0).CopyPixels(pixels, stride, 0);
        return pixels;
    }

    private void ShowGifMetadataEdit()
    {
        var metadata = new BitmapMetadata("gif");
        metadata.SetQuery(GifDelayQuery, InitialGifDelay);
        var encoder = new GifBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(CreateGalleryBitmap(), null, metadata, null));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        long length = stream.Length;
        stream.Position = 0;
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnDemand);
        var original = decoder.Frames[0];
        byte[] originalPixels = ReadBgraPixels(original);
        var writer = original.CreateInPlaceBitmapMetadataWriter();
        if (writer is null)
        {
            _description.Text = "GIF timing · in-place editing unavailable";
            return;
        }

        writer.SetQuery(GifDelayQuery, UpdatedGifDelay);
        if (!writer.TrySave() || stream.Length != length)
        {
            _description.Text = "GIF timing · in-place save did not succeed";
            return;
        }

        stream.Position = 0;
        var updated = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = updated;
        _description.Text = (updated.Metadata as BitmapMetadata)?.GetQuery(GifDelayQuery) is ushort delay && delay == UpdatedGifDelay &&
            originalPixels.SequenceEqual(ReadBgraPixels(updated))
            ? "GIF timing · 100 ms → 200 ms in place"
            : "GIF timing · saved image could not be verified";
        RefreshSize();
    }

    private void ShowEmbeddedProfile()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Assets", "embedded-profile.png");
        using var stream = File.OpenRead(path);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad).Frames[0];
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = frame;
        var contexts = frame.ColorContexts;
        if (contexts is { Count: > 0 })
        {
            using var profile = contexts[0].OpenProfileStream();
            using var copy = new MemoryStream();
            profile.CopyTo(copy);
            _description.Text = $"Embedded profile · {contexts.Count} context, {copy.Length} bytes";
        }
        else
        {
            _description.Text = "Embedded profile · no color context found";
        }

        RefreshSize();
    }

    private void ShowResourceBitmap(bool dynamicResource)
    {
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        var profile = Profile;
        if (dynamicResource) profile.UseNativeSharedImage();
        _image.Source = dynamicResource ? profile.DynamicBitmap : profile.StaticBitmap;
        _description.Text = dynamicResource ? "Image source · dynamic resource replaced" : "Image source · shared static resource";
        RefreshSize();
    }

    private void ShowTiledProfileBrush()
    {
        _profileSwatch.Background = Profile.TiledBrush;
        _description.Text = "Color profile example · tiled image brush";
    }

    private void ShowSharedImageBrush()
    {
        _profileSwatch.Background = Profile.SharedImageBrush;
        _description.Text = "Shared image resource · decoded at 80 × 45 pixels";
    }

    private void ShowDynamicImageBrush(bool resource = false)
    {
        _dynamicBrushNative = !_dynamicBrushNative;
        _profileSwatch.Resources["BrushPicture"] = Profile.DynamicBrushImage(_dynamicBrushNative);
        _profileSwatch.Background = resource ? Profile.DynamicResourceBrush : Profile.DynamicImageBrush;
        _description.Text = _dynamicBrushNative ? "Dynamic image brush · full-size image" : "Dynamic image brush · decoded image";
    }

    private void ShowDynamicOpacityBrush()
    {
        _dynamicOpacityDim = !_dynamicOpacityDim;
        _profileSwatch.Resources["BrushOpacity"] = _dynamicOpacityDim ? Profile.Resources["DimBrushOpacity"] : 1.0;
        _profileSwatch.Background = Profile.DynamicOpacityBrush;
        _description.Text = _dynamicOpacityDim ? "Image brush · 35% opacity" : "Image brush · 100% opacity";
    }

    private void ShowDynamicOpacityObjectBrush()
    {
        _dynamicOpacityObjectDim = !_dynamicOpacityObjectDim;
        _profileSwatch.Resources["BrushOpacity"] = _dynamicOpacityObjectDim ? Profile.Resources["DimBrushOpacity"] : 1.0;
        _profileSwatch.Background = Profile.DynamicOpacityObjectBrush;
        _description.Text = _dynamicOpacityObjectDim ? "Image brush · dynamic opacity object, 35%" : "Image brush · dynamic opacity object, 100%";
    }

    private void ShowStaticOpacityObjectBrush()
    {
        _profileSwatch.Background = Profile.StaticOpacityObjectBrush;
        _description.Text = "Image brush · static opacity object";
    }

    private void ShowStaticOpacityBrush()
    {
        _staticOpacityResource = !_staticOpacityResource;
        _profileSwatch.Background = _staticOpacityResource ? Profile.StaticOpacityBrush : Profile.InlineStaticOpacityBrush;
        _description.Text = _staticOpacityResource ? "Image brush · keyed static opacity" : "Image brush · inline static opacity";
    }

    private void ShowLiteralOpacityBrush()
    {
        _literalOpacityResource = !_literalOpacityResource;
        _profileSwatch.Background = _literalOpacityResource ? Profile.LiteralOpacityBrush : Profile.ObjectOpacityBrush;
        _description.Text = _literalOpacityResource ? "Image brush · literal opacity" : "Image brush · numeric opacity object";
    }

    private void ShowBoundOpacityBrush(bool objectBinding = false)
    {
        _boundOpacityDim = !_boundOpacityDim;
        Profile.BrushOpacityValue = _boundOpacityDim ? 0.35 : 1.0;
        _profileSwatch.Background = objectBinding ? Profile.ObjectBoundOpacityBrush : Profile.BoundOpacityBrush;
        _description.Text = _boundOpacityDim ? "Bound image brush · 35% opacity" : "Bound image brush · 100% opacity";
    }

    private void ShowNativeImageBrush()
    {
        _profileSwatch.Background = Profile.NativeImageBrush;
        _description.Text = "Shared image resource · preserve native pixel format";
    }

    private void ShowNamedStaticBrush()
    {
        _profileSwatch.Background = Profile.NamedStaticBrush;
        _description.Text = "Image brush · named static resource key";
    }

    private void ShowNestedImageBrush()
    {
        _profileSwatch.Background = Profile.NestedImageBrush;
        _description.Text = "Nested bitmap · 80 pixels wide, rotated 180°";
    }

    private void ShowCroppedImageBrush()
    {
        _profileSwatch.Background = Profile.CroppedImageBrush;
        _description.Text = "Nested bitmap · center crop decoded at 80 pixels wide";
    }

    private void ShowInlineProfileBrush()
    {
        var profile = Profile;
        var (brush, description) = _inlineBrushIndex switch
        {
            0 => (profile.InlineBrush, "border background"),
            1 => (profile.InlinePanelBrush, "grid background"),
            2 => (profile.InlineControlBrush, "button background"),
            3 => (profile.InlineControlBorderBrush, "button border"),
            4 => (profile.InlineCanvasBrush, "canvas background"),
            5 => (profile.InlineCheckBoxBrush, "check box background"),
            6 => (profile.InlineCheckBoxBorderBrush, "check box border"),
            7 => (profile.InlineTextBrush, "text foreground"),
            8 => (profile.InlineControlForegroundBrush, "control foreground"),
            _ => (profile.InlineTextBackgroundBrush, "text background"),
        };
        bool textBackground = _inlineBrushIndex == 9;
        _inlineBrushIndex = (_inlineBrushIndex + 1) % 10;
        _profileSwatch.Background = brush;
        _profileText.Foreground = textBackground ? Brushes.Black : brush;
        _profileText.Background = textBackground ? brush : Brushes.Transparent;
        _description.Text = $"Color profile example · inline {description}";
    }

    private void ShowBoundImageBrush(bool resource = false)
    {
        _boundNative = !_boundNative;
        Profile.SetBoundImage(_boundNative);
        _profileSwatch.Background = resource ? Profile.BoundResourceBrush : Profile.BoundImageBrush;
        _description.Text = _boundNative ? "Bound image brush · full-size image" : "Bound image brush · decoded image";
    }

    private void ShowQualifiedBoundImageBrush()
    {
        _boundNative = !_boundNative;
        Profile.SetBoundImage(_boundNative);
        _profileSwatch.Background = Profile.QualifiedBoundImageBrush;
        _description.Text = _boundNative ? "Qualified bound image brush · full-size image" : "Qualified bound image brush · decoded image";
    }

    private void ShowBoundValidation()
    {
        _rejectBoundImage = !_rejectBoundImage;
        Profile.SetBoundValidation(_rejectBoundImage);
        _profileSwatch.Background = Profile.BoundImageBrush;
        _description.Text = System.Windows.Controls.Validation.GetHasError(Profile.BoundImageBrush)
            ? "Bound image brush · image exceeds preview size"
            : "Bound image brush · validation passed";
    }

    private void ShowSelfBoundImage()
    {
        _selfNative = !_selfNative;
        Profile.SetSelfBoundImage(_selfNative);
        _image.Source = Profile.SelfBoundImage;
        _description.Text = _selfNative ? "Self-bound Freezable · full-size image" : "Self-bound Freezable · decoded image";
        RefreshSize();
    }

    private void ShowTemplateProfileBrush()
    {
        _templateSwatch.DataContext = Profile;
        _templateSwatch.Resources["TemplatePicture"] = Profile.StaticBitmap;
        _templateSwatch.Template = Profile.BrushTemplate;
        _ = _templateSwatch.ApplyTemplate();
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        var receiver = _templateSwatch.Template.FindName("TemplateCustomResource", _templateSwatch) as InspectionImageReceiver;
        _image.Source = receiver?.TemplatePicture ?? throw new InvalidOperationException("The template profile image is unavailable.");
        _description.Text = "Color profile example · template image and brush";
        RefreshSize();
    }

    private void ShowDynamicTemplateBrush()
    {
        _dynamicTemplateNative = !_dynamicTemplateNative;
        _templateSwatch.Resources["TemplateBrushPicture"] = Profile.DynamicBrushImage(_dynamicTemplateNative);
        if (!ReferenceEquals(_templateSwatch.Template, Profile.DynamicBrushTemplate))
        {
            _templateSwatch.Template = Profile.DynamicBrushTemplate;
            _ = _templateSwatch.ApplyTemplate();
        }

        _description.Text = _dynamicTemplateNative ? "Dynamic template brush · full-size image" : "Dynamic template brush · decoded image";
    }

    private void RefreshSize()
    {
        var bitmap = _image.Source as BitmapSource ?? throw new InvalidOperationException("The gallery image is unavailable.");
        _scroll.HorizontalScrollBarVisibility = _frameSizing ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
        _scroll.VerticalScrollBarVisibility = _frameSizing ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
        _imageFrame.Width = _frameSizing && _scroll.ViewportWidth > 16 ? _scroll.ViewportWidth - 16 : bitmap.Width * _zoom;
        _imageFrame.Height = _frameSizing && _scroll.ViewportHeight > 16 ? _scroll.ViewportHeight - 16 : bitmap.Height * _zoom;
        var sizing = _frameSizing ? (_image.Stretch == Stretch.Uniform ? "fit frame" : "fill frame") : _image.Stretch == Stretch.None ? "actual pixels" : $"zoom {_zoom}×";
        _status.Text = $"Image {bitmap.PixelWidth} × {bitmap.PixelHeight} · {(_monochrome.IsChecked == true ? "Gray8" : "BGRA32")} · {sizing}";
    }
}
