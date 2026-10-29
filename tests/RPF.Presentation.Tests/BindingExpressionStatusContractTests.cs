// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text;
#if NATIVE_WPF
using System.Windows.Threading;
#endif

namespace RPF.Presentation.Tests;

/// <summary>Verifies the public binding status contract and stable lifecycle states.</summary>
[NotInParallel]
public sealed class BindingExpressionStatusContractTests
{
    /// <summary>The target value proposed to a source update.</summary>
    private const string ProposedText = "changed";

    /// <summary>The nested binding path used by recovery cases.</summary>
    private const string ChildValuePath = "Child.Value";

    /// <summary>The fallback used by unavailable source and converter tests.</summary>
    private const string FallbackText = "fallback";

    /// <summary>The value used when a failed source path recovers.</summary>
    private const string RecoveredText = "recovered";

    /// <summary>The numeric fallback used for a failed opacity conversion.</summary>
    private const double FallbackOpacity = 0.25;

    /// <summary>The nullable-number target's position in the conversion matrix.</summary>
    private const int NullableNumberKind = 2;

    /// <summary>The stable names and numeric values of the public binding status members.</summary>
    private const string ExpectedStatusValues = "Unattached=0,Inactive=1,Active=2,Detached=3,AsyncRequestPending=4,PathError=5,UpdateTargetError=6,UpdateSourceError=7";

    /// <summary>Controls the source-update behavior used by the status regression.</summary>
    private enum SourceUpdateFailure
    {
        /// <summary>Transfers the converted value.</summary>
        None,

        /// <summary>Throws from the source setter.</summary>
        ThrowSetter,

        /// <summary>Returns the unset sentinel from ConvertBack.</summary>
        Unset,

        /// <summary>Returns the do-nothing sentinel from ConvertBack.</summary>
        DoNothing,
    }

    /// <summary>Checks the public status property shape and exact enum values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StatusApiHasStablePublicShapeAndValues()
    {
        var property = typeof(BindingExpressionBase).GetProperty(
            nameof(BindingExpressionBase.Status),
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var actualValues = new StringBuilder();
        foreach (var name in Enum.GetNames<BindingStatus>())
        {
            if (actualValues.Length > 0)
            {
                _ = actualValues.Append(',');
            }

            _ = actualValues.Append(name).Append('=').Append((int)Enum.Parse<BindingStatus>(name));
        }

        await Assert.That(property is not null).IsTrue();
        await Assert.That(property!.PropertyType).IsEqualTo(typeof(BindingStatus));
        await Assert.That(property.GetMethod is { IsPublic: true, IsStatic: false, IsVirtual: false }).IsTrue();
        await Assert.That(property.SetMethod is null).IsTrue();
        await Assert.That(actualValues.ToString()).IsEqualTo(ExpectedStatusValues);
    }

    /// <summary>Checks active, path-error, and detached states on retained expressions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StatusTracksActivationPathFailureAndClearBinding()
    {
        var result = await OnSta(static () =>
        {
            var source = new Source { Text = "value" };
            var activeTarget = new TextBlock();
            var activeBinding = new Binding(nameof(Source.Text)) { Source = source };
            var active = BindingOperations.SetBinding(
                activeTarget,
                TextBlock.TextProperty,
                activeBinding);
            var activeStatus = active.Status;

            var pathErrorTarget = new TextBlock();
            var missingBinding = new Binding("Missing") { Source = source };
            var pathError = BindingOperations.SetBinding(
                pathErrorTarget,
                TextBlock.TextProperty,
                missingBinding);

            BindingOperations.ClearBinding(activeTarget, TextBlock.TextProperty);
            return (
                activeStatus,
                pathErrorStatus: pathError.Status,
                detached: active.Status);
        });

        await Assert.That(result.activeStatus).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.pathErrorStatus).IsEqualTo(BindingStatus.PathError);
        await Assert.That(result.detached).IsEqualTo(BindingStatus.Detached);
    }

