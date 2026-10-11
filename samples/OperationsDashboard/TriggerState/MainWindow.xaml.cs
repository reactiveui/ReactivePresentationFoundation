// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;

namespace TriggerStateParitySample;

/// <summary>Exercises advanced style, data, and template trigger behavior.</summary>
public partial class MainWindow : Window
{
    /// <summary>The resource key for the disabled template surface.</summary>
    private const string DisabledActionBrushKey = "DisabledActionBrush";

    /// <summary>The opacity applied to the disabled named template surface.</summary>
    private const double DisabledSurfaceOpacity = 0.35D;

    /// <summary>The tolerance used for deterministic opacity checks.</summary>
    private const double OpacityTolerance = 0.0001D;

    /// <summary>The local value used to prove precedence over active triggers.</summary>
    private static readonly SolidColorBrush LocalOverrideBrush = new(Color.FromRgb(0x80, 0x56, 0xAD));

    /// <summary>The padding installed by the property MultiTrigger.</summary>
    private static readonly Thickness TriggeredPadding = new(18);

    /// <summary>The border thickness installed by the property MultiTrigger.</summary>
    private static readonly Thickness TriggeredBorderThickness = new(3);

    /// <summary>The current binding root.</summary>
    private DashboardModel _model = new();

    /// <summary>The state represented by the current receipt.</summary>
    private ScenarioStage _stage;

    /// <summary>The template enabled state expected by the current operation.</summary>
    private bool _expectedTemplateEnabled = true;

    /// <summary>Whether the disabled template resource has been replaced.</summary>
    private bool _templateResourceReplaced;

