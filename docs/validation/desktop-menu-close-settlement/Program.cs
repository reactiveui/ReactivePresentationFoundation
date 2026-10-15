using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RPF.Presentation;

PresentationRuntime.HostFactory = new TestHostFactory();
TextServices.Measurer = new TestMeasurer();
var menu = new Menu();
var header = new MenuItem { Header = "File" };
header.Items.Add(new MenuItem { Header = "Open" });
menu.Items.Add(header);
var owner = new Window { Content = menu };
owner.Show();
header.IsSubmenuOpen = true;
var original = new InvalidOperationException("original reopen callback failure");
var callbacks = 0;
RoutedEventHandler closed = (_, _) => { callbacks++; header.IsSubmenuOpen = true; throw original; };
header.SubmenuClosed += closed;
Exception? observed = null;
try { header.IsSubmenuOpen = false; }
catch (Exception failure) { observed = failure; }
var propertyOpen = header.IsSubmenuOpen;
var actualSurfaces = owner.OwnedWindows.Count;
var coherent = propertyOpen == (actualSurfaces == 1);
var preserved = ReferenceEquals(observed, original);
Console.WriteLine(JsonSerializer.Serialize(new { coherent, preserved, callbacks, propertyOpen, actualSurfaces, header.IsHighlighted }));
header.SubmenuClosed -= closed;
header.IsSubmenuOpen = false;
owner.Close();
return coherent && preserved ? 0 : 1;

sealed class TestMeasurer : ITextMeasurer
{
    public Size Measure(string text, double fontSize) => new(text.Length * fontSize / 2, fontSize);
}
sealed class TestHostFactory : IPresentationHostFactory
{
    public IWindowHost Create(Window window) => new TestHost();
}
sealed class TestHost : IPopupWindowHost
{
    public bool IsOpen { get; private set; }
    public bool Topmost { get; set; }
    public Point ClientOrigin => default;
    public Rect WorkArea => new(0, 0, 1000, 1000);
    public void ConfigurePopup(Rect bounds, bool activate) { }
    public void Show() => IsOpen = true;
    public void Pump() { }
    public void Invalidate() { }
    public void Dispose() => IsOpen = false;
}
