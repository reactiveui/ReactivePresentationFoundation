// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Checks initial source-getter target edits against native WPF edge traces.</summary>
[NotInParallel]
public sealed class BindingSourceTransferDirtyParityInitialEdgeTests
{
    /// <summary>Checks all initial source-getter edge traces against native WPF.</summary>
    /// <param name="scenario">The oracle scenario name.</param>
    /// <param name="expectedState">The semicolon-separated final state fields.</param>
    /// <param name="expectedCallbacksFirst">The first part of the expected callback trace.</param>
    /// <param name="expectedCallbacksSecond">The remaining expected callback trace.</param>
    /// <returns>The TUnit assertion task.</returns>
    [Test]
    [Arguments(
        "normalized",
        "normalized:bad;normalized:bad;False;Active;False;0;3;1",
        "get:1|getter:raise-property|property:Value|get:2|getter:before-set-current|",
        "set:bad|setter:raise-property:normalized:bad|property:Value|get:3|getter:after-set-current")]
    [Arguments(
        "validation",
        "initial;initial;False;Active;False;0;2;0",
        "get:1|getter:raise-property|property:Value|get:2|getter:before-set-current|",
        "validation:Added|getter:after-set-current|validation:Removed")]
    [Arguments(
        "unset",
        "initial;initial;False;Active;False;0;2;0",
        "get:1|getter:raise-property|property:Value|get:2|convert:initial|getter:before-set-current|",
        "convert-back:bad->UnsetValue|validation:Added|getter:after-set-current|convert:initial|validation:Removed")]
    [Arguments(
        "doNothing",
        "initial;initial;False;Active;False;0;2;0",
        "get:1|getter:raise-property|property:Value|get:2|convert:initial|getter:before-set-current|",
        "convert-back:bad->DoNothing|getter:after-set-current|convert:initial")]
    [Arguments(
        "setterThrow",
        "initial;initial;False;Active;False;0;2;1",
        "get:1|getter:raise-property|property:Value|get:2|getter:before-set-current|",
        "set:bad|validation:Added|getter:after-set-current|validation:Removed")]
    public async Task InitialGetterTransferEdgeMatchesNative(string scenario, string expectedState, string expectedCallbacksFirst, string expectedCallbacksSecond)
    {
        var result = await OnTargetThread(() => RunScenario(scenario));
        var expectedParts = expectedState.Split(';');

        await Assert.That(result.Target).IsEqualTo(expectedParts[0]);
        await Assert.That(result.Source).IsEqualTo(expectedParts[1]);
        await Assert.That(result.Dirty).IsEqualTo(bool.Parse(expectedParts[2]));
        await Assert.That(result.Status.ToString()).IsEqualTo(expectedParts[3]);
        await Assert.That(result.HasError).IsEqualTo(bool.Parse(expectedParts[4]));
        await Assert.That(result.ValidationErrors).IsEqualTo(int.Parse(expectedParts[5], CultureInfo.InvariantCulture));
        await Assert.That(result.Getters).IsEqualTo(int.Parse(expectedParts[6], CultureInfo.InvariantCulture));
        await Assert.That(result.Setters).IsEqualTo(int.Parse(expectedParts[7], CultureInfo.InvariantCulture));
        await Assert.That(string.Join('|', result.Callbacks)).IsEqualTo(string.Concat(expectedCallbacksFirst, expectedCallbacksSecond));
    }

