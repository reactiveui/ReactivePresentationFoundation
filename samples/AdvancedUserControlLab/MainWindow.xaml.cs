// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Threading;

namespace AdvancedUserControlLab;

/// <summary>Hosts independent advanced controls and deterministic WPF/RPF parity automation.</summary>
public partial class MainWindow : Window, INotifyPropertyChanged
{
    /// <summary>The stable receipt prefix.</summary>
    private const string ReceiptPrefix = "RPF_ADVANCED_USER_CONTROL_RECEIPT";

    /// <summary>The inherited scope used by every control in the workspace.</summary>
    private const string WorkspaceScope = "main-scope";

    /// <summary>The inherited scope supplied by the reparenting destination.</summary>
    private const string AlternateScope = "alternate-scope";

    /// <summary>A temporary ancestor scope used to verify live inheritance propagation.</summary>
    private const string UpdatedScope = "updated-scope";

    /// <summary>A temporary local scope used to verify inheritance shadowing.</summary>
    private const string LocalScope = "local-scope";

    /// <summary>The deliberately over-range current value.</summary>
    private const double UpperProbe = 125D;

    /// <summary>The deliberately under-range current value.</summary>
    private const double LowerProbe = -5D;

    /// <summary>The expected upper coerced value.</summary>
    private const double UpperBoundary = 100D;

    /// <summary>The final primary binding-source value.</summary>
    private const double FinalPrimaryProgress = 72D;

    /// <summary>The comparison tolerance for progress.</summary>
    private const double ProgressTolerance = 0.001D;

    /// <summary>The expected route count after two requests.</summary>
    private const int ExpectedRouteCount = 2;

    /// <summary>Prevents overlapping scenario runs.</summary>
    private bool _running;

    /// <summary>Tracks the primary card's current host.</summary>
    private bool _primaryInLeftHost = true;

    /// <summary>Stores whether the progress binding survived the upper current value.</summary>
    private bool _bindingAfterUpperCurrent;

    /// <summary>Stores whether the progress binding survived the lower current value.</summary>
    private bool _bindingAfterLowerCurrent;

    /// <summary>Stores the primary heading.</summary>
    private string _primaryHeading = "Primary control";

    /// <summary>Stores the primary detail.</summary>
    private string _primaryDetail = "Independent dependency-property source";

    /// <summary>Stores the primary progress.</summary>
    private double _primaryProgress = 17D;

    /// <summary>Stores the secondary heading.</summary>
    private string _secondaryHeading = "Secondary control";

    /// <summary>Stores the secondary detail.</summary>
    private string _secondaryDetail = "Unaffected isolation witness";

