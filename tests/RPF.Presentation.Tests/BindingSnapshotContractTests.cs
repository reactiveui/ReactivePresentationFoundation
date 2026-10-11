// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks template-owner refresh snapshots across the local-buffer and larger-map paths.</summary>
public sealed class BindingSnapshotContractTests
{
    /// <summary>The local snapshot boundary.</summary>
    private const int InlineCount = 8;

    /// <summary>The first larger snapshot.</summary>
    private const int FallbackCount = 9;

    /// <summary>The original source value.</summary>
    private const string InitialText = "snapshot-initial";

    /// <summary>The reentrant replacement value.</summary>
    private const string CurrentText = "snapshot-current";

    /// <summary>Checks an actual template converter may add a binding and clear a captured binding during owner refresh.</summary>
    /// <param name="count">The active binding count before the callback.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(InlineCount)]
    [Arguments(FallbackCount)]
    public async Task TemplateCallbacksPreserveSnapshotAndCurrentBindings(int count)
    {
        var source = new TextBlock { Text = InitialText };
        var replacement = new TextBlock { Text = CurrentText };
        var target = new Border();
        var properties = new DependencyProperty[count];
        for (var index = 0; index < count; index++)
        {
            properties[index] = CreateProperty();
        }

        var extra = CreateProperty();
        var callbackCalls = 0;
        var converter = new CallbackConverter(() =>
        {
            if (target.TemplatedParent is null || callbackCalls != 0)
            {
                return;
            }

            callbackCalls++;
            BindingOperations.ClearBinding(target, properties[^1]);
            _ = target.SetBinding(extra, new Binding(nameof(TextBlock.Text)) { Source = replacement });
        });
        for (var index = 0; index < count; index++)
        {
            _ = target.SetBinding(properties[index], new Binding(nameof(TextBlock.Text)) { Source = source, Converter = index == 0 ? converter : null });
        }

        var owner = new Control { Template = new ControlTemplate { Factory = _ => target } };
        var applied = owner.ApplyTemplate();
        var cleared = target.GetValue(properties[^1]);
        var current = target.GetValue(extra);
        var original = target.GetValue(properties[0]);
        var currentExpression = target.GetBindingExpression(extra);
        owner.Template = null;
        foreach (var property in properties)
        {
            BindingOperations.ClearBinding(target, property);
        }

        BindingOperations.ClearBinding(target, extra);
        await Assert.That(applied).IsTrue();
        await Assert.That(callbackCalls).IsEqualTo(1);
        await Assert.That(cleared).IsNull();
        await Assert.That(current).IsEqualTo(CurrentText);
        await Assert.That(original).IsEqualTo(InitialText);
        await Assert.That(currentExpression?.ParentBinding.Source).IsSameReferenceAs(replacement);
        await Assert.That(target.TemplatedParent).IsNull();
    }

    /// <summary>Registers an isolated attached property without colliding with other parameterized executions.</summary>
    /// <returns>The independent target property.</returns>
    private static DependencyProperty CreateProperty() => DependencyProperty.RegisterAttached(
        $"Snapshot{Guid.NewGuid():N}",
        typeof(object),
        typeof(BindingSnapshotContractTests),
        new(null));

    /// <summary>Invokes genuine application code while transferring an ordinary source value.</summary>
    /// <param name="callback">The application mutation during owner assignment.</param>
    private sealed class CallbackConverter(Action callback) : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        {
            callback();
            return value;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => value;
    }
}
