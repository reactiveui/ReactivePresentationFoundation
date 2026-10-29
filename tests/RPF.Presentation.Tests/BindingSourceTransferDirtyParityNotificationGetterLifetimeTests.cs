// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <content>Checks native notification getter lifetime across source policies and reentry.</content>
public sealed partial class BindingSourceTransferDirtyParityNotificationTests
{
    /// <summary>An explicit update requested from the source getter.</summary>
    private const string GetterExplicitUpdate = "update-source";

    /// <summary>An additional application read inside the getter callback.</summary>
    private const string GetterNestedRead = "read-edit";

    /// <summary>A nested source notification inside the getter callback.</summary>
    private const string GetterNestedNotification = "notify-edit";

    /// <summary>An explicit source update requested by the forward converter.</summary>
    private const string GetterConverterUpdate = "converter-update";

    /// <summary>The value published by a nested source notification.</summary>
    private const string GetterNewestValue = "newest";

    /// <summary>The target value written by the getter.</summary>
    private const string GetterNestedValue = "nested";

    /// <summary>The source read count after nested application reentry.</summary>
    private const int GetterNestedReads = 2;

    /// <summary>The forward converter entry boundary.</summary>
    private const string GetterConverterEntry = "converter-enter";

    /// <summary>The forward converter exit boundary.</summary>
    private const string GetterConverterExit = "converter-after";

    /// <summary>The source getter callback exit boundary.</summary>
    private const string GetterCallbackExit = "getter-after";

    /// <summary>The driving explicit source-write operation.</summary>
    private const string GetterSourceTrigger = "source";

    /// <summary>Supplies the native-matching getter lifetime and nested-notification configurations.</summary>
    /// <returns>The source policy, dirty entry, driving operation and getter action.</returns>
    public static IEnumerable<object[]> GetterLifetimeCases()
    {
        UpdateSourceTrigger[] policies = [UpdateSourceTrigger.Explicit, UpdateSourceTrigger.LostFocus, UpdateSourceTrigger.PropertyChanged];
        bool[] dirtyEntries = [false, true];
        string[] triggers = [PreparationNotifyTrigger, PreparationTargetTrigger];
        string[] actions = [PreparationCurrentAction, PreparationLocalAction, GetterExplicitUpdate, GetterNestedRead, GetterConverterUpdate];
        foreach (var policy in policies)
        {
            foreach (var dirty in dirtyEntries)
            {
                foreach (var trigger in triggers)
                {
                    foreach (var action in actions)
                    {
                        yield return [policy, dirty, trigger, action];
                    }
                }

                if (policy != UpdateSourceTrigger.PropertyChanged)
                {
                    yield return [policy, dirty, PreparationNotifyTrigger, GetterNestedNotification];
                }
            }
        }
    }

    /// <summary>Supplies source-write reentry cases with independently verified native final publication.</summary>
    /// <returns>The source policy, dirty entry and application callback.</returns>
    public static IEnumerable<object[]> SourceWriteGetterLifetimeCases()
    {
        foreach (var arguments in GetterLifetimeCases())
        {
            if ((string)arguments[2] == PreparationTargetTrigger)
            {
                yield return [arguments[0], arguments[1], arguments[3]];
            }
        }
    }

    /// <summary>Preserves native dirty transitions, source writes, read counts and recovery after source preparation.</summary>
    /// <param name="policy">The source-write trigger.</param>
    /// <param name="dirty">Whether a rejected proposal exists at entry.</param>
    /// <param name="trigger">The driving notification or explicit refresh.</param>
    /// <param name="action">The getter or converter reentry.</param>
    /// <returns>The full native trace assertion.</returns>
    [Test]
    [MethodDataSource(nameof(GetterLifetimeCases))]
    public async Task SourceGetterLifetimeMatchesNative(UpdateSourceTrigger policy, bool dirty, string trigger, string action)
    {
        var result = await OnTargetThread(() =>
        {
            var fixture = new GetterLifetimeFixture(action);
            fixture.Attach(policy, dirty);
            return fixture.Run(trigger);
        });
        await Assert.That(result.Calls).IsEqualTo(1);
        await Assert.That(result.Trace).IsEqualTo(ExpectedGetterLifetime(dirty, trigger, action));
    }

