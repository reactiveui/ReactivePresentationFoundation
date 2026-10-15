// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies bindings that target attached dependency properties.</summary>
public sealed class AttachedDependencyPropertyBindingTests
{
    /// <summary>The initial offset.</summary>
    private const double InitialOffset = 12D;

    /// <summary>The updated offset.</summary>
    private const double UpdatedOffset = 24D;

    /// <summary>The replacement offset.</summary>
    private const double ReplacementOffset = 36D;

    /// <summary>The first local offset.</summary>
    private const double FirstLocalOffset = 48D;

    /// <summary>The second local offset.</summary>
    private const double SecondLocalOffset = 60D;

    /// <summary>The default offset for each owner.</summary>
    private const double DefaultOffset = 0D;

    /// <summary>Verifies attached property owner instances keep their registered values independent.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task AttachedPropertyOwnersKeepIndependentDefaultsAndValues()
    {
        var firstOwner = new FirstOffsetOwner();
        var secondOwner = new SecondOffsetOwner();
        var firstDefault = firstOwner.GetValue(FirstOffsetOwner.OffsetProperty);
        var secondDefault = secondOwner.GetValue(SecondOffsetOwner.OffsetProperty);

        firstOwner.SetValue(FirstOffsetOwner.OffsetProperty, FirstLocalOffset);
        var firstValue = firstOwner.GetValue(FirstOffsetOwner.OffsetProperty);
        var secondValue = secondOwner.GetValue(SecondOffsetOwner.OffsetProperty);

        await Assert.That(firstDefault).IsEqualTo(DefaultOffset);
        await Assert.That(secondDefault).IsEqualTo(DefaultOffset);
        await Assert.That(firstValue).IsEqualTo(FirstLocalOffset);
        await Assert.That(secondValue).IsEqualTo(DefaultOffset);
    }

    /// <summary>Verifies an attached Canvas offset receives and tracks source notifications.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task CanvasLeftBindingTracksNotifyingSource()
    {
        var source = new Model { Offset = InitialOffset };
        var target = new Border();
        var expression = target.SetBinding(Canvas.LeftProperty, new Binding(nameof(Model.Offset)) { Source = source });
        var initial = target.GetValue(Canvas.LeftProperty);
        source.Offset = UpdatedOffset;
        var updated = target.GetValue(Canvas.LeftProperty);
        var retained = ReferenceEquals(target.GetBindingExpression(Canvas.LeftProperty), expression);
        expression.Dispose();

        await Assert.That(initial).IsEqualTo(InitialOffset);
        await Assert.That(updated).IsEqualTo(UpdatedOffset);
        await Assert.That(retained).IsTrue();
    }

    /// <summary>Verifies a two-way Canvas offset binding writes target changes to its source.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task CanvasLeftTwoWayBindingUpdatesSource()
    {
        var source = new Model { Offset = InitialOffset };
        var target = new Border();
        var expression = target.SetBinding(Canvas.LeftProperty, new Binding(nameof(Model.Offset))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
        });

        target.SetCurrentValue(Canvas.LeftProperty, UpdatedOffset);
        var sourceOffset = source.Offset;
        var targetOffset = target.GetValue(Canvas.LeftProperty);
        expression.Dispose();