    /// <summary>Checks native path resolution distinguishes path failures from valid null values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StatusReportsNativePathResolutionFailuresAndValidNull()
    {
        var result = await OnSta(static () =>
        {
            var nullDataContext = GetPathStatus(null, nameof(PathSource.Value));
            var missingMember = GetPathStatus(new(), nameof(PathSource.Value));
            var missingIntermediate = GetPathStatus(new(), ChildValuePath);
            var nullIntermediate = GetPathStatus(new PathSource(), ChildValuePath);
            var validNull = GetPathStatus(new PathSource { Value = null }, nameof(PathSource.Value));
            return (nullDataContext, missingMember, missingIntermediate, nullIntermediate, validNull);
        });

        await Assert.That(result.nullDataContext).IsEqualTo(BindingStatus.PathError);
        await Assert.That(result.missingMember).IsEqualTo(BindingStatus.PathError);
        await Assert.That(result.missingIntermediate).IsEqualTo(BindingStatus.PathError);
        await Assert.That(result.nullIntermediate).IsEqualTo(BindingStatus.PathError);
        await Assert.That(result.validNull).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Checks getter UnsetValue and path errors retain their native fallback status behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StatusDistinguishesUnsetGetterFromMissingPathWithFallback()
    {
        var result = await OnSta(static () =>
        {
            var unsetWithoutFallback = GetPathStatus(
                new PathSource { Value = DependencyProperty.UnsetValue },
                nameof(PathSource.Value));
            var unsetWithFallback = GetPathStatus(
                new PathSource { Value = DependencyProperty.UnsetValue },
                nameof(PathSource.Value),
                FallbackText);
            var missingWithFallback = GetPathStatus(new(), nameof(PathSource.Value), FallbackText);
            return (unsetWithoutFallback, unsetWithFallback, missingWithFallback);
        });

        await Assert.That(result.unsetWithoutFallback).IsEqualTo(BindingStatus.UpdateTargetError);
        await Assert.That(result.unsetWithFallback).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.missingWithFallback).IsEqualTo(BindingStatus.PathError);
    }

    /// <summary>Checks a failed terminal getter retains its observer and follows unavailable-value fallback policy.</summary>
    /// <param name="fallback">Whether an explicit fallback is available.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task StatusTracksGetterFailureAndNotificationRecovery(bool fallback)
    {
        var result = await OnSta(() =>
        {
            var source = new FailingGetterSource { ThrowOnGet = true };
            var target = new TextBlock();
            var binding = new Binding(nameof(FailingGetterSource.Value)) { Source = source };
            if (fallback)
            {
                binding.FallbackValue = FallbackText;
            }

            var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, binding);
            PumpIdle();
            var failed = expression.Status;
            var failedText = target.Text;
            var hasValidationError = expression.HasValidationError;
            source.ThrowOnGet = false;
            source.Notify();
            PumpIdle();
            var recovered = expression.Status;
            var recoveredText = target.Text;
            source.ThrowOnGet = true;
            source.Notify();
            PumpIdle();
            return (failed, failedText, hasValidationError, recovered, recoveredText,
                restored: expression.Status, restoredText: target.Text,
                sameExpression: ReferenceEquals(expression, BindingOperations.GetBindingExpression(target, TextBlock.TextProperty)));
        });