    /// <summary>Does not skip native source publication after a getter edits an otherwise unchanged target transfer.</summary>
    /// <param name="policy">The source-write trigger.</param>
    /// <param name="dirty">Whether a rejected proposal exists at entry.</param>
    /// <param name="action">The getter or converter reentry.</param>
    /// <returns>The native target, source, setter, dirty, identity and conversion assertions.</returns>
    [Test]
    [MethodDataSource(nameof(SourceWriteGetterLifetimeCases))]
    public async Task SourceWriteGetterEditStillPublishesSource(UpdateSourceTrigger policy, bool dirty, string action)
    {
        var actual = await OnTargetThread(() =>
        {
            var fixture = new GetterLifetimeFixture(action);
            fixture.Attach(policy, dirty);
            return fixture.RunSourceWrite();
        });
        var source = dirty ? EditedValue : FirstSourceValue;
        await Assert.That(actual).IsEqualTo($"target={source}:source={source}:writes=1:dirty=False:identity=True:converters=1:calls=1");
    }

    /// <summary>Builds the independently observed native trace for a selected getter operation.</summary>
    /// <param name="dirty">The entry dirty state.</param>
    /// <param name="trigger">The driving source operation.</param>
    /// <param name="action">The getter callback.</param>
    /// <returns>The complete expected observation.</returns>
    private static string ExpectedGetterLifetime(bool dirty, string trigger, string action)
    {
        var log = new List<string>();
        var initialTarget = dirty ? EditedValue : FirstSourceValue;
        var source = trigger == PreparationNotifyTrigger ? ChangedSourceValue : FirstSourceValue;
        AppendGetterSnapshot(log, "before", dirty, initialTarget, FirstSourceValue, 0);
        AppendGetterSnapshot(log, "getter-enter", dirty, initialTarget, source, 1);
        if (action == GetterNestedNotification)
        {
            AppendGetterSnapshot(log, GetterConverterEntry, dirty, initialTarget, GetterNewestValue, GetterNestedReads);
            AppendGetterSnapshot(log, GetterConverterExit, dirty, initialTarget, GetterNewestValue, GetterNestedReads);
            AppendGetterSnapshot(log, GetterCallbackExit, true, GetterNestedValue, GetterNewestValue, GetterNestedReads);
            AppendGetterSnapshot(log, GetterConverterEntry, true, GetterNestedValue, GetterNewestValue, GetterNestedReads);
            AppendGetterSnapshot(log, GetterConverterExit, true, GetterNestedValue, GetterNewestValue, GetterNestedReads);
            AppendGetterCompletion(log, GetterNewestValue, GetterNestedReads);
            return $"{string.Join(" | ", log)} | converters=2:error=none";
        }

        var reads = action == GetterNestedRead ? GetterNestedReads : 1;
        if (action == GetterNestedRead)
        {
            AppendGetterSnapshot(log, "after-read", dirty, initialTarget, source, reads);
        }

        var afterGetterDirty = dirty || action == GetterExplicitUpdate;
        var proposed = action == GetterExplicitUpdate ? initialTarget : GetterNestedValue;
        AppendGetterSnapshot(log, GetterCallbackExit, afterGetterDirty, proposed, source, reads);
        AppendGetterSnapshot(log, GetterConverterEntry, afterGetterDirty, proposed, source, reads);
        AppendGetterSnapshot(log, GetterConverterExit, afterGetterDirty || action == GetterConverterUpdate, proposed, source, reads);
        AppendGetterCompletion(log, source, reads);
        return $"{string.Join(" | ", log)} | converters=1:error=none";
    }