        await Assert.That(targetOffset).IsEqualTo(UpdatedOffset);
        await Assert.That(sourceOffset).IsEqualTo(UpdatedOffset);
    }

    /// <summary>Verifies an attached template binding stays below local values and clears independently.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task CanvasLeftTemplateBindingRespectsLocalValueAndClearOperations()
    {
        var source = new Model { Offset = InitialOffset };
        var target = new Border();
        target.SetValue(Canvas.LeftProperty, FirstLocalOffset);
        var expression = target.SetTemplateBinding(Canvas.LeftProperty, new(nameof(Model.Offset)) { Source = source });
        var localValue = target.GetValue(Canvas.LeftProperty);

        source.Offset = UpdatedOffset;
        var localValueAfterSourceChange = target.GetValue(Canvas.LeftProperty);
        target.ClearValue(Canvas.LeftProperty);
        var templateValueAfterClearValue = target.GetValue(Canvas.LeftProperty);
        var expressionRetainedAfterClearValue = ReferenceEquals(target.GetBindingExpression(Canvas.LeftProperty), expression);

        target.ClearBinding(Canvas.LeftProperty);
        var defaultRestored = double.IsNaN((double)target.GetValue(Canvas.LeftProperty)!);
        expression.Dispose();

        await Assert.That(localValue).IsEqualTo(FirstLocalOffset);
        await Assert.That(localValueAfterSourceChange).IsEqualTo(FirstLocalOffset);
        await Assert.That(templateValueAfterClearValue).IsEqualTo(UpdatedOffset);
        await Assert.That(expressionRetainedAfterClearValue).IsTrue();
        await Assert.That(defaultRestored).IsTrue();
    }

    /// <summary>Verifies a local assignment replaces only its same-named attached property binding.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task LocalAssignmentReplacesOnlyMatchingOwnerBinding()
    {
        var firstSource = new Model { Offset = InitialOffset };
        var secondSource = new Model { Offset = UpdatedOffset };
        var target = new Border();
        var firstExpression = target.SetBinding(FirstOffsetOwner.OffsetProperty, new Binding(nameof(Model.Offset)) { Source = firstSource });
        var secondExpression = target.SetBinding(SecondOffsetOwner.OffsetProperty, new Binding(nameof(Model.Offset)) { Source = secondSource });

        target.SetValue(FirstOffsetOwner.OffsetProperty, FirstLocalOffset);
        var firstExpressionCleared = target.GetBindingExpression(FirstOffsetOwner.OffsetProperty) is null;
        var secondExpressionRetained = ReferenceEquals(target.GetBindingExpression(SecondOffsetOwner.OffsetProperty), secondExpression);
        firstSource.Offset = ReplacementOffset;
        secondSource.Offset = SecondLocalOffset;
        var firstValue = target.GetValue(FirstOffsetOwner.OffsetProperty);
        var secondValue = target.GetValue(SecondOffsetOwner.OffsetProperty);

        target.ClearBinding(SecondOffsetOwner.OffsetProperty);
        firstExpression.Dispose();
        secondExpression.Dispose();

        await Assert.That(firstExpressionCleared).IsTrue();
        await Assert.That(secondExpressionRetained).IsTrue();
        await Assert.That(firstValue).IsEqualTo(FirstLocalOffset);
        await Assert.That(secondValue).IsEqualTo(SecondLocalOffset);
    }

    /// <summary>Verifies same-named attached properties keep their bindings and values independent.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task SameNamedAttachedPropertiesKeepIndependentBindings()
    {
        var firstSource = new Model { Offset = InitialOffset };
        var secondSource = new Model { Offset = UpdatedOffset };
        var replacementSource = new Model { Offset = ReplacementOffset };
        var target = new Border();
        var firstExpression = target.SetBinding(FirstOffsetOwner.OffsetProperty, new Binding(nameof(Model.Offset)) { Source = firstSource });
        var secondExpression = target.SetBinding(SecondOffsetOwner.OffsetProperty, new Binding(nameof(Model.Offset)) { Source = secondSource });
        var firstValue = target.GetValue(FirstOffsetOwner.OffsetProperty);
        var secondValue = target.GetValue(SecondOffsetOwner.OffsetProperty);
        var firstExpressionRetained = ReferenceEquals(target.GetBindingExpression(FirstOffsetOwner.OffsetProperty), firstExpression);
        var secondExpressionRetained = ReferenceEquals(target.GetBindingExpression(SecondOffsetOwner.OffsetProperty), secondExpression);

        var replacementExpression = target.SetBinding(FirstOffsetOwner.OffsetProperty, new Binding(nameof(Model.Offset)) { Source = replacementSource });
        firstExpression.Dispose();
        var replacedFirstInitialValue = target.GetValue(FirstOffsetOwner.OffsetProperty);
        var secondAfterReplacement = ReferenceEquals(target.GetBindingExpression(SecondOffsetOwner.OffsetProperty), secondExpression);
        replacementSource.Offset = FirstLocalOffset;
        secondSource.Offset = SecondLocalOffset;
        var replacedFirstValue = target.GetValue(FirstOffsetOwner.OffsetProperty);
        var updatedSecondValue = target.GetValue(SecondOffsetOwner.OffsetProperty);

        target.ClearBinding(FirstOffsetOwner.OffsetProperty);
        var firstCleared = target.GetBindingExpression(FirstOffsetOwner.OffsetProperty) is null;
        var secondAfterClear = ReferenceEquals(target.GetBindingExpression(SecondOffsetOwner.OffsetProperty), secondExpression);
        secondSource.Offset = InitialOffset;
        var secondAfterFirstClearValue = target.GetValue(SecondOffsetOwner.OffsetProperty);
        target.ClearBinding(SecondOffsetOwner.OffsetProperty);
        target.SetValue(FirstOffsetOwner.OffsetProperty, FirstLocalOffset);
        target.SetValue(SecondOffsetOwner.OffsetProperty, SecondLocalOffset);
        var firstLocalValue = target.GetValue(FirstOffsetOwner.OffsetProperty);
        var secondLocalValue = target.GetValue(SecondOffsetOwner.OffsetProperty);

        replacementExpression.Dispose();
        secondExpression.Dispose();

        await Assert.That(firstValue).IsEqualTo(InitialOffset);
        await Assert.That(secondValue).IsEqualTo(UpdatedOffset);
        await Assert.That(firstExpressionRetained).IsTrue();
        await Assert.That(secondExpressionRetained).IsTrue();
        await Assert.That(replacedFirstInitialValue).IsEqualTo(ReplacementOffset);
        await Assert.That(secondAfterReplacement).IsTrue();
        await Assert.That(replacedFirstValue).IsEqualTo(FirstLocalOffset);
        await Assert.That(updatedSecondValue).IsEqualTo(SecondLocalOffset);
        await Assert.That(firstCleared).IsTrue();
        await Assert.That(secondAfterClear).IsTrue();
        await Assert.That(secondAfterFirstClearValue).IsEqualTo(InitialOffset);
        await Assert.That(firstLocalValue).IsEqualTo(FirstLocalOffset);
        await Assert.That(secondLocalValue).IsEqualTo(SecondLocalOffset);
    }

    /// <summary>Provides an observable offset value for binding sources.</summary>
    private sealed class Model : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the offset.</summary>
        public double Offset
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Offset)));
            }
        }
    }

    /// <summary>Owns the first attached offset property.</summary>
    private sealed class FirstOffsetOwner : DependencyObject
    {
        /// <summary>Identifies the first attached offset property.</summary>
        public static readonly DependencyProperty OffsetProperty = DependencyProperty.RegisterAttached(
            "Offset",
            typeof(double),
            typeof(FirstOffsetOwner),
            new FrameworkPropertyMetadata(0D, FrameworkPropertyMetadataOptions.None));
    }

    /// <summary>Owns the second attached offset property.</summary>
    private sealed class SecondOffsetOwner : DependencyObject
    {
        /// <summary>Identifies the second attached offset property.</summary>
        public static readonly DependencyProperty OffsetProperty = DependencyProperty.RegisterAttached(
            "Offset",
            typeof(double),
            typeof(SecondOffsetOwner),
            new FrameworkPropertyMetadata(0D, FrameworkPropertyMetadataOptions.None));
    }
}
