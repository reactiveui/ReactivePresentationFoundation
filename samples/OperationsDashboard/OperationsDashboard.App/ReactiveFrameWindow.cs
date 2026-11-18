using RPF.Core;
using RPF.Rendering;
using RPF.Rendering.Skia;
using System.Windows.Media.Imaging;

namespace OperationsDashboard.App;

/// <summary>Renders and saves a frame whose geometry comes from a reactive property.</summary>
internal sealed class ReactiveFrameWindow : Window
{
    private readonly ReactiveProperty<float> _widthProperty = new("Width", 80, static value => value >= 0 && float.IsFinite(value));
    private readonly ReactivePropertyStore _properties = new();
    private readonly SkiaFrameRenderer _renderer = new();
    private readonly Image _preview = new() { Width = 480, Height = 240, Stretch = Stretch.None, HorizontalAlignment = HorizontalAlignment.Left };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
    private byte[] _frame = [];

    /// <summary>Initializes the frame, preview and save controls.</summary>
    internal ReactiveFrameWindow()
    {
        Title = "Reactive frame";
        Width = 560;
        Height = 470;
        Background = Brushes.White;
        Foreground = Brushes.Black;
        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = "Reactive property and PNG frame", FontSize = 20, Margin = new Thickness(0, 0, 0, 8) });
        panel.Children.Add(_preview);
        var change = new Button { Content = "Change frame width", Margin = new Thickness(0, 8, 0, 0) };
        change.Click += (_, _) =>
        {
            _properties.SetValue(_widthProperty, CurrentWidth == 220 ? 120 : 220);
            RenderFrame();
        };
        panel.Children.Add(change);
        panel.Children.Add(new TextBlock { Text = "PNG path", Margin = new Thickness(0, 8, 0, 0) });
        OutputPath = new TextBox { Text = Path.Combine(Path.GetTempPath(), "rpf-reactive-frame.png") };
        panel.Children.Add(OutputPath);
        var save = new Button { Content = "Save PNG", Margin = new Thickness(0, 8, 0, 0) };
        save.Click += (_, _) => SaveFrame();
        panel.Children.Add(save);
        panel.Children.Add(_status);
        Content = panel;
        _properties.SetValue(_widthProperty, 220);
        RenderFrame();
    }

    /// <summary>Gets the current reactive width.</summary>
    internal float CurrentWidth => _properties.GetValue(_widthProperty);

    /// <summary>Gets the selected output path control.</summary>
    internal TextBox OutputPath { get; }

    /// <summary>Gets the current encoded frame.</summary>
    internal byte[] Frame => _frame;

    /// <summary>Gets the rendered preview.</summary>
    internal Image Preview => _preview;

    /// <summary>Gets the current rendering or save status.</summary>
    internal string StatusText => _status.Text;

    /// <summary>Renders the current state and loads the resulting PNG into the preview.</summary>
    private void RenderFrame()
    {
        _frame = _renderer.RenderPng(480, 240, new(24, 28, 36, 255),
            [new FrameRectangle(32, 32, CurrentWidth, 80, new(75, 180, 210, 255)),
             new FrameRectangle(100, 80, 240, 100, new(190, 90, 160, 180))]);
        using var stream = new MemoryStream(_frame, writable: false);
        _preview.Source = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        _status.Text = $"{_renderer.BackendName} frame · width {CurrentWidth}";
    }

    /// <summary>Saves the current PNG and reports a path or file error.</summary>
    private void SaveFrame()
    {
        try
        {
            var path = Path.GetFullPath(OutputPath.Text);
            File.WriteAllBytes(path, _frame);
            _status.Text = $"Saved {path}";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            _status.Text = $"Could not save PNG: {error.Message}";
        }
    }
}