    /// <summary>Appends native immediate, settled and subsequent clean-refresh observations.</summary>
    /// <param name="log">The expected trace.</param>
    /// <param name="source">The accepted source value.</param>
    /// <param name="reads">The completed source getter count.</param>
    private static void AppendGetterCompletion(List<string> log, string source, int reads)
    {
        AppendGetterSnapshot(log, "immediate", false, source, source, reads);
        AppendGetterSnapshot(log, "settled", false, source, source, reads);
        AppendGetterSnapshot(log, "recovered", false, source, source, reads + 1);
    }

    /// <summary>Appends an independently observed phase with no source setter call.</summary>
    /// <param name="log">The expected trace.</param>
    /// <param name="phase">The callback boundary.</param>
    /// <param name="dirty">The native pending proposal state.</param>
    /// <param name="target">The effective target value.</param>
    /// <param name="source">The actual source field value.</param>
    /// <param name="reads">The getter count since arming.</param>
    private static void AppendGetterSnapshot(List<string> log, string phase, bool dirty, string target, string source, int reads) =>
        log.Add($"{phase}:dirty={dirty}:target={target}:source={source}:writes=0:reads={reads}");

    /// <summary>Composes genuine source, target, converter and validation callbacks.</summary>
    /// <param name="action">The armed getter action.</param>
    private sealed class GetterLifetimeFixture(string action)
    {
        /// <summary>The actual source producer.</summary>
        private readonly GetterLifetimeSource _source = new();

        /// <summary>The genuine bound target.</summary>
        private readonly TextBox _target = new();

        /// <summary>The complete observed phases.</summary>
        private readonly List<string> _log = [];

        /// <summary>The installed expression.</summary>
        private BindingExpression _expression = null!;

        /// <summary>Enables callbacks after initial attachment.</summary>
        private bool _armed;

        /// <summary>Counts the one-shot getter callback.</summary>
        private int _calls;

        /// <summary>Counts forward conversions after arming.</summary>
        private int _converters;

        /// <summary>The getter count before arming.</summary>
        private int _initialReads;

        /// <summary>The setter count before arming.</summary>
        private int _initialWrites;

        /// <summary>Attaches the real pipeline and optionally leaves a rejected proposal pending.</summary>
        /// <param name="policy">The source-update trigger.</param>
        /// <param name="dirty">Whether to prepare a rejected edit.</param>
        internal void Attach(UpdateSourceTrigger policy, bool dirty)
        {
            _source.OnRead = GetterRead;
            var rule = new GetterRejectRule();
            var binding = new Binding(nameof(GetterLifetimeSource.Value))
            {
                Source = _source,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = policy,
                Converter = new Converter(Converted),
            };
            binding.ValidationRules.Add(rule);
            _expression = (BindingExpression)BindingOperations.SetBinding(_target, TextBox.TextProperty, binding);
            SettlePreparationTarget();
            if (dirty)
            {
                rule.Reject = true;
                _target.SetCurrentValue(TextBox.TextProperty, EditedValue);
                rule.Reject = false;
            }

            _initialReads = _source.Reads;
            _initialWrites = _source.Writes;
        }

        /// <summary>Executes one armed operation and a later independent recovery refresh.</summary>
        /// <param name="trigger">The driving operation.</param>
        /// <returns>The full trace and getter callback count.</returns>
        internal (string Trace, int Calls) Run(string trigger)
        {
            _armed = true;
            Snapshot("before");
            if (trigger == PreparationNotifyTrigger)
            {
                _source.Change(ChangedSourceValue);
            }
            else if (trigger == GetterSourceTrigger)
            {
                _expression.UpdateSource();
            }
            else
            {
                _expression.UpdateTarget();
            }

            Snapshot("immediate");
            SettlePreparationTarget();
            Snapshot("settled");
            _armed = false;
            _expression.UpdateTarget();
            Snapshot("recovered");
            return (string.Join(" | ", _log) + $" | converters={_converters}:error=none", _calls);
        }

