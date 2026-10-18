// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace BindingValidationParitySample;

/// <summary>Exercises WPF-compatible validation through four independent binding paths.</summary>
public partial class MainWindow : Window
{
    /// <summary>The accepted initial age.</summary>
    private const int InitialAge = 42;

    /// <summary>The inclusive minimum accepted age.</summary>
    private const int MinimumAge = 21;

    /// <summary>The inclusive maximum accepted age.</summary>
    private const int MaximumAge = 130;

    /// <summary>The expected number of added and removed errors in the full scenario.</summary>
    private const int ExpectedEventPairs = 5;

    /// <summary>The simultaneous asynchronous errors expected in the multi-error state.</summary>
    private const int RemoteErrorCount = 2;

    /// <summary>The accepted guarded value used after recovery.</summary>
    private const string AcceptedGuardedValue = "ready";

    /// <summary>The first asynchronous source error.</summary>
    private const string RemoteConflictError = "Remote conflict remains unresolved.";

    /// <summary>The second asynchronous source error.</summary>
    private const string RemotePolicyError = "Remote policy requires review.";

    /// <summary>The validation model shared by every field.</summary>
    private readonly ValidationModel _model = new();

    /// <summary>Tracks routed validation transitions independently of the view.</summary>
    private readonly ValidationEventTracker _eventTracker = new();

    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
        InitializeComponent();
    }

    /// <inheritdoc/>
    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        ConfigureBindings();
        Validation.AddErrorHandler(this, OnValidationError);
        Loaded += OnLoaded;
    }

    /// <summary>Writes a field and explicitly updates its source.</summary>
    /// <param name="field">The composed validation field.</param>
    /// <param name="text">The proposed value.</param>
    private static void SetAndUpdate(ValidationField field, string text)
    {
        field.Text = text;
        field.UpdateSource();
    }

    /// <summary>Gets whether every observed contract condition passed.</summary>
    /// <param name="conditions">The observed conditions.</param>
    /// <returns>Whether all conditions passed.</returns>
    private static bool All(params bool[] conditions) => Array.TrueForAll(conditions, static condition => condition);

    /// <summary>Configures the four native binding validation paths.</summary>
    private void ConfigureBindings()
    {
        var age = new Binding(nameof(ValidationModel.Age))
        {
            Source = _model,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            Converter = new IntegerTextConverter(),
            NotifyOnValidationError = true,
        };
        age.ValidationRules.Add(new AgeRangeRule { Minimum = MinimumAge, Maximum = MaximumAge });
        AgeField.Configure("Custom ValidationRule", "Raw text must be an integer from 21 through 130. Invalid input remains visible while the integer source is preserved.", age);

        CodeField.Configure(
            "IDataErrorInfo",
            "The source accepts each code, then reports a business-layer error until at least four non-space characters are present.",
            new(nameof(ValidationModel.Code))
            {
                Source = _model,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
                ValidatesOnDataErrors = true,
                NotifyOnValidationError = true,
            });

        RemoteField.Configure(
            "INotifyDataErrorInfo",
            "The source publishes two asynchronous property errors, removes only one, and then clears the retained error without changing the bound value.",
            new(nameof(ValidationModel.RemoteValue))
            {
                Source = _model,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
                ValidatesOnNotifyDataErrors = true,
                NotifyOnValidationError = true,
            });

        GuardedField.Configure(
            "Exception validation",
            "The model rejects the reserved value BLOCK. UpdateSourceExceptionFilter supplies deterministic user-facing error content.",
            new(nameof(ValidationModel.GuardedValue))
            {
                Source = _model,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
                ValidatesOnExceptions = true,
                NotifyOnValidationError = true,
                UpdateSourceExceptionFilter = static (_, error) => $"Filtered model rejection: {error.Message}",
            });
    }

    /// <summary>Runs the requested initial scenario after layout is available.</summary>
    /// <param name="sender">The loaded window.</param>
    /// <param name="args">The loaded event.</param>
    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        Loaded -= OnLoaded;
        var fullRequested = string.Equals(Environment.GetEnvironmentVariable("RPF_VALIDATION_PARITY_SCENARIO"), "full", StringComparison.OrdinalIgnoreCase) ||
            Environment.GetCommandLineArgs().Contains("--full", StringComparer.OrdinalIgnoreCase);
        if (fullRequested)
        {
            RunFullScenario();
            return;
        }

        ResetScenario();
    }

    /// <summary>Shows a nonnumeric custom-rule failure.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="args">The routed click event.</param>
    private void OnInvalidAge(object sender, RoutedEventArgs args)
    {
        SetAndUpdate(AgeField, "not-a-number");
        UpdateReceipt("Custom raw-value rejection", AgeField.HasError && _model.Age == InitialAge);
    }

    /// <summary>Commits the inclusive lower boundary.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="args">The routed click event.</param>
    private void OnMinimumAge(object sender, RoutedEventArgs args)
    {
        SetAndUpdate(AgeField, MinimumAge.ToString(CultureInfo.InvariantCulture));
        UpdateReceipt("Minimum boundary accepted", !AgeField.HasError && _model.Age == MinimumAge);
    }

    /// <summary>Commits the inclusive upper boundary.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="args">The routed click event.</param>
    private void OnMaximumAge(object sender, RoutedEventArgs args)
    {
        SetAndUpdate(AgeField, MaximumAge.ToString(CultureInfo.InvariantCulture));
        UpdateReceipt("Maximum boundary accepted", !AgeField.HasError && _model.Age == MaximumAge);
    }

    /// <summary>Shows a post-update business-layer failure.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="args">The routed click event.</param>
    private void OnInvalidCode(object sender, RoutedEventArgs args)
    {
        SetAndUpdate(CodeField, "x");
        UpdateReceipt("IDataErrorInfo reports after source update", CodeField.HasError && _model.Code == "x");
    }

    /// <summary>Publishes two independent asynchronous errors for one property.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="args">The routed click event.</param>
    private void OnRemoteErrors(object sender, RoutedEventArgs args)
    {
        _model.SetRemoteErrors(RemoteConflictError, RemotePolicyError);
        UpdateReceipt("Two INotifyDataErrorInfo errors published", RemoteField.ErrorCount == RemoteErrorCount);
    }

    /// <summary>Clears every asynchronous source error without changing its value.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="args">The routed click event.</param>
    private void OnClearRemoteErrors(object sender, RoutedEventArgs args)
    {
        _model.SetRemoteErrors();
        UpdateReceipt("INotifyDataErrorInfo errors cleared", !RemoteField.HasError);
    }

    /// <summary>Shows a filtered model-setter exception.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="args">The routed click event.</param>
    private void OnRejectedWrite(object sender, RoutedEventArgs args)
    {
        SetAndUpdate(GuardedField, ValidationModel.ReservedValue);
        UpdateReceipt("ExceptionValidationRule rejection", GuardedField.HasError && _model.GuardedValue == ValidationModel.InitialGuardedValue);
    }

    /// <summary>Restores every field to an accepted state.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="args">The routed click event.</param>
    private void OnRecover(object sender, RoutedEventArgs args)
    {
        RecoverAll();
        UpdateReceipt("All fields recovered", !AnyErrors());
    }

    /// <summary>Runs the complete deterministic validation scenario.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="args">The routed click event.</param>
    private void OnRunFullScenario(object sender, RoutedEventArgs args) => RunFullScenario();

    /// <summary>Captures every rejection, boundary, source-publication, event, and recovery contract.</summary>
    private void RunFullScenario()
    {
        ResetScenario();
        _eventTracker.Reset();

        SetAndUpdate(AgeField, "not-a-number");
        var customRejected = All(
            AgeField.HasError,
            _model.Age == InitialAge,
            AgeField.ErrorContent.Contains("integer", StringComparison.Ordinal));
        SetAndUpdate(AgeField, MinimumAge.ToString(CultureInfo.InvariantCulture));
        var minimumAccepted = !AgeField.HasError && _model.Age == MinimumAge;
        SetAndUpdate(AgeField, MaximumAge.ToString(CultureInfo.InvariantCulture));
        var maximumAccepted = !AgeField.HasError && _model.Age == MaximumAge;

        SetAndUpdate(CodeField, "x");
        var dataErrorPublished = All(
            CodeField.HasError,
            _model.Code == "x",
            CodeField.ErrorContent.Contains("four", StringComparison.Ordinal));
        SetAndUpdate(CodeField, "RPF9");
        var dataErrorRecovered = !CodeField.HasError && _model.Code == "RPF9";

        _model.SetRemoteErrors(RemoteConflictError, RemotePolicyError);
        var notifyMultiple = All(
            RemoteField.ErrorCount == RemoteErrorCount,
            RemoteField.ErrorContentAt(0) == RemoteConflictError,
            RemoteField.ErrorContentAt(1) == RemotePolicyError);
        _model.SetRemoteErrors(RemotePolicyError);
        var notifyDelta = RemoteField.ErrorCount == 1 && RemoteField.ErrorContentAt(0) == RemotePolicyError;
        _model.SetRemoteErrors();
        var notifyRecovered = !RemoteField.HasError;

        SetAndUpdate(GuardedField, ValidationModel.ReservedValue);
        var exceptionRejected = All(
            GuardedField.HasError,
            _model.GuardedValue == ValidationModel.InitialGuardedValue,
            GuardedField.Text == ValidationModel.ReservedValue,
            GuardedField.ErrorContent.Contains("Filtered model rejection", StringComparison.Ordinal));
        SetAndUpdate(GuardedField, AcceptedGuardedValue);
        var exceptionRecovered = !GuardedField.HasError && _model.GuardedValue == AcceptedGuardedValue;

        var eventsMatched = _eventTracker.Matches(ExpectedEventPairs);
        var pass = All(
            customRejected,
            minimumAccepted,
            maximumAccepted,
            dataErrorPublished,
            dataErrorRecovered,
            notifyMultiple,
            notifyDelta,
            notifyRecovered,
            exceptionRejected,
            exceptionRecovered,
            eventsMatched,
            !AnyErrors());
        var eventReceipt = $"events={_eventTracker.AddedErrors}/{_eventTracker.RemovedErrors}";
        UpdateReceipt(
            $"custom-rejected={customRejected} | min={minimumAccepted} | max={maximumAccepted} | " +
            $"data-source-updated={dataErrorPublished} | data-recovered={dataErrorRecovered} | " +
            $"notify-multiple={notifyMultiple} | notify-delta={notifyDelta} | notify-recovered={notifyRecovered} | " +
            $"exception-rejected={exceptionRejected} | exception-recovered={exceptionRecovered} | {eventReceipt}",
            pass);
    }

    /// <summary>Restores the model and editors before an independent scenario.</summary>
    private void ResetScenario()
    {
        _model.Age = InitialAge;
        _model.Code = "RPF9";
        _model.RemoteValue = "synchronized";
        _model.SetRemoteErrors();
        _model.GuardedValue = ValidationModel.InitialGuardedValue;
        AgeField.UpdateTarget();
        CodeField.UpdateTarget();
        RemoteField.UpdateTarget();
        GuardedField.UpdateTarget();
        _eventTracker.Reset();
        UpdateReceipt("Ready for validation transitions", !AnyErrors());
    }

    /// <summary>Commits accepted values to every source.</summary>
    private void RecoverAll()
    {
        SetAndUpdate(AgeField, InitialAge.ToString(CultureInfo.InvariantCulture));
        SetAndUpdate(CodeField, "RPF9");
        _model.SetRemoteErrors();
        SetAndUpdate(GuardedField, AcceptedGuardedValue);
    }

    /// <summary>Counts bubbling validation changes at the composed window boundary.</summary>
    /// <param name="sender">The routed event sender.</param>
    /// <param name="args">The validation change.</param>
    private void OnValidationError(object? sender, ValidationErrorEventArgs args)
    {
        _eventTracker.Record(args);
        EventTimeline.Text = _eventTracker.Text;
    }

    /// <summary>Gets whether any composed field remains invalid.</summary>
    /// <returns>Whether at least one field has an error.</returns>
    private bool AnyErrors() => AgeField.HasError || CodeField.HasError || RemoteField.HasError || GuardedField.HasError;

    /// <summary>Updates the visible receipt.</summary>
    /// <param name="operation">The scenario description.</param>
    /// <param name="pass">Whether the observed state matches the contract.</param>
    private void UpdateReceipt(string operation, bool pass)
    {
        ResultStatus.Text = $"{(pass ? "PASS" : "FAIL")} | {operation}";
        ModelReceipt.Text =
            $"Model: age={_model.Age} | code={_model.Code} | remote={_model.RemoteValue} | " +
            $"guarded={_model.GuardedValue} | has-errors={AnyErrors()}";
        EventTimeline.Text = _eventTracker.Text;
    }

    /// <summary>Maintains the event receipt without coupling validation behavior to visual controls.</summary>
    private sealed class ValidationEventTracker
    {
        /// <summary>The ordered routed validation-event timeline.</summary>
        private readonly List<string> _events = [];

        /// <summary>Gets the number of added-error notifications.</summary>
        internal int AddedErrors { get; private set; }

        /// <summary>Gets the number of removed-error notifications.</summary>
        internal int RemovedErrors { get; private set; }

        /// <summary>Gets the formatted event timeline.</summary>
        internal string Text => _events.Count == 0 ? "No validation transitions yet." : string.Join("  →  ", _events);

        /// <summary>Records one routed validation change.</summary>
        /// <param name="args">The validation change.</param>
        internal void Record(ValidationErrorEventArgs args)
        {
            if (args.Action == ValidationErrorEventAction.Added)
            {
                AddedErrors++;
            }
            else
            {
                RemovedErrors++;
            }

            _events.Add($"{args.Action}:{args.Error.ErrorContent}");
        }

        /// <summary>Gets whether both event directions match the expected count.</summary>
        /// <param name="expectedPairs">The expected count for each direction.</param>
        /// <returns>Whether the receipt matches.</returns>
        internal bool Matches(int expectedPairs) => AddedErrors == expectedPairs && RemovedErrors == expectedPairs;

        /// <summary>Clears the accumulated receipt.</summary>
        internal void Reset()
        {
            _events.Clear();
            AddedErrors = 0;
            RemovedErrors = 0;
        }
    }

    /// <summary>Provides custom, business-layer, and exception validation sources.</summary>
    private sealed class ValidationModel : IDataErrorInfo, INotifyDataErrorInfo
    {
        /// <summary>The model value rejected by its setter.</summary>
        internal const string ReservedValue = "BLOCK";

        /// <summary>The initial accepted guarded value.</summary>
        internal const string InitialGuardedValue = "safe";

        /// <summary>The current asynchronous property errors.</summary>
        private string[] _remoteErrors = [];

        /// <inheritdoc/>
        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

        /// <inheritdoc/>
        public string Error => string.Empty;

        /// <inheritdoc/>
        public bool HasErrors => _remoteErrors.Length != 0;

        /// <summary>Gets or sets the accepted age.</summary>
        public int Age { get; set; } = InitialAge;

        /// <summary>Gets or sets the business-layer code.</summary>
        public string Code { get; set; } = "RPF9";

        /// <summary>Gets or sets the value whose errors can change asynchronously.</summary>
        public string RemoteValue { get; set; } = "synchronized";

        /// <summary>Gets or sets a value whose model rejects one reserved input.</summary>
        public string GuardedValue
        {
            get => field;
            set
            {
                if (value == ReservedValue)
                {
                    throw new InvalidOperationException($"{ReservedValue} is reserved.");
                }

                field = value;
            }
        } = InitialGuardedValue;

        /// <inheritdoc/>
        public string this[string columnName] => columnName == nameof(Code) && (Code.Length < 4 || Code.Contains(' '))
            ? "Code requires at least four non-space characters."
            : string.Empty;

        /// <inheritdoc/>
        public IEnumerable GetErrors(string? propertyName) =>
            string.IsNullOrEmpty(propertyName) || propertyName == nameof(RemoteValue) ? _remoteErrors : Array.Empty<string>();

        /// <summary>Replaces the remote error set and notifies the binding independently of its value.</summary>
        /// <param name="errors">The complete current remote errors.</param>
        internal void SetRemoteErrors(params string[] errors)
        {
            _remoteErrors = errors;
            ErrorsChanged?.Invoke(this, new(nameof(RemoteValue)));
        }
    }
}
