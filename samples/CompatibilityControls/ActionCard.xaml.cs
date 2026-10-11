using System.Windows;
using System.Windows.Controls;

namespace CompatibilityControls;

public partial class ActionCard : UserControl
{
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(ActionCard), new FrameworkPropertyMetadata("Action"));

    public static readonly DependencyProperty ActionTextProperty = DependencyProperty.Register(
        nameof(ActionText), typeof(string), typeof(ActionCard), new FrameworkPropertyMetadata("Request"));

    public static readonly RoutedEvent ActionRequestedEvent = EventManager.RegisterRoutedEvent(
        nameof(ActionRequested), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ActionCard));

    public ActionCard()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public event RoutedEventHandler ActionRequested
    {
        add => AddHandler(ActionRequestedEvent, value);
        remove => RemoveHandler(ActionRequestedEvent, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string ActionText
    {
        get => (string)GetValue(ActionTextProperty);
        set => SetValue(ActionTextProperty, value);
    }

    public int LoadedCount { get; private set; }

    public int UnloadedCount { get; private set; }

    public void RequestAction() => RaiseEvent(new RoutedEventArgs(ActionRequestedEvent, this));

    public bool VerifyContract(string title, string actionText) =>
        ActionTitle.Text == title && ActionButton.Content as string == actionText &&
        ReferenceEquals(FindName(nameof(ActionButton)), ActionButton) &&
        ReferenceEquals(ActionTitle.Foreground, Resources["CardForeground"]);

    private void OnRequest(object sender, RoutedEventArgs e) => RequestAction();

    private void OnLoaded(object sender, RoutedEventArgs e) => LoadedCount++;

    private void OnUnloaded(object sender, RoutedEventArgs e) => UnloadedCount++;
}