        /// <summary>Captures final publication before a recovery refresh can hide an unchanged-value regression.</summary>
        /// <returns>The native source-write publication invariants.</returns>
        internal string RunSourceWrite()
        {
            _armed = true;
            _expression.UpdateSource();
            SettlePreparationTarget();
            var identity = ReferenceEquals(_expression, BindingOperations.GetBindingExpression(_target, TextBox.TextProperty));
            var writes = _source.Writes - _initialWrites;
            return $"target={_target.Text}:source={_source.Raw}:writes={writes}:dirty={_expression.IsDirty}:identity={identity}:converters={_converters}:calls={_calls}";
        }

        /// <summary>Runs application source reentry while the getter is genuinely executing.</summary>
        private void GetterRead()
        {
            if (!_armed || _calls != 0)
            {
                return;
            }

            _calls++;
            Snapshot("getter-enter");
            if (action == GetterExplicitUpdate)
            {
                _expression.UpdateSource();
            }
            else
            {
                ApplyGetterEdit();
            }

            Snapshot("getter-after");
        }

        /// <summary>Performs target edits, an extra read or a nested genuine source notification.</summary>
        private void ApplyGetterEdit()
        {
            if (action == GetterNestedRead)
            {
                _ = _source.Value;
                Snapshot("after-read");
            }

            if (action == GetterNestedNotification)
            {
                _source.Change(GetterNewestValue);
            }

            if (action == PreparationLocalAction)
            {
                _target.SetValue(TextBox.TextProperty, GetterNestedValue);
            }
            else
            {
                _target.SetCurrentValue(TextBox.TextProperty, GetterNestedValue);
            }
        }

        /// <summary>Captures the forward converter and optionally requests an explicit source update.</summary>
        private void Converted()
        {
            if (!_armed)
            {
                return;
            }

            _converters++;
            Snapshot(GetterConverterEntry);
            if (action == GetterConverterUpdate)
            {
                _expression.UpdateSource();
            }

            Snapshot(GetterConverterExit);
        }

        /// <summary>Records raw source state without invoking its application getter.</summary>
        /// <param name="phase">The actual callback boundary.</param>
        private void Snapshot(string phase) =>
            _log.Add($"{phase}:dirty={_expression.IsDirty}:target={_target.Text}:source={_source.Raw}:writes={_source.Writes - _initialWrites}:reads={_source.Reads - _initialReads}");
    }

    /// <summary>Counts actual property reads and writes without observational getter side effects.</summary>
    private sealed class GetterLifetimeSource : INotifyPropertyChanged
    {
        /// <summary>The true source field.</summary>
        private string _value = FirstSourceValue;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets application getter reentry.</summary>
        public Action? OnRead { get; set; }

        /// <summary>Gets actual getter calls.</summary>
        public int Reads { get; private set; }

        /// <summary>Gets actual setter calls.</summary>
        public int Writes { get; private set; }

        /// <summary>Gets source state without invoking its observed getter.</summary>
        public string Raw => _value;

        /// <summary>Gets or sets the real observed value.</summary>
        public string Value
        {
            get
            {
                Reads++;
                OnRead?.Invoke();
                return _value;
            }

            set
            {
                Writes++;
                _value = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        }

        /// <summary>Raises a source notification without calling its setter.</summary>
        /// <param name="value">The new field value.</param>
        public void Change(string value)
        {
            _value = value;
            PropertyChanged?.Invoke(this, new(nameof(Value)));
        }
    }

    /// <summary>Leaves a dirty proposal pending even for PropertyChanged source policies.</summary>
    private sealed class GetterRejectRule : ValidationRule
    {
        /// <summary>Gets or sets whether the setup edit must remain pending.</summary>
        public bool Reject { get; set; }

        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo) => Reject ? new(false, "rejected") : ValidationResult.ValidResult;
    }
}