    /// <summary>Runs one native-or-RPF initial getter edge scenario.</summary>
    /// <param name="scenario">The oracle scenario name.</param>
    /// <returns>The observable final state and callbacks.</returns>
    private static EdgeResult RunScenario(string scenario)
    {
        var textBox = new TextBox();
        var callbacks = new List<string>();
        var source = new EdgeSource(textBox, callbacks, scenario == "normalized", scenario == "setterThrow");
        var binding = new Binding(nameof(EdgeSource.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            Converter = scenario is "unset" or "doNothing" ? new EdgeConverter(scenario == "unset", callbacks) : null,
            ValidatesOnExceptions = true,
            NotifyOnValidationError = true,
        };
        if (scenario == "validation")
        {
            binding.ValidationRules.Add(new RejectBadRule());
        }

        textBox.AddHandler(Validation.ErrorEvent, new EventHandler<ValidationErrorEventArgs>((_, args) => callbacks.Add($"validation:{args.Action}")));
        source.PropertyChanged += (_, args) => callbacks.Add($"property:{args.PropertyName}");
        _ = BindingOperations.SetBinding(textBox, TextBox.TextProperty, binding);

        var expression = BindingOperations.GetBindingExpression(textBox, TextBox.TextProperty)!;
        return new(
            textBox.Text,
            source.RawValue,
            expression.IsDirty,
            expression.Status,
            Validation.GetHasError(textBox),
            Validation.GetErrors(textBox).Count,
            source.Getters,
            source.Setters,
            callbacks.ToArray());
    }

    /// <summary>Runs native WPF scenarios on an STA and RPF scenarios on the current thread.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The operation to run.</param>
    /// <returns>The scenario result.</returns>
    private static Task<T> OnTargetThread<T>(Func<T> action)
    {
#if NATIVE_WPF
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
#else
        return Task.FromResult(action());
#endif
    }

    /// <summary>Records a one-shot initial source getter reentry.</summary>
    /// <param name="target">The bound text box.</param>
    /// <param name="callbacks">The ordered callback transcript.</param>
    /// <param name="normalize">Whether the setter normalizes assigned values.</param>
    /// <param name="setterThrows">Whether the setter throws after recording the assignment.</param>
    private sealed class EdgeSource(TextBox target, List<string> callbacks, bool normalize, bool setterThrows) : INotifyPropertyChanged
    {
        /// <summary>Stores the source value independently of the observed getter.</summary>
        private readonly EdgeValue _value = new();

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the source getter count.</summary>
        public int Getters { get; private set; }

        /// <summary>Gets the source setter count.</summary>
        public int Setters { get; private set; }

        /// <summary>Gets the source value without invoking the observed getter.</summary>
        public string RawValue => _value.Current;

        /// <summary>Gets or sets the bound value and runs the first-getter nested edit.</summary>
        public string Value
        {
            get
            {
                Getters++;
                callbacks.Add($"get:{Getters}");
                if (!_value.FirstRead)
                {
                    _value.FirstRead = true;
                    callbacks.Add("getter:raise-property");
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
                    callbacks.Add("getter:before-set-current");
                    target.SetCurrentValue(TextBox.TextProperty, "bad");
                    callbacks.Add("getter:after-set-current");
                }

                return field;
            }

            set
            {
                Setters++;
                callbacks.Add($"set:{value}");
                if (setterThrows)
                {
                    throw new InvalidOperationException("setter rejected");
                }

                field = normalize ? $"normalized:{value}" : value;
                WriteRawValue(field);
                callbacks.Add($"setter:raise-property:{field}");
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
            }
        }
        = "initial";

        /// <summary>Writes the stored value without raising a source notification.</summary>
        /// <param name="value">The new backing value.</param>
        private void WriteRawValue(string value) => _value.Current = value;
    }

    /// <summary>Holds the backing value without invoking the bound source getter.</summary>
    private sealed class EdgeValue
    {
        /// <summary>Gets or sets whether the initial source getter has run.</summary>
        public bool FirstRead { get; set; }

        /// <summary>Gets or sets the source value.</summary>
        public string Current { get; set; } = "initial";
    }

    /// <summary>Rejects the target value used by the validation edge.</summary>
    private sealed class RejectBadRule : ValidationRule
    {
        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo) =>
            Equals(value, "bad") ? new ValidationResult(false, "rejected") : ValidationResult.ValidResult;
    }

    /// <summary>Records conversion callbacks and returns the selected transfer sentinel.</summary>
    /// <param name="unset">Whether ConvertBack returns UnsetValue instead of DoNothing.</param>
    /// <param name="callbacks">The ordered callback transcript.</param>
    private sealed class EdgeConverter(bool unset, List<string> callbacks) : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            callbacks.Add($"convert:{value}");
            return value;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            callbacks.Add($"convert-back:{value}->{(unset ? "UnsetValue" : "DoNothing")}");
            return unset ? DependencyProperty.UnsetValue : Binding.DoNothing;
        }
    }

    /// <summary>Captures all final observable edge state.</summary>
    /// <param name="Target">The final target value.</param>
    /// <param name="Source">The source backing value.</param>
    /// <param name="Dirty">Whether the expression remains dirty.</param>
    /// <param name="Status">The binding status.</param>
    /// <param name="HasError">Whether validation errors remain.</param>
    /// <param name="ValidationErrors">The final validation error count.</param>
    /// <param name="Getters">The getter count.</param>
    /// <param name="Setters">The setter count.</param>
    /// <param name="Callbacks">The full ordered callback trace.</param>
    private sealed record EdgeResult(
        string Target,
        string Source,
        bool Dirty,
        BindingStatus Status,
        bool HasError,
        int ValidationErrors,
        int Getters,
        int Setters,
        string[] Callbacks);
}
