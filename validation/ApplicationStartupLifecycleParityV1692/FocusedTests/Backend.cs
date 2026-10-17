using System.Windows;
using System.Windows.Media;
using RPF.Presentation;

// A C# implementation of the published backend seam; the real WebBrowser owns
// registry registration, composed dialog preflight, and disposal.
internal sealed class Backend : IBrowserBackend, IBrowserDialogBackend
{
    public event EventHandler<BrowserNavigatingEventArgs>? Navigating { add { } remove { } }
    public event EventHandler<BrowserNavigationEventArgs>? Navigated { add { } remove { } }
    public event EventHandler<BrowserNavigationEventArgs>? LoadCompleted { add { } remove { } }
    public event EventHandler? FrameChanged { add { } remove { } }
    public Func<BrowserDialogRequest, BrowserDialogResponse>? DialogHandler { get; set; }
    public Uri? Source => null;
    public bool CanGoBack => false;
    public bool CanGoForward => false;
    public object? Document => null;
    public object? ObjectForScripting { get; set; }
    public ImageSource? Frame => null;
    public int Disposals;
    public Exception? DisposeFailure;
    public void Pump() { }
    public void Navigate(BrowserNavigationRequest request) { }
    public void NavigateToStream(Stream stream) { }
    public void NavigateToString(string text) { }
    public void GoBack() { }
    public void GoForward() { }
    public void Refresh(bool noCache) { }
    public object? InvokeScript(string scriptName, object[] arguments) => null;
    public void Resize(Size size, double scale) { }
    public void SetFocus(bool focused) { }
    public void SendPointer(BrowserPointerEvent input) { }
    public bool SendKey(BrowserKeyEvent input) => false;
    public bool SendText(string text) => false;
    public bool SendWheel(BrowserWheelEvent input) => false;
    public void Dispose() { Disposals++; if (DisposeFailure is not null) throw DisposeFailure; }
}
