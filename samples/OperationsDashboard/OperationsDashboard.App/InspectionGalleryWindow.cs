using System.Windows.Media.Imaging;
using OperationsDashboard.DataService;

namespace OperationsDashboard.App;

/// <summary>Displays offline inspection images with real image sizing and scrollable magnification.</summary>
public sealed class InspectionGalleryWindow : Window
{
    private readonly InspectionGallery _gallery = new();
    private readonly Image _image = new() { Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly Border _imageFrame = new() { ClipToBounds = true };
    private readonly ScrollViewer _scroll = new();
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
        AddAction(actions, "Decoded bitmap", (_, _) => ShowInlineBitmap());
        AddAction(actions, "Color profile (brush)", (_, _) => ShowProfileBrush());
        AddAction(actions, "Original image (brush)", (_, _) => ShowProfileBrush(original: true));
        AddAction(actions, "Shared image (brush)", (_, _) => ShowSharedImageBrush());
        AddAction(actions, "Native image (brush)", (_, _) => ShowNativeImageBrush());
        AddAction(actions, "Nested image (brush)", (_, _) => ShowNestedImageBrush());
        AddAction(actions, "Cropped image (brush)", (_, _) => ShowCroppedImageBrush());
        AddAction(actions, "Color profile (tiled)", (_, _) => ShowTiledProfileBrush());
        AddAction(actions, "Color profile (inline)", (_, _) => ShowInlineProfileBrush());
        AddAction(actions, "Color profile (template)", (_, _) => ShowTemplateProfileBrush());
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
        header.Children.Add(actions);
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
        var original = BitmapSource.Create(InspectionGallery.Width, InspectionGallery.Height, 96, 96, PixelFormats.Bgra32, null, _gallery.CreatePixels(), InspectionGallery.Width * 4);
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
        var profile = new InspectionProfile();
        _image.Source = useClr ? profile.ClrImage : profile.Image;
        _description.Text = useClr ? "Color profile example · CLR namespace" : "Color profile example · sRGB to Adobe-compatible RGB";
        RefreshSize();
    }

    private void ShowProfileBrush(bool original = false)
    {
        var profile = new InspectionProfile();
        _profileSwatch.Background = original ? profile.OriginalBrush : profile.Brush;
        _description.Text = original ? "Original image · image brush" : "Color profile example · image brush";
    }

    private void ShowInlineBitmap()
    {
        _monochrome.IsChecked = false;
        _crop.IsChecked = false;
        _image.Source = new InspectionProfile().InlineBitmap;
        _description.Text = "Image source · decoded at 80 pixels wide";
        RefreshSize();
    }

    private void ShowTiledProfileBrush()
    {
        _profileSwatch.Background = new InspectionProfile().TiledBrush;
        _description.Text = "Color profile example · tiled image brush";
    }

    private void ShowSharedImageBrush()
    {
        _profileSwatch.Background = new InspectionProfile().SharedImageBrush;
        _description.Text = "Shared image resource · decoded at 80 × 45 pixels";
    }

    private void ShowNativeImageBrush()
    {
        _profileSwatch.Background = new InspectionProfile().NativeImageBrush;
        _description.Text = "Shared image resource · preserve native pixel format";
    }

    private void ShowNestedImageBrush()
    {
        _profileSwatch.Background = new InspectionProfile().NestedImageBrush;
        _description.Text = "Nested bitmap · 80 pixels wide, rotated 180°";
    }

    private void ShowCroppedImageBrush()
    {
        _profileSwatch.Background = new InspectionProfile().CroppedImageBrush;
        _description.Text = "Nested bitmap · center crop decoded at 80 pixels wide";
    }

    private void ShowInlineProfileBrush()
    {
        var profile = new InspectionProfile();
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

    private void ShowTemplateProfileBrush()
    {
        _templateSwatch.Template = new InspectionProfile().BrushTemplate;
        _ = _templateSwatch.ApplyTemplate();
        _description.Text = "Color profile example · template image brush";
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