        var expectedFailure = fallback ? BindingStatus.Active : BindingStatus.UpdateTargetError;
        var expectedText = fallback ? FallbackText : string.Empty;
        await Assert.That(result.failed).IsEqualTo(expectedFailure);
        await Assert.That(result.failedText).IsEqualTo(expectedText);
        await Assert.That(result.hasValidationError).IsFalse();
        await Assert.That(result.recovered).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.recoveredText).IsEqualTo(RecoveredText);
        await Assert.That(result.restored).IsEqualTo(expectedFailure);
        await Assert.That(result.restoredText).IsEqualTo(expectedText);
        await Assert.That(result.sameExpression).IsTrue();
    }

    /// <summary>Checks native status transitions for converter sentinels and fallback values.</summary>
    /// <param name="textBox">Whether the target is a TextBox instead of a TextBlock.</param>
    /// <param name="unset">Whether the converter returns UnsetValue instead of DoNothing.</param>
    /// <param name="fallback">Whether the binding has an explicit fallback value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, false, true)]
    [Arguments(false, true, false)]
    [Arguments(false, true, true)]
    [Arguments(true, false, false)]
    [Arguments(true, false, true)]
    [Arguments(true, true, false)]
    [Arguments(true, true, true)]
    public async Task StatusTracksConverterSentinelsAndRecovery(bool textBox, bool unset, bool fallback)
    {
        var result = await OnSta(() => ObserveConverterStatus(textBox, unset, fallback));
        var expectedInitial = !unset && fallback ? BindingStatus.Active : BindingStatus.UpdateTargetError;
        var expectedRestored = unset ? BindingStatus.UpdateTargetError : BindingStatus.Active;
        await Assert.That(result.initial).IsEqualTo(expectedInitial);
        await Assert.That(result.recovered).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.restored).IsEqualTo(expectedRestored);
        await Assert.That(result.detached).IsEqualTo(BindingStatus.Detached);
    }

    /// <summary>Checks automatic conversion failure remains an error when a fallback is supplied.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StatusReportsAutomaticConversionFailureWithFallback()
    {
        var result = await OnSta(static () =>
        {
            var target = new TextBlock();
            var binding = new Binding(nameof(Source.Text))
            {
                Source = new Source { Text = "not-a-number" },
                FallbackValue = FallbackOpacity,
            };
            var expression = BindingOperations.SetBinding(target, UIElement.OpacityProperty, binding);
            return (expression.Status, target.Opacity);
        });

        await Assert.That(result.Status).IsEqualTo(BindingStatus.UpdateTargetError);
        await Assert.That(result.Opacity).IsEqualTo(FallbackOpacity);
    }

    /// <summary>Checks default DBNull handling separately from application conversion and fallback.</summary>
    /// <param name="kind">The target type: string, object, nullable number, or number.</param>
    /// <param name="userConverter">Whether an application converter returns DBNull unchanged.</param>
    /// <param name="fallback">Whether an explicit valid fallback is supplied.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0, false, false)]
    [Arguments(0, false, true)]
    [Arguments(0, true, false)]
    [Arguments(0, true, true)]
    [Arguments(1, false, false)]
    [Arguments(1, false, true)]
    [Arguments(1, true, false)]
    [Arguments(1, true, true)]
    [Arguments(2, false, false)]
    [Arguments(2, false, true)]
    [Arguments(2, true, false)]
    [Arguments(2, true, true)]
    [Arguments(3, false, false)]
    [Arguments(3, false, true)]
    [Arguments(3, true, false)]
    [Arguments(3, true, true)]
    public async Task DatabaseNullConversionTracksTargetTypeConverterAndFallback(int kind, bool userConverter, bool fallback)
    {
        var result = await OnSta(() =>
        {
            var property = DatabaseNullTarget.Properties[kind];
            var target = new DatabaseNullTarget();
            var source = new PathSource { Value = DBNull.Value };
            var binding = new Binding(nameof(PathSource.Value)) { Source = source };
            if (userConverter)
            {
                binding.Converter = new StatusConverter { Result = DBNull.Value };
            }

            var fallbackValue = kind == 0 ? (object)FallbackText : FallbackOpacity;
            if (fallback)
            {
                binding.FallbackValue = fallbackValue;
            }

            var expression = BindingOperations.SetBinding(target, property, binding);
            PumpIdle();
            return (expression.Status, value: target.GetValue(property), expression.HasValidationError);
        });

        var succeeds = userConverter ? kind < NullableNumberKind : kind == NullableNumberKind;
        var expectedStatus = succeeds || (!userConverter && fallback)
            ? BindingStatus.Active
            : BindingStatus.UpdateTargetError;
        var expectedValue = GetDatabaseNullExpectedValue(kind, userConverter, fallback);
        await Assert.That(result.Status).IsEqualTo(expectedStatus);
        await Assert.That(result.value).IsEqualTo(expectedValue);
        await Assert.That(result.HasValidationError).IsFalse();
    }

    /// <summary>Checks a source notification recovers from DBNull and restores its fallback status.</summary>
    /// <param name="fallback">Whether an explicit fallback keeps the unavailable transfer active.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DatabaseNullStatusRecoversAndRestoresOnSourceNotification(bool fallback)
    {
        var result = await OnSta(() =>
        {
            var target = new TextBlock();
            var source = new PathSource { Value = DBNull.Value };
            var binding = new Binding(nameof(PathSource.Value)) { Source = source };
            if (fallback)
            {
                binding.FallbackValue = FallbackText;
            }

            var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, binding);
            var initial = expression.Status;
            source.Value = RecoveredText;
            source.Notify(nameof(PathSource.Value));
            PumpIdle();
            var recovered = expression.Status;
            var recoveredText = target.Text;
            source.Value = DBNull.Value;
            source.Notify(nameof(PathSource.Value));
            PumpIdle();
            return (initial, recovered, recoveredText, restored: expression.Status, target.Text);
        });

        var unavailable = fallback ? BindingStatus.Active : BindingStatus.UpdateTargetError;
        await Assert.That(result.initial).IsEqualTo(unavailable);
        await Assert.That(result.recovered).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.recoveredText).IsEqualTo(RecoveredText);
        await Assert.That(result.restored).IsEqualTo(unavailable);
        await Assert.That(result.Text).IsEqualTo(fallback ? FallbackText : string.Empty);
    }

    /// <summary>Checks explicit null replacement takes precedence over DBNull implicit conversion.</summary>
    /// <param name="userConverter">Whether DBNull is returned by an application converter.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DatabaseNullUsesExplicitTargetNullValue(bool userConverter)
    {
        var result = await OnSta(() =>
        {
            var target = new TextBlock();
            var binding = new Binding(nameof(PathSource.Value))
            {
                Source = new PathSource { Value = DBNull.Value },
                TargetNullValue = RecoveredText,
                FallbackValue = FallbackText,
            };
            if (userConverter)
            {
                binding.Converter = new StatusConverter { Result = DBNull.Value };
            }

            var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, binding);
            return (expression.Status, target.Text);
        });

        await Assert.That(result.Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.Text).IsEqualTo(RecoveredText);
    }

    /// <summary>Checks recovered path status is visible to the converter during notification transfer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RecoveredPathStatusIsActiveInsideConverter()
    {
        var result = await OnSta(static () =>
        {
            var target = new TextBlock();
            var source = new PathSource();
            var seen = new List<BindingStatus>();
            var converter = new StatusConverter { Result = "converted" };
            converter.Reading = () => seen.Add(BindingOperations.GetBindingExpression(target, TextBlock.TextProperty)!.Status);
            var binding = new Binding(ChildValuePath) { Source = source, Converter = converter };
            var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, binding);
            var initial = expression.Status;
            source.Child = new ChildSource { Value = RecoveredText };
            source.Notify(nameof(PathSource.Child));
            PumpIdle();
            return (initial, final: expression.Status, observed: string.Join(",", seen));
        });

        await Assert.That(result.initial).IsEqualTo(BindingStatus.PathError);
        await Assert.That(result.observed).IsEqualTo(nameof(BindingStatus.Active));
        await Assert.That(result.final).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Checks an explicit target refresh exposes Active before getter and converter callbacks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitTargetRefreshShowsActiveInsideCallbacksAfterError()
    {
        var result = await OnSta(static () =>
        {
            var target = new TextBlock();
            var source = new CallbackSource();
            var converter = new StatusConverter { Result = DependencyProperty.UnsetValue };
            var seen = new List<BindingStatus>();
            void Record() => seen.Add(BindingOperations.GetBindingExpression(target, TextBlock.TextProperty)!.Status);
            source.Reading = Record;
            converter.Reading = Record;
            var binding = new Binding(nameof(CallbackSource.Value)) { Source = source, Converter = converter };
            var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, binding);
            var initial = expression.Status;
            converter.Result = RecoveredText;
            expression.UpdateTarget();
            var recovered = expression.Status;
            converter.Result = DependencyProperty.UnsetValue;
            expression.UpdateTarget();
            return (initial, recovered, final: expression.Status, observed: string.Join(",", seen));
        });

        await Assert.That(result.initial).IsEqualTo(BindingStatus.UpdateTargetError);
        await Assert.That(result.recovered).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.final).IsEqualTo(BindingStatus.UpdateTargetError);
        await Assert.That(result.observed).IsEqualTo("Active,Active,Active,Active,Active,Active");
    }

    /// <summary>Checks OneWay path recovery while OneTime retains its initial path error.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StatusRecoversForOneWayButNotOneTimeAfterNullIntermediateChanges()
    {
        var result = await OnSta(static () =>
        {
            var oneWay = ObserveRecovery(BindingMode.OneWay);
            var oneTime = ObserveRecovery(BindingMode.OneTime);
            return (oneWay, oneTime);
        });

        await Assert.That(result.oneWay.initial).IsEqualTo(BindingStatus.PathError);
        await Assert.That(result.oneWay.recovered).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.oneTime.initial).IsEqualTo(BindingStatus.PathError);
        await Assert.That(result.oneTime.recovered).IsEqualTo(BindingStatus.PathError);
    }

    /// <summary>Checks source setter exceptions and ConvertBack sentinels against native WPF status transitions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StatusTracksSourceUpdateFailureSentinelsAndRecovery()
    {
        var result = await OnSta(static () =>
        {
            var setter = ObserveSourceUpdateFailure(SourceUpdateFailure.ThrowSetter);
            var unset = ObserveSourceUpdateFailure(SourceUpdateFailure.Unset);
            var doNothing = ObserveSourceUpdateFailure(SourceUpdateFailure.DoNothing);
            var nested = ObserveNestedSourceUpdateFailure();
            return (setter, unset, doNothing, nested);
        });

        await Assert.That(result.setter.initial).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.setter.failed).IsEqualTo(BindingStatus.UpdateSourceError);
        await Assert.That(result.setter.failedSource).IsEqualTo(SourceUpdateModel.InitialValue);
        await Assert.That(result.setter.failedTarget).IsEqualTo(ProposedText);
        await Assert.That(result.setter.recovered).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.setter.recoveredSource).IsEqualTo(RecoveredText);
        await Assert.That(result.setter.recoveredTarget).IsEqualTo(RecoveredText);
        await Assert.That(result.setter.sameExpression).IsTrue();

        await Assert.That(result.unset.failed).IsEqualTo(BindingStatus.UpdateSourceError);
        await Assert.That(result.unset.failedSource).IsEqualTo(SourceUpdateModel.InitialValue);
        await Assert.That(result.unset.recovered).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.unset.recoveredSource).IsEqualTo(RecoveredText);

        await Assert.That(result.doNothing.failed).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.doNothing.failedSource).IsEqualTo(SourceUpdateModel.InitialValue);
        await Assert.That(result.doNothing.recovered).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.doNothing.recoveredSource).IsEqualTo(RecoveredText);

        await Assert.That(result.nested.nestedUpdate).IsEqualTo(BindingStatus.Active);
        await Assert.That(result.nested.final).IsEqualTo(BindingStatus.UpdateSourceError);
        await Assert.That(result.nested.source).IsEqualTo(ProposedText);
        await Assert.That(result.nested.sameExpression).IsTrue();
    }

    /// <summary>Gets the native DBNull result independently of the observed expression.</summary>
    /// <param name="kind">The target type in the conversion matrix.</param>
    /// <param name="userConverter">Whether an application converter handles the raw value.</param>
    /// <param name="fallback">Whether an explicit fallback is supplied.</param>
    /// <returns>The expected effective target value.</returns>
    private static object? GetDatabaseNullExpectedValue(int kind, bool userConverter, bool fallback) =>
        (kind, userConverter, fallback) switch
        {
            (0, true, _) or (0, false, false) => string.Empty,
            (1, true, _) => DBNull.Value,
            (NullableNumberKind, false, _) or (1, false, false) or (NullableNumberKind, true, false) => null,
            (0, false, true) => FallbackText,
            (_, _, true) => FallbackOpacity,
            _ => 1.0,
        };

    /// <summary>Captures the outer source-setter failure around a successful nested update.</summary>
    /// <returns>The nested and final status, resulting source value, and expression identity.</returns>
    private static (BindingStatus nestedUpdate, BindingStatus final, string source, bool sameExpression) ObserveNestedSourceUpdateFailure()
    {
        var source = new SourceUpdateModel { ThrowOnSet = true };
        var target = new TextBox();
        var binding = new Binding(nameof(SourceUpdateModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            ValidatesOnExceptions = true,
            NotifyOnValidationError = true,
        };
        var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, binding);
        var nested = false;
        var nestedUpdate = BindingStatus.Unattached;
        target.AddHandler(Validation.ErrorEvent, new EventHandler<ValidationErrorEventArgs>((_, args) =>
        {
            if (args.Action != ValidationErrorEventAction.Added || nested)
            {
                return;
            }

            nested = true;
            source.ThrowOnSet = false;
            expression.UpdateSource();
            nestedUpdate = expression.Status;
        }));
        target.Text = ProposedText;
        expression.UpdateSource();
        return (
            nestedUpdate,
            expression.Status,
            source.Value,
            ReferenceEquals(expression, BindingOperations.GetBindingExpression(target, TextBox.TextProperty)));
    }

    /// <summary>Captures a failed explicit source update followed by a successful update.</summary>
    /// <param name="failure">The source-update failure mode.</param>
    /// <returns>The status and values before and after recovery.</returns>
    private static (
        BindingStatus initial,
        BindingStatus failed,
        string failedSource,
        string failedTarget,
        BindingStatus recovered,
        string recoveredSource,
        string recoveredTarget,
        bool sameExpression) ObserveSourceUpdateFailure(SourceUpdateFailure failure)
    {
        var source = new SourceUpdateModel { ThrowOnSet = failure == SourceUpdateFailure.ThrowSetter };
        var converter = new SourceUpdateConverter { Failure = failure };
        var target = new TextBox();
        var binding = new Binding(nameof(SourceUpdateModel.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            Converter = converter,
        };
        var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, binding);
        var initial = expression.Status;
        target.Text = ProposedText;
        expression.UpdateSource();
        var failed = expression.Status;
        var failedSource = source.Value;
        var failedTarget = target.Text;

        source.ThrowOnSet = false;
        converter.Failure = SourceUpdateFailure.None;
        target.Text = RecoveredText;
        expression.UpdateSource();
        return (
            initial,
            failed,
            failedSource,
            failedTarget,
            expression.Status,
            source.Value,
            target.Text,
            ReferenceEquals(expression, BindingOperations.GetBindingExpression(target, TextBox.TextProperty)));
    }

    /// <summary>Creates a binding and returns its status after the initial path evaluation.</summary>
    /// <param name="dataContext">The source context.</param>
    /// <param name="path">The source path.</param>
    /// <param name="fallback">The optional fallback value.</param>
    /// <returns>The binding status.</returns>
    private static BindingStatus GetPathStatus(object? dataContext, string path, object? fallback = null)
    {
        var target = new TextBlock { DataContext = dataContext };
        var binding = new Binding(path);
        if (fallback is not null)
        {
            binding.FallbackValue = fallback;
        }

        var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, binding);
        PumpIdle();
        var status = expression.Status;
        BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        return status;
    }

    /// <summary>Observes initial, recovered, restored, and detached converter status.</summary>
    /// <param name="textBox">Whether to use a TextBox target.</param>
    /// <param name="unset">Whether to use UnsetValue as the sentinel.</param>
    /// <param name="fallback">Whether to supply a fallback value.</param>
    /// <returns>The status observed at each transition.</returns>
    private static (BindingStatus initial, BindingStatus recovered, BindingStatus restored, BindingStatus detached) ObserveConverterStatus(bool textBox, bool unset, bool fallback)
    {
        FrameworkElement target = textBox ? new TextBox() : new TextBlock();
        var property = textBox ? TextBox.TextProperty : TextBlock.TextProperty;
        var sentinel = unset ? DependencyProperty.UnsetValue : Binding.DoNothing;
        var converter = new StatusConverter { Result = sentinel };
        var binding = new Binding(nameof(Source.Text)) { Source = new Source { Text = "source" }, Converter = converter };
        if (fallback)
        {
            binding.FallbackValue = FallbackText;
        }

        var expression = BindingOperations.SetBinding(target, property, binding);
        var initial = expression.Status;
        converter.Result = "converted";
        expression.UpdateTarget();
        var recovered = expression.Status;
        converter.Result = sentinel;
        expression.UpdateTarget();
        var restored = expression.Status;
        BindingOperations.ClearBinding(target, property);
        return (initial, recovered, restored, expression.Status);
    }

    /// <summary>Observes the status before and after a missing intermediate value is supplied.</summary>
    /// <param name="mode">The source binding mode.</param>
    /// <returns>The initial and recovered statuses.</returns>
    private static (BindingStatus initial, BindingStatus recovered) ObserveRecovery(BindingMode mode)
    {
        var source = new PathSource();
        var target = new TextBlock { DataContext = source };
        var binding = new Binding(ChildValuePath) { Mode = mode };
        var expression = BindingOperations.SetBinding(
            target,
            TextBlock.TextProperty,
            binding);
        PumpIdle();
        var initial = expression.Status;
        source.Child = new ChildSource { Value = RecoveredText };
        source.Notify(nameof(PathSource.Child));
        PumpIdle();
        return (initial, expression.Status);
    }

    /// <summary>Processes queued binding work on native WPF; the compatibility backend updates synchronously.</summary>
    private static void PumpIdle()
    {
#if NATIVE_WPF
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
#else
        // The compatibility backend processes binding work synchronously.
#endif
    }

    /// <summary>Runs an action on an STA thread for native WPF, or inline for the compatibility backend.</summary>
    /// <typeparam name="T">The observed result type.</typeparam>
    /// <param name="action">The action to run.</param>
    /// <returns>The resulting observation.</returns>
    private static Task<T> OnSta<T>(Func<T> action)
    {
#if NATIVE_WPF
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                _ = Dispatcher.CurrentDispatcher;
                completion.SetResult(action());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true, Name = "Binding status native WPF test" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
#else
        return Task.FromResult(action());
#endif
    }

    /// <summary>Provides a simple binding source.</summary>
    private sealed class Source
    {
        /// <summary>Gets or sets the source text value.</summary>
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>Provides a terminal getter that can recover through its retained property notification.</summary>
    private sealed class FailingGetterSource : INotifyPropertyChanged
    {
        /// <summary>Occurs when the failed getter should be read again.</summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets whether the source getter fails.</summary>
        public bool ThrowOnGet { get; set; }

        /// <summary>Gets the source value or throws an ordinary application exception.</summary>
        public string Value => ThrowOnGet ? throw new InvalidOperationException("source getter failed") : RecoveredText;

        /// <summary>Requests another read of the source value.</summary>
        public void Notify() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
    }

    /// <summary>Provides binding path members and explicit property-change notification.</summary>
    private sealed class PathSource : INotifyPropertyChanged
    {
        /// <summary>Occurs when a source property changes.</summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the value returned by the binding getter.</summary>
        public object? Value { get; set; }

        /// <summary>Gets or sets the next object in the binding path.</summary>
        public ChildSource? Child { get; set; }

        /// <summary>Raises <see cref="PropertyChanged"/> for the specified property.</summary>
        /// <param name="propertyName">The changed property name.</param>
        public void Notify(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>Provides the terminal value for the nested binding path.</summary>
    private sealed class ChildSource
    {
        /// <summary>Gets or sets the nested binding value.</summary>
        public string? Value { get; set; }
    }

    /// <summary>Returns an adjustable value to exercise converter status transitions.</summary>
    private sealed class StatusConverter : IValueConverter
    {
        /// <summary>Gets or sets the next converter result.</summary>
        public object? Result { get; set; }

        /// <summary>Gets or sets the callback invoked during conversion.</summary>
        public Action? Reading { get; set; }

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            Reading?.Invoke();
            return Result;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
    }

    /// <summary>Provides a source getter that can observe its owning binding status.</summary>
    private sealed class CallbackSource
    {
        /// <summary>Gets or sets the getter callback.</summary>
        public Action? Reading { get; set; }

        /// <summary>Gets the source value after running the callback.</summary>
        public string Value
        {
            get
            {
                Reading?.Invoke();
                return "source";
            }
        }
    }

    /// <summary>Provides a writable source property that can throw during transfer.</summary>
    private sealed class SourceUpdateModel
    {
        /// <summary>The initial writable source text.</summary>
        public const string InitialValue = "initial";

        /// <summary>Gets or sets whether assigning the source value throws.</summary>
        public bool ThrowOnSet { get; set; }

        /// <summary>Gets or sets the bound source value.</summary>
        public string Value
        {
            get => field;
            set
            {
                if (ThrowOnSet)
                {
                    throw new InvalidOperationException("source setter failed");
                }

                field = value;
            }
        } = InitialValue;
    }

    /// <summary>Supplies distinct dependency-property target types for DBNull conversion.</summary>
    private sealed class DatabaseNullTarget : FrameworkElement
    {
        /// <summary>The string, object, nullable-number and number properties in test argument order.</summary>
        internal static readonly DependencyProperty[] Properties =
        [
            DependencyProperty.Register("Text", typeof(string), typeof(DatabaseNullTarget), new(string.Empty)),
            DependencyProperty.Register("Item", typeof(object), typeof(DatabaseNullTarget), new(null)),
            DependencyProperty.Register("NullableNumber", typeof(double?), typeof(DatabaseNullTarget), new(null)),
            DependencyProperty.Register("Number", typeof(double), typeof(DatabaseNullTarget), new(1.0)),
        ];
    }

    /// <summary>Returns native source-update sentinels for failure and normal values during recovery.</summary>
    private sealed class SourceUpdateConverter : IValueConverter
    {
        /// <summary>Gets or sets the current ConvertBack behavior.</summary>
        public SourceUpdateFailure Failure { get; set; }

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Failure switch
        {
            SourceUpdateFailure.Unset => DependencyProperty.UnsetValue,
            SourceUpdateFailure.DoNothing => Binding.DoNothing,
            _ => value,
        };
    }
}