    /// <summary>The result of each resource transition in the full scenario.</summary>
    private string _templateResourceTransitions = "not-run";

    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
        InitializeComponent();
        DataContext = _model;
        Loaded += OnLoaded;
    }

    /// <summary>The deterministic scenario stages.</summary>
    private enum ScenarioStage
    {
        /// <summary>The offline inherited-style state.</summary>
        Baseline,

        /// <summary>The online-only DataTrigger state.</summary>
        Partial,

        /// <summary>The online alarm MultiDataTrigger state.</summary>
        Active,

        /// <summary>The later acknowledged MultiDataTrigger state.</summary>
        Acknowledged,

        /// <summary>The active local-value override state.</summary>
        LocalOverride,

        /// <summary>The replaced DataContext alarm state.</summary>
        Replaced,

        /// <summary>The replaced DataContext after a TwoWay target write.</summary>
        ReplacedAcknowledged,
    }

    /// <summary>Describes a brush without relying on implementation-specific formatting.</summary>
    /// <param name="brush">The brush to describe.</param>
    /// <returns>An ARGB value or the runtime type name.</returns>
    private static string DescribeBrush(Brush? brush) => brush is SolidColorBrush solid
        ? $"#{solid.Color.A:X2}{solid.Color.R:X2}{solid.Color.G:X2}{solid.Color.B:X2}"
        : brush?.GetType().Name ?? "null";

    /// <summary>Handles the first layout-complete observation.</summary>
    /// <param name="sender">The loaded Window.</param>
    /// <param name="e">The routed event.</param>
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        var fullRequested = string.Equals(Environment.GetEnvironmentVariable("RPF_TRIGGER_PARITY_SCENARIO"), "full", StringComparison.OrdinalIgnoreCase) ||
            Environment.GetCommandLineArgs().Contains("--full", StringComparer.OrdinalIgnoreCase);
        if (fullRequested)
        {
            RunFullScenario();
            return;
        }

        ResetScenario();
    }

    /// <summary>Restores the offline baseline.</summary>
    /// <param name="sender">The invoking control.</param>
    /// <param name="e">The routed event.</param>
    private void OnBaseline(object sender, RoutedEventArgs e) => ResetScenario();

    /// <summary>Activates only the ordinary data trigger.</summary>
    /// <param name="sender">The invoking control.</param>
    /// <param name="e">The routed event.</param>
    private void OnPartial(object sender, RoutedEventArgs e)
    {
        SetState(online: true, alarm: false, acknowledged: false);
        _stage = ScenarioStage.Partial;
        UpdateReceipt("Online-only DataTrigger");
    }

    /// <summary>Activates the two-condition alarm trigger.</summary>
    /// <param name="sender">The invoking control.</param>
    /// <param name="e">The routed event.</param>
    private void OnActive(object sender, RoutedEventArgs e)
    {
        SetState(online: true, alarm: true, acknowledged: false);
        _stage = ScenarioStage.Active;
        UpdateReceipt("Online and alarm MultiDataTrigger");
    }

    /// <summary>Activates the later three-condition trigger.</summary>
    /// <param name="sender">The invoking control.</param>
    /// <param name="e">The routed event.</param>
    private void OnAcknowledged(object sender, RoutedEventArgs e)
    {
        SetState(online: true, alarm: true, acknowledged: true);
        _stage = ScenarioStage.Acknowledged;
        UpdateReceipt("Acknowledged trigger precedence");
    }

    /// <summary>Installs an explicit local Background value over active triggers.</summary>
    /// <param name="sender">The invoking control.</param>
    /// <param name="e">The routed event.</param>
    private void OnLocalOverride(object sender, RoutedEventArgs e)
    {
        SetState(online: true, alarm: true, acknowledged: true);
        TelemetryCard.Background = LocalOverrideBrush;
        _stage = ScenarioStage.LocalOverride;
        UpdateReceipt("Local value precedence");
    }

    /// <summary>Clears the local value so the active trigger is visible again.</summary>
    /// <param name="sender">The invoking control.</param>
    /// <param name="e">The routed event.</param>
    private void OnClearOverride(object sender, RoutedEventArgs e)
    {
        SetState(online: true, alarm: true, acknowledged: true);
        TelemetryCard.ClearValue(Border.BackgroundProperty);
        _stage = ScenarioStage.Acknowledged;
        UpdateReceipt("Cleared local value restores trigger");
    }

    /// <summary>Replaces the complete binding root and mutates the retired source.</summary>
    /// <param name="sender">The invoking control.</param>
    /// <param name="e">The routed event.</param>
    private void OnReplaceContext(object sender, RoutedEventArgs e) => ReplaceContext();

    /// <summary>Toggles the property that drives the named template target.</summary>
    /// <param name="sender">The invoking control.</param>
    /// <param name="e">The routed event.</param>
    private void OnToggleTemplate(object sender, RoutedEventArgs e)
    {
        _expectedTemplateEnabled = !TemplateAction.IsEnabled;
        TemplateAction.IsEnabled = _expectedTemplateEnabled;
        UpdateReceipt("Named template target trigger");
    }

    /// <summary>Replaces the resource consumed by the disabled named-target trigger.</summary>
    /// <param name="sender">The invoking control.</param>
    /// <param name="e">The routed event.</param>
    private void OnReplaceTemplateResource(object sender, RoutedEventArgs e)
    {
        ReplaceTemplateResource();
        UpdateReceipt("Replaced disabled template DynamicResource");
    }

    /// <summary>Installs a distinct brush instance while preserving the resource key.</summary>
    private void ReplaceTemplateResource()
    {
        Resources[DisabledActionBrushKey] = new SolidColorBrush(Color.FromRgb(0x6B, 0x46, 0xC1));
        _templateResourceReplaced = true;
    }

    /// <summary>Runs every deterministic transition and leaves the final state visible.</summary>
    /// <param name="sender">The invoking control.</param>
    /// <param name="e">The routed event.</param>
    private void OnRunFullScenario(object sender, RoutedEventArgs e) => RunFullScenario();

    /// <summary>Runs every deterministic transition and records any mismatch.</summary>
    private void RunFullScenario()
    {
        var failures = new List<string>();
        ResetScenario();
        CaptureStage(failures, "baseline");

        SetState(online: true, alarm: false, acknowledged: false);
        _stage = ScenarioStage.Partial;
        CaptureStage(failures, "partial");

        SetState(online: true, alarm: true, acknowledged: false);
        _stage = ScenarioStage.Active;
        CaptureStage(failures, "active");

        SetState(online: true, alarm: true, acknowledged: true);
        _stage = ScenarioStage.Acknowledged;
        CaptureStage(failures, "acknowledged");

        TelemetryCard.Background = LocalOverrideBrush;
        _stage = ScenarioStage.LocalOverride;
        CaptureStage(failures, "local-override");

        TelemetryCard.ClearValue(Border.BackgroundProperty);
        _stage = ScenarioStage.Acknowledged;
        CaptureStage(failures, "local-cleared");

        ReplaceContext(updateReceipt: false);
        CaptureStage(failures, "context-replaced");

        AcknowledgedBox.IsChecked = true;
        BindingOperations.GetBindingExpression(AcknowledgedBox, ToggleButton.IsCheckedProperty)?.UpdateSource();
        _stage = ScenarioStage.ReplacedAcknowledged;
        CaptureStage(failures, "two-way-write");

        TemplateAction.IsEnabled = false;
        _expectedTemplateEnabled = false;
        CaptureStage(failures, "template-disabled");
        var initialResourcePass = Observe().TemplatePass;
        ReplaceTemplateResource();
        CaptureStage(failures, "template-resource-replaced");
        var replacementPass = Observe().TemplatePass;
        TemplateAction.IsEnabled = true;
        _expectedTemplateEnabled = true;
        CaptureStage(failures, "template-reenabled");
        var restoredPass = Observe().TemplatePass;
        TemplateAction.IsEnabled = false;
        _expectedTemplateEnabled = false;
        CaptureStage(failures, "template-reactivated");
        var reactivatedPass = Observe().TemplatePass;
        _templateResourceTransitions = $"initial:{initialResourcePass},replacement:{replacementPass},restored:{restoredPass},reactivated:{reactivatedPass}";
        var complete = failures.Count == 0;
        UpdateReceipt(
            complete ? "Full trigger, binding, precedence, replacement, and template scenario" : $"Full scenario mismatches: {string.Join(", ", failures)}",
            complete);
    }

    /// <summary>Resets models, local values, and template state.</summary>
    private void ResetScenario()
    {
        _model = new();
        DataContext = _model;
        TelemetryCard.ClearValue(Border.BackgroundProperty);
        TemplateAction.IsEnabled = true;
        _expectedTemplateEnabled = true;
        Resources[DisabledActionBrushKey] = new SolidColorBrush(Color.FromRgb(0x4A, 0x55, 0x68));
        _templateResourceReplaced = false;
        _templateResourceTransitions = "not-run";
        _stage = ScenarioStage.Baseline;
        UpdateReceipt("Offline baseline");
    }

    /// <summary>Updates the nested live source.</summary>
    /// <param name="online">Whether telemetry is online.</param>
    /// <param name="alarm">Whether an alarm is active.</param>
    /// <param name="acknowledged">Whether the alarm is acknowledged.</param>
    private void SetState(bool online, bool alarm, bool acknowledged)
    {
        _model.State.Online = online;
        _model.State.Alarm = alarm;
        _model.State.Acknowledged = acknowledged;
    }

    /// <summary>Replaces the binding root and proves the retired graph no longer drives the view.</summary>
    /// <param name="updateReceipt">Whether to refresh the visible receipt.</param>
    private void ReplaceContext(bool updateReceipt = true)
    {
        var retired = _model;
        _model = new(online: true, alarm: true, acknowledged: false);
        DataContext = _model;
        retired.State.Online = false;
        retired.State.Alarm = false;
        retired.State.Acknowledged = true;
        _stage = ScenarioStage.Replaced;
        if (!updateReceipt)
        {
            return;
        }

        UpdateReceipt("DataContext replaced and retired source mutated");
    }

    /// <summary>Adds the current stage to a full-scenario failure list.</summary>
    /// <param name="failures">The accumulated mismatch labels.</param>
    /// <param name="label">The stage label.</param>
    private void CaptureStage(List<string> failures, string label)
    {
        if (Observe().Pass)
        {
            return;
        }

        failures.Add(label);
    }

    /// <summary>Refreshes the visible compatibility receipt.</summary>
    /// <param name="operation">The operation shown to the user.</param>
    private void UpdateReceipt(string operation) => UpdateReceipt(operation, accumulatedPass: true);

    /// <summary>Refreshes the visible compatibility receipt and includes earlier scenario observations.</summary>
    /// <param name="operation">The operation shown to the user.</param>
    /// <param name="accumulatedPass">Whether all earlier stages passed.</param>
    private void UpdateReceipt(string operation, bool accumulatedPass)
    {
        var observation = Observe();
        var pass = accumulatedPass && observation.Pass;
        ResultStatus.Text = $"{operation}: {(pass ? "PASS" : "FAIL")} | stage={(int)_stage} " +
            $"| state={observation.State} | style={observation.StylePass} | bindings={observation.BindingsPass} " +
            $"| template={observation.TemplatePass} | dynamic-resource={_templateResourceTransitions}";
        TriggerStatus.Text = $"Triggers: expected={observation.ExpectedBackground} | background={observation.ActualBackground} " +
            $"| border={observation.ActualBorder} | padding={TelemetryCard.Padding} | local={_stage == ScenarioStage.LocalOverride}";
        BindingStatus.Text = $"Bindings: Online={OnlineBox.IsChecked} Alarm={AlarmBox.IsChecked} Acknowledged={AcknowledgedBox.IsChecked} " +
            $"| root={observation.BindingRoot} | nested TwoWay expressions={observation.BindingsPass}";
        TemplateStatus.Text = $"Template: named={observation.TemplateNamed} | enabled={TemplateAction.IsEnabled} " +
            $"| surface opacity={observation.TemplateOpacity:0.00} | background={observation.TemplateBackground} " +
            $"| resource={(_templateResourceReplaced ? "replacement" : "initial")}";
    }

    /// <summary>Observes the current semantic state without changing it.</summary>
    /// <returns>The compatibility observation.</returns>
    private Observation Observe()
    {
        _ = TemplateAction.ApplyTemplate();
        var surface = TemplateAction.Template?.FindName("ActionSurface", TemplateAction) as Border;
        var expectedBackground = ExpectedBackground();
        var actualBackground = DescribeBrush(TelemetryCard.Background);
        var actualBorder = DescribeBrush(TelemetryCard.BorderBrush);
        var online = BindingOperations.GetBindingExpression(OnlineBox, ToggleButton.IsCheckedProperty);
        var alarm = BindingOperations.GetBindingExpression(AlarmBox, ToggleButton.IsCheckedProperty);
        var acknowledged = BindingOperations.GetBindingExpression(AcknowledgedBox, ToggleButton.IsCheckedProperty);
        var templateBackground = DescribeBrush(surface?.Background);
        var stylePass = HasExpectedStyle(expectedBackground, actualBackground, actualBorder);
        var bindingsPass = HasCurrentBindings(online, alarm, acknowledged);
        var templatePass = HasExpectedTemplate(surface, templateBackground);
        return new(
            stylePass && bindingsPass && templatePass,
            stylePass,
            bindingsPass,
            templatePass,
            StateName(),
            expectedBackground,
            actualBackground,
            actualBorder,
            surface is not null,
            surface?.Opacity ?? double.NaN,
            templateBackground,
            ReferenceEquals(online?.DataItem, _model) ? "current" : "stale");
    }

    /// <summary>Checks inherited setters, the property MultiTrigger, and data-trigger colors.</summary>
    /// <param name="expectedBackground">The expected effective background.</param>
    /// <param name="actualBackground">The observed effective background.</param>
    /// <param name="actualBorder">The observed effective border.</param>
    /// <returns>Whether the effective style matches the current stage.</returns>
    private bool HasExpectedStyle(string expectedBackground, string actualBackground, string actualBorder) =>
        actualBackground == expectedBackground && actualBorder == ExpectedBorder() &&
        TelemetryCard.Padding.Equals(TriggeredPadding) && TelemetryCard.BorderThickness.Equals(TriggeredBorderThickness) &&
        TelemetryCard.Style?.BasedOn is not null;

    /// <summary>Checks all three nested TwoWay expressions and their current source root.</summary>
    /// <param name="online">The online expression.</param>
    /// <param name="alarm">The alarm expression.</param>
    /// <param name="acknowledged">The acknowledged expression.</param>
    /// <returns>Whether every expression and target value matches the current model.</returns>
    private bool HasCurrentBindings(BindingExpression? online, BindingExpression? alarm, BindingExpression? acknowledged) =>
        online is not null && alarm is not null && acknowledged is not null &&
        Equals(OnlineBox.IsChecked, _model.State.Online) && Equals(AlarmBox.IsChecked, _model.State.Alarm) &&
        Equals(AcknowledgedBox.IsChecked, _model.State.Acknowledged) && ReferenceEquals(online.DataItem, _model) &&
        ReferenceEquals(alarm.DataItem, _model) && ReferenceEquals(acknowledged.DataItem, _model);

    /// <summary>Checks the named template target and its triggered values.</summary>
    /// <param name="surface">The named template target.</param>
    /// <param name="templateBackground">The observed target background.</param>
    /// <returns>Whether the template state matches the current stage.</returns>
    private bool HasExpectedTemplate(Border? surface, string templateBackground)
    {
        var disabled = !_expectedTemplateEnabled;
        var expectedOpacity = disabled ? DisabledSurfaceOpacity : 1D;
        var expectedBackground = disabled ? "#FF4A5568" : "#FF2B6CB0";
        if (disabled && _templateResourceReplaced)
        {
            expectedBackground = "#FF6B46C1";
        }

        return TemplateAction.IsEnabled == _expectedTemplateEnabled && surface is not null &&
            Math.Abs(surface.Opacity - expectedOpacity) < OpacityTolerance && templateBackground == expectedBackground &&
            (!disabled || ReferenceEquals(surface.Background, Resources[DisabledActionBrushKey]));
    }

    /// <summary>Gets the expected effective card background for the current stage.</summary>
    /// <returns>The ARGB color.</returns>
    private string ExpectedBackground() => _stage switch
    {
        ScenarioStage.Baseline => "#FFEDF2F7",
        ScenarioStage.Partial => "#FFBEE3F8",
        ScenarioStage.Active or ScenarioStage.Replaced => "#FFFED7D7",
        ScenarioStage.LocalOverride => "#FF8056AD",
        _ => "#FFFEEBC8",
    };

    /// <summary>Gets the expected effective card border for the current stage.</summary>
    /// <returns>The ARGB color.</returns>
    private string ExpectedBorder() => _stage switch
    {
        ScenarioStage.Baseline => "#FF718096",
        ScenarioStage.Partial => "#FF2B6CB0",
        ScenarioStage.Active or ScenarioStage.Replaced => "#FFC53030",
        _ => "#FFC05621",
    };

    /// <summary>Gets a stable name for the current trigger state.</summary>
    /// <returns>The state name.</returns>
    private string StateName() => _stage switch
    {
        ScenarioStage.Baseline => "baseline",
        ScenarioStage.Partial => "partial",
        ScenarioStage.Active => "active",
        ScenarioStage.Acknowledged => "acknowledged",
        ScenarioStage.LocalOverride => "local-override",
        ScenarioStage.Replaced => "replaced",
        _ => "replaced-acknowledged",
    };

    /// <summary>A replaceable binding root.</summary>
    public sealed class DashboardModel
    {
        /// <summary>Initializes a new instance of the <see cref="DashboardModel"/> class.</summary>
        public DashboardModel() => State = new(online: false, alarm: false, acknowledged: false);

        /// <summary>Initializes a new instance of the <see cref="DashboardModel"/> class.</summary>
        /// <param name="online">Whether telemetry starts online.</param>
        /// <param name="alarm">Whether an alarm starts active.</param>
        /// <param name="acknowledged">Whether the alarm starts acknowledged.</param>
        public DashboardModel(bool online, bool alarm, bool acknowledged) => State = new(online, alarm, acknowledged);

        /// <summary>Gets the nested live state.</summary>
        public TelemetryState State { get; }
    }

    /// <summary>A nested observable source used by data triggers and TwoWay bindings.</summary>
    /// <param name="online">Whether telemetry starts online.</param>
    /// <param name="alarm">Whether an alarm starts active.</param>
    /// <param name="acknowledged">Whether the alarm starts acknowledged.</param>
    public sealed class TelemetryState(bool online, bool alarm, bool acknowledged) : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets whether telemetry is online.</summary>
        public bool Online
        {
            get;
            set
            {
                if (field == value)
                {
                    return;
                }

                field = value;
                OnPropertyChanged();
            }
        } = online;

        /// <summary>Gets or sets whether an alarm is active.</summary>
        public bool Alarm
        {
            get;
            set
            {
                if (field == value)
                {
                    return;
                }

                field = value;
                OnPropertyChanged();
            }
        } = alarm;

        /// <summary>Gets or sets whether the alarm is acknowledged.</summary>
        public bool Acknowledged
        {
            get;
            set
            {
                if (field == value)
                {
                    return;
                }

                field = value;
                OnPropertyChanged();
            }
        } = acknowledged;

        /// <summary>Publishes a changed property once.</summary>
        /// <param name="propertyName">The caller property.</param>
        private void OnPropertyChanged([CallerMemberName] string? propertyName = null) => PropertyChanged?.Invoke(this, new(propertyName));
    }

    /// <summary>A stable compatibility observation.</summary>
    /// <param name="Pass">Whether every observation passed.</param>
    /// <param name="StylePass">Whether styles and triggers passed.</param>
    /// <param name="BindingsPass">Whether bindings passed.</param>
    /// <param name="TemplatePass">Whether the named template target passed.</param>
    /// <param name="State">The stable scenario state.</param>
    /// <param name="ExpectedBackground">The expected card background.</param>
    /// <param name="ActualBackground">The observed card background.</param>
    /// <param name="ActualBorder">The observed card border.</param>
    /// <param name="TemplateNamed">Whether the template name resolved.</param>
    /// <param name="TemplateOpacity">The observed template-target opacity.</param>
    /// <param name="TemplateBackground">The observed template-target background.</param>
    /// <param name="BindingRoot">Whether bindings reference the current root.</param>
    private sealed record Observation(
        bool Pass,
        bool StylePass,
        bool BindingsPass,
        bool TemplatePass,
        string State,
        string ExpectedBackground,
        string ActualBackground,
        string ActualBorder,
        bool TemplateNamed,
        double TemplateOpacity,
        string TemplateBackground,
        string BindingRoot);
}