    /// <summary>Stores the secondary progress.</summary>
    private double _secondaryProgress = 33D;

    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;
        WorkspaceRoot.AddHandler(AdvancedCard.PreviewActionRequestedEvent, new RoutedEventHandler(OnPreviewActionRequested));
        WorkspaceRoot.AddHandler(AdvancedCard.ActionRequestedEvent, new RoutedEventHandler(OnActionRequested), true);
        Loaded += OnLoaded;
    }

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets the primary heading.</summary>
    public string PrimaryHeading { get => _primaryHeading; private set => SetField(ref _primaryHeading, value); }

    /// <summary>Gets the primary detail.</summary>
    public string PrimaryDetail { get => _primaryDetail; private set => SetField(ref _primaryDetail, value); }

    /// <summary>Gets the primary progress.</summary>
    public double PrimaryProgress { get => _primaryProgress; private set => SetField(ref _primaryProgress, value); }

    /// <summary>Gets the secondary heading.</summary>
    public string SecondaryHeading { get => _secondaryHeading; private set => SetField(ref _secondaryHeading, value); }

    /// <summary>Gets the secondary detail.</summary>
    public string SecondaryDetail { get => _secondaryDetail; private set => SetField(ref _secondaryDetail, value); }

    /// <summary>Gets the secondary progress.</summary>
    public double SecondaryProgress { get => _secondaryProgress; private set => SetField(ref _secondaryProgress, value); }

    /// <summary>Gets or sets the parent preview callback count.</summary>
    private int PreviewCount { get; set; }

    /// <summary>Gets or sets the handled parent bubble callback count.</summary>
    private int BubbleCount { get; set; }

    /// <summary>Gets or sets whether parent event arguments preserved source identity.</summary>
    private bool RouteIdentityMatched { get; set; } = true;

    /// <summary>Gets whether deterministic automation was requested.</summary>
    /// <returns>Whether the full scenario should run.</returns>
    private static bool ShouldRunFullScenario()
    {
        foreach (var argument in Environment.GetCommandLineArgs())
        {
            if (string.Equals(argument, "--full", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return string.Equals(Environment.GetEnvironmentVariable("RPF_ADVANCED_USER_CONTROL_SCENARIO"), "full", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Resolves the optional receipt output path.</summary>
    /// <returns>The requested path, or null.</returns>
    private static string? GetReceiptPath()
    {
        var path = Environment.GetEnvironmentVariable("RPF_ADVANCED_USER_CONTROL_RECEIPT_PATH");
        if (!string.IsNullOrWhiteSpace(path))
        {
            return path;
        }

        const string Prefix = "--receipt=";
        foreach (var argument in Environment.GetCommandLineArgs())
        {
            if (argument.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            {
                return argument[Prefix.Length..];
            }
        }

        return null;
    }

    /// <summary>Gets whether automation should close after writing its receipt.</summary>
    /// <returns>Whether the process should exit.</returns>
    private static bool ShouldExitAfterReceipt()
    {
        foreach (var argument in Environment.GetCommandLineArgs())
        {
            if (string.Equals(argument, "--exit-after-receipt", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Writes the receipt when an output path was requested.</summary>
    /// <param name="receipt">The completed receipt.</param>
    /// <returns>The asynchronous file operation.</returns>
    private static async Task WriteReceiptAsync(string receipt)
    {
        var path = GetReceiptPath();
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        await System.IO.File.WriteAllTextAsync(path, receipt);
    }

    /// <summary>Runs deterministic automation after the first layout.</summary>
    /// <param name="sender">The loaded window.</param>
    /// <param name="args">The routed event.</param>
    private async void OnLoaded(object sender, RoutedEventArgs args)
    {
        Loaded -= OnLoaded;
        if (!ShouldRunFullScenario())
        {
            return;
        }

        await RunFullScenarioAsync();
    }

    /// <summary>Runs deterministic automation from the visible command.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private async void OnRunFullScenario(object sender, RoutedEventArgs args) => await RunFullScenarioAsync();

    /// <summary>Runs the reusable-control scenario and publishes a stable receipt.</summary>
    /// <returns>The asynchronous operation.</returns>
    private async Task RunFullScenarioAsync()
    {
        if (_running)
        {
            return;
        }

        _running = true;
        string receipt;
        try
        {
            receipt = await CreateReceiptAsync();
        }
        catch (Exception exception)
        {
            receipt = $"{ReceiptPrefix} FAIL | {exception.GetType().Name}: {exception.Message}";
        }
        finally
        {
            _running = false;
        }

        FullScenarioStatus.Text = receipt;
        await WriteReceiptAsync(receipt);
        CloseAfterReceiptIfRequested();
    }

    /// <summary>Executes coercion, validation, binding, routing, namescope, inheritance, reparenting, and isolation checks.</summary>
    /// <returns>The stable receipt.</returns>
    private async Task<string> CreateReceiptAsync()
    {
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var secondaryRevision = SecondaryCard.Revision;
        var secondaryParent = SecondaryCard.Parent;
        var scopeRules = ExerciseScopeRules();

        var bindingBeforeCurrent = System.Windows.Data.BindingOperations.GetBindingExpression(PrimaryCard, AdvancedCard.ProgressProperty) is not null;
        var progressRules = ExerciseProgressRules();
        var bindingAfterCurrent = System.Windows.Data.BindingOperations.GetBindingExpression(PrimaryCard, AdvancedCard.ProgressProperty) is not null;

        PrimaryHeading = "Primary updated";
        PrimaryDetail = "Binding source replaced the current value";
        PrimaryProgress = FinalPrimaryProgress;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var progressAfterSource = PrimaryCard.Progress;
        var bindingAfterSource = System.Windows.Data.BindingOperations.GetBindingExpression(PrimaryCard, AdvancedCard.ProgressProperty) is not null;

        PrimaryCard.RequestAction();
        ReparentPrimaryCard();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var bindingAfterReparent = System.Windows.Data.BindingOperations.GetBindingExpression(PrimaryCard, AdvancedCard.ProgressProperty) is not null;
        PrimaryCard.RequestAction();

        var primaryPass = VerifyPrimary(progressRules, scopeRules);
        var secondaryPass = VerifySecondary(secondaryParent);
        var namescopePass = FindName("HeadingText") is null && FindName("ProgressMeter") is null;
        var eventsPass = VerifyEvents();
        var isolated = secondaryRevision == SecondaryCard.Revision && secondaryPass;
        var passed = primaryPass && secondaryPass && namescopePass && eventsPass && isolated;

        return string.Join(" | ", new[]
        {
            $"{ReceiptPrefix} {(passed ? "PASS" : "FAIL")}",
            $"primary={primaryPass}",
            $"secondary={secondaryPass}",
            $"coercion={progressRules.CoercionPass}",
            $"validation={progressRules.ValidationPass}",
            $"events={eventsPass}",
            $"namescopes={namescopePass}",
            $"attached={scopeRules.CompiledPass}",
            $"scope-lifecycle={scopeRules.LifecyclePass}",
            $"inherited={AdvancedCard.GetScopeLabel(PrimaryCard) == AlternateScope}",
            $"reparented={ReferenceEquals(PrimaryCard.Parent, PrimaryRightHost)}",
            $"isolated={isolated}",
            $"primary-contract={PrimaryCard.DescribeContract()}",
            $"binding-stages={bindingBeforeCurrent}/{_bindingAfterUpperCurrent}/{_bindingAfterLowerCurrent}/{bindingAfterCurrent}/{bindingAfterSource}/{bindingAfterReparent}",
            $"progress-after-source={progressAfterSource.ToString(System.Globalization.CultureInfo.InvariantCulture)}",
        });
    }

    /// <summary>Exercises dependency-property validation and coercion.</summary>
    /// <returns>The two rule results.</returns>
    private (bool CoercionPass, bool ValidationPass) ExerciseProgressRules()
    {
        PrimaryCard.SetCurrentProgress(UpperProbe);
        _bindingAfterUpperCurrent = System.Windows.Data.BindingOperations.GetBindingExpression(PrimaryCard, AdvancedCard.ProgressProperty) is not null;
        var upper = Math.Abs(PrimaryCard.Progress - UpperBoundary) < ProgressTolerance;
        PrimaryCard.SetCurrentProgress(LowerProbe);
        _bindingAfterLowerCurrent = System.Windows.Data.BindingOperations.GetBindingExpression(PrimaryCard, AdvancedCard.ProgressProperty) is not null;
        var lower = Math.Abs(PrimaryCard.Progress) < ProgressTolerance;
        return (upper && lower, RejectsInvalidProgress());
    }

    /// <summary>Exercises compiled attached values, inheritance propagation, local shadowing, and clearing.</summary>
    /// <returns>The attached-property rule results.</returns>
    private (bool CompiledPass, bool LifecyclePass) ExerciseScopeRules()
    {
        var compiled = AdvancedCard.GetScopeLabel(WorkspaceRoot) == WorkspaceScope &&
            AdvancedCard.GetScopeLabel(PrimaryCard) == WorkspaceScope && AdvancedCard.GetScopeLabel(SecondaryCard) == WorkspaceScope;

        AdvancedCard.SetScopeLabel(SecondaryCard, LocalScope);
        var localShadow = AdvancedCard.GetScopeLabel(SecondaryCard) == LocalScope;
        AdvancedCard.SetScopeLabel(WorkspaceRoot, UpdatedScope);
        var ancestorUpdate = AdvancedCard.GetScopeLabel(PrimaryCard) == UpdatedScope &&
            AdvancedCard.GetScopeLabel(SecondaryCard) == LocalScope;
        SecondaryCard.ClearValue(AdvancedCard.ScopeLabelProperty);
        var clearRestored = AdvancedCard.GetScopeLabel(SecondaryCard) == UpdatedScope;
        AdvancedCard.SetScopeLabel(WorkspaceRoot, WorkspaceScope);
        var reset = AdvancedCard.GetScopeLabel(PrimaryCard) == WorkspaceScope &&
            AdvancedCard.GetScopeLabel(SecondaryCard) == WorkspaceScope;

        return (compiled, localShadow && ancestorUpdate && clearRestored && reset);
    }

    /// <summary>Checks the final primary control state.</summary>
    /// <param name="progressRules">The dependency-property rule results.</param>
    /// <param name="scopeRules">The attached-property rule results.</param>
    /// <returns>Whether the primary contract passed.</returns>
    private bool VerifyPrimary(
        (bool CoercionPass, bool ValidationPass) progressRules,
        (bool CompiledPass, bool LifecyclePass) scopeRules) =>
        progressRules.CoercionPass && progressRules.ValidationPass && scopeRules.CompiledPass && scopeRules.LifecyclePass &&
        PrimaryCard.VerifyContract(PrimaryHeading, PrimaryDetail, PrimaryProgress, AlternateScope) &&
        PrimaryCard.LocalPreviewCount == ExpectedRouteCount && PrimaryCard.LocalBubbleCount == ExpectedRouteCount &&
        ReferenceEquals(PrimaryCard.Parent, PrimaryRightHost);

    /// <summary>Checks the untouched secondary control state.</summary>
    /// <param name="secondaryParent">The original secondary parent.</param>
    /// <returns>Whether the secondary contract passed.</returns>
    private bool VerifySecondary(DependencyObject? secondaryParent) =>
        SecondaryCard.VerifyContract(SecondaryHeading, SecondaryDetail, SecondaryProgress, WorkspaceScope) &&
        ReferenceEquals(SecondaryCard.Parent, secondaryParent);

    /// <summary>Checks both parent route observations.</summary>
    /// <returns>Whether event routing passed.</returns>
    private bool VerifyEvents() =>
        PreviewCount == ExpectedRouteCount && BubbleCount == ExpectedRouteCount && RouteIdentityMatched;

    /// <summary>Closes the window after a bounded automation run.</summary>
    private void CloseAfterReceiptIfRequested()
    {
        if (!ShouldExitAfterReceipt())
        {
            return;
        }

        Close();
    }

    /// <summary>Moves the primary reusable control between live hosts.</summary>
    private void ReparentPrimaryCard()
    {
        if (_primaryInLeftHost)
        {
            PrimaryLeftHost.Child = null;
            PrimaryRightHost.Child = PrimaryCard;
        }
        else
        {
            PrimaryRightHost.Child = null;
            PrimaryLeftHost.Child = PrimaryCard;
        }

        _primaryInLeftHost = !_primaryInLeftHost;
    }

    /// <summary>Checks that dependency-property validation rejects non-finite progress.</summary>
    /// <returns>Whether the canonical argument exception was raised.</returns>
    private bool RejectsInvalidProgress()
    {
        try
        {
            PrimaryCard.Progress = double.NaN;
            return false;
        }
        catch (ArgumentException)
        {
            return true;
        }
    }

    /// <summary>Observes the parent stage of the tunnel route.</summary>
    /// <param name="sender">The workspace root.</param>
    /// <param name="args">The routed event.</param>
    private void OnPreviewActionRequested(object sender, RoutedEventArgs args)
    {
        PreviewCount++;
        RouteIdentityMatched &= ReferenceEquals(sender, WorkspaceRoot) &&
            ReferenceEquals(args.Source, PrimaryCard) && ReferenceEquals(args.OriginalSource, PrimaryCard) && !args.Handled;
    }

    /// <summary>Observes a handled bubble event at the parent stage.</summary>
    /// <param name="sender">The workspace root.</param>
    /// <param name="args">The routed event.</param>
    private void OnActionRequested(object sender, RoutedEventArgs args)
    {
        BubbleCount++;
        RouteIdentityMatched &= ReferenceEquals(sender, WorkspaceRoot) &&
            ReferenceEquals(args.Source, PrimaryCard) && ReferenceEquals(args.OriginalSource, PrimaryCard) && args.Handled;
    }

    /// <summary>Sets a source property and raises a single notification.</summary>
    /// <typeparam name="T">The source-property type.</typeparam>
    /// <param name="field">The backing field.</param>
    /// <param name="value">The new value.</param>
    /// <param name="propertyName">The caller property.</param>
    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new(propertyName));
    }
}
