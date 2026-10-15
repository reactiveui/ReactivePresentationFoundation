using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using RPF.Presentation;

internal static class FixtureRunner
{
    private static int Main()
    {
        TextServices.Measurer = new TextMeasurer();
        PresentationRuntime.HostFactory = new HostFactory();
        var app = new DesktopMenuSample.App();
        PresentationRuntime.ActivateApplication(app);
        app.InitializeComponent();
        var window = new DesktopMenuSample.MainWindow();
        window.Show();
        var menu = (Menu)((DockPanel)window.Content!).Children[0];
        var file = (MenuItem)menu.Items[0]!;
        var headerText = ((TextBlock)((ContentControl)file.VisualChildren[0]).VisualChildren[0]).Text;
        var headerTemplateBinding = headerText == "File";
        var implicitStyle = file.Padding.Left == 8 && file.Padding.Top == 4;
        file.IsSubmenuOpen = true;
        var created = window.OwnedWindows.Count == 1;
        Activate((MenuItem)file.Items[0]!);
        var newDashboard = window.Status.Text == "New dashboard" && !file.IsSubmenuOpen && window.OwnedWindows.Count == 0;
        file.IsSubmenuOpen = true;
        var recent = (MenuItem)file.Items[1]!;
        recent.IsSubmenuOpen = true;
        var nested = window.OwnedWindows[0].OwnedWindows.Count == 1;
        Activate((MenuItem)recent.Items[0]!);
        var sensors = window.Status.Text == "Factory sensors" && window.OwnedWindows.Count == 0;
        var view = (MenuItem)menu.Items[1]!;
        view.IsSubmenuOpen = true;
        var toggle = (MenuItem)view.Items[0]!;
        Activate(toggle);
        var checkedEvent = !toggle.IsChecked && window.Status.Visibility == Visibility.Collapsed && view.IsSubmenuOpen;
        var theme = (MenuItem)view.Items[2]!;
        theme.IsSubmenuOpen = true;
        Activate(window.DarkTheme);
        var darkSelected = window.DarkTheme.IsChecked && !window.LightTheme.IsChecked;
        view.IsSubmenuOpen = true;
        theme.IsSubmenuOpen = true;
        Activate(window.LightTheme);
        view.IsSubmenuOpen = true;
        theme.IsSubmenuOpen = true;
        Activate(window.LightTheme);
        var radioChoices = darkSelected && window.LightTheme.IsChecked && !window.DarkTheme.IsChecked && !view.IsSubmenuOpen;
        window.Close();
        var closed = !view.IsSubmenuOpen && window.OwnedWindows.Count == 0;
        Console.WriteLine(JsonSerializer.Serialize(new { created, newDashboard, nested, sensors, checkedEvent, closed, radioChoices, headerTemplateBinding, implicitStyle, generatedAppResources = app.Resources.ContainsKey(typeof(MenuItem)) }));
        return created && newDashboard && nested && sensors && checkedEvent && closed && radioChoices && headerTemplateBinding && implicitStyle ? 0 : 1;
    }

    private static void Activate(MenuItem item) => item.RaiseEvent(new KeyEventArgs(Key.Enter) { RoutedEvent = UIElement.KeyDownEvent, Source = item });

    private sealed class TextMeasurer : ITextMeasurer
    {
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }

    private sealed class HostFactory : IPresentationHostFactory
    {
        public IWindowHost Create(Window window) => new Host();
    }

    private sealed class Host : IPopupWindowHost
    {
        public bool IsOpen { get; private set; }
        public bool Topmost { get; set; }
        public Point ClientOrigin => default;
        public Rect WorkArea => new(0, 0, 2000, 2000);
        public void ConfigurePopup(Rect bounds, bool activate) { }
        public void Show() => IsOpen = true;
        public void Pump() { }
        public void Invalidate() { }
        public void Dispose() => IsOpen = false;
    }
}
