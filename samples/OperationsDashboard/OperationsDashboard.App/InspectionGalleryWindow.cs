using System.Windows.Media.Imaging;
using OperationsDashboard.DataService;

namespace OperationsDashboard.App;

/// <summary>Displays offline inspection images with real image sizing and scrollable magnification.</summary>
public sealed class InspectionGalleryWindow : Window
{
    private readonly InspectionGallery _gallery = new();
    private readonly Image _image = new() { Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Left };
    private readonly TextBlock _description = new() { Foreground = Brushes.Black, Margin = new Thickness(0, 8, 0, 8) };
    private readonly TextBlock _status = new() { Foreground = Brushes.Black, Margin = new Thickness(0, 8, 0, 0) };
    private readonly CheckBox _monochrome = new() { Content = "Grayscale", Foreground = Brushes.Black, Margin = new Thickness(0, 8, 6, 6), Tag = "GalleryGrayscale" };
    private readonly CheckBox _crop = new() { Content = "Center crop", Foreground = Brushes.Black, Margin = new Thickness(0, 8, 6, 6), Tag = "GalleryCrop" };
    private int _zoom = 1;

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
        AddAction(actions, "Fit frame", (_, _) => SetStretch(Stretch.Uniform));
        AddAction(actions, "Fill frame", (_, _) => SetStretch(Stretch.UniformToFill));
        AddAction(actions, "Actual pixels", (_, _) => SetStretch(Stretch.None));
        AddAction(actions, "Zoom 1× / 2× / 3×", (_, _) => { _zoom = _zoom % 3 + 1; _image.Stretch = Stretch.Uniform; RefreshSize(); });
        _monochrome.Checked += (_, _) => RefreshImage();
        _monochrome.Unchecked += (_, _) => RefreshImage();
        actions.Children.Add(_monochrome);
        _crop.Checked += (_, _) => RefreshImage();
        _crop.Unchecked += (_, _) => RefreshImage();
        actions.Children.Add(_crop);
        header.Children.Add(actions);
        header.Children.Add(new TextBlock { Text = "Synthetic inspection data · no camera, network or files required. Scroll to inspect enlarged imagery.", Foreground = Brushes.Black, Margin = new Thickness(0, 8, 0, 8) });
        DockPanel.SetDock(header, Dock.Top);
        panel.Children.Add(header);
        DockPanel.SetDock(_status, Dock.Bottom);
        panel.Children.Add(_status);
        panel.Children.Add(new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = new Border { Background = Brushes.Black, Padding = new Thickness(8), Child = _image },
        });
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
        if (stretch == Stretch.None) _zoom = 1;
        RefreshSize();
    }

    private void RefreshSize()
    {
        var bitmap = _image.Source as BitmapSource ?? throw new InvalidOperationException("The gallery image is unavailable.");
        _image.Width = bitmap.PixelWidth * _zoom;
        _image.Height = (bitmap.PixelHeight + (_image.Stretch == Stretch.None ? 0 : 60)) * _zoom;
        _status.Text = $"Image {bitmap.PixelWidth} × {bitmap.PixelHeight} · {(_monochrome.IsChecked == true ? "Gray8" : "BGRA32")} · {_image.Stretch} · zoom {_zoom}×";
    }
}
