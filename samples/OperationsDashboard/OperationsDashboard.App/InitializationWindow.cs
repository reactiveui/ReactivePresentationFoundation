// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
namespace OperationsDashboard.App;

/// <summary>Shows actual initialization callbacks for a C# tree and compiled XAML templates.</summary>
internal sealed class InitializationWindow : Window
{
    private readonly List<string> _normalOrder = [];
    private readonly TextBlock _normalTranscript = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _compiledTranscript = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _applicationTranscript = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
    private readonly TextBlock _summary = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) };
    private bool _coherent = true;

    /// <summary>Builds the tree while observing its real initialization events.</summary>
    internal InitializationWindow()
    {
        Title = "Initialization lifecycle";
        Width = 760;
        Height = 500;
        Background = Brushes.White;
        Foreground = Brushes.Black;
        var panel = new StackPanel { Margin = new Thickness(20) };
        var border = new Border { BorderBrush = Brushes.Black, BorderThickness = new Thickness(1), Padding = new Thickness(10) };
        var content = new ContentControl();
        var leaf = new TextBlock { Text = "A C# content tree" };
        Observe(leaf, "leaf");
        Observe(content, "content");
        Observe(border, "border");
        Observe(panel, "panel");
        Observe(this, "window");
        content.Content = leaf;
        border.Child = content;
        panel.Children.Add(border);
        Compiled = new FrameworkInitializationVisualSample.CompiledView();
        var template = (DataTemplate)Compiled.Resources["ReadyRow"];
        FirstTemplate = (TextBlock)template.LoadContent();
        SecondTemplate = (TextBlock)template.LoadContent();
        panel.Children.Add(new TextBlock { Text = "Initialization lifecycle", FontSize = 22, Margin = new Thickness(0, 12, 0, 8) });
        panel.Children.Add(_normalTranscript);
        panel.Children.Add(Compiled);
        panel.Children.Add(FirstTemplate);
        panel.Children.Add(SecondTemplate);
        panel.Children.Add(_compiledTranscript);
        panel.Children.Add(_applicationTranscript);
        panel.Children.Add(_summary);
        Content = panel;
        Compiled.Unloaded += (_, _) => CompiledUnloaded = true;
        Closed += (_, _) => ClosedCallbacks++;
        Loaded += (_, _) =>
        {
            LoadedSawInitialized = IsInitialized && panel.IsInitialized && border.IsInitialized && content.IsInitialized && leaf.IsInitialized;
            var application = Application.Current;
            ApplicationCurrentStable = application is not null && ReferenceEquals(application, Application.Current);
            ApplicationCurrentOwnsMainWindow = application is not null && ReferenceEquals(application.MainWindow, Owner);
            ApplicationCurrentSharesDispatcher = application is not null && ReferenceEquals(application.Dispatcher, Dispatcher);
            _applicationTranscript.Text = $"Application.Current: available and stable: {ApplicationCurrentStable}; owner is main window: {ApplicationCurrentOwnsMainWindow}; shared dispatcher: {ApplicationCurrentSharesDispatcher}";
            _compiledTranscript.Text = "Compiled Initialized: " + string.Join(" > ", Compiled.InitializationOrder);
            var wpfOrder = _normalOrder.SequenceEqual(["content", "leaf", "border", "panel", "window"]) &&
                Compiled.InitializationOrder.SequenceEqual(["CompiledLeaf", "CompiledPanel", "compiled root", "TemplateLeaf", "TemplateLeaf"]);
            _summary.Text = $"Matches native WPF order: {wpfOrder}; callbacks saw initialized state: {_coherent && Compiled.ObservedInitialized}; loaded tree initialized: {LoadedSawInitialized}; independent templates: {!ReferenceEquals(FirstTemplate, SecondTemplate)}";
        };
    }

    internal IReadOnlyList<string> NormalOrder => _normalOrder;
    internal bool CallbacksSawInitialized => _coherent;
    internal bool LoadedSawInitialized { get; private set; }
    internal bool ApplicationCurrentStable { get; private set; }
    internal bool ApplicationCurrentOwnsMainWindow { get; private set; }
    internal bool ApplicationCurrentSharesDispatcher { get; private set; }
    internal bool CompiledUnloaded { get; private set; }
    internal int ClosedCallbacks { get; private set; }
    internal FrameworkInitializationVisualSample.CompiledView Compiled { get; }
    internal TextBlock FirstTemplate { get; }
    internal TextBlock SecondTemplate { get; }

    private void Observe(FrameworkElement element, string name)
    {
        element.Initialized += (_, args) =>
        {
            _coherent &= element.IsInitialized && ReferenceEquals(args, EventArgs.Empty);
            _normalOrder.Add(name);
            _normalTranscript.Text = "C# Initialized: " + string.Join(" > ", _normalOrder);
        };
    }
}
