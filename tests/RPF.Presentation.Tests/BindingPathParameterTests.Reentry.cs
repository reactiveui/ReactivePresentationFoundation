// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks application callbacks preserve current binding and path ownership.</summary>
public sealed partial class BindingPathParameterTests
{
    /// <summary>Checks native-confirmed descriptor getter and event-add detach outcomes.</summary>
    /// <remarks>Native WPF returns no candidate when these callbacks retire the initial binding.</remarks>
    /// <param name="duringAdd">Whether the callback runs in descriptor registration.</param>
    /// <param name="replace">Whether the callback replaces rather than clears the pending expression.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task DescriptorConstructionCallbackRetiresObsoleteSource(bool duringAdd, bool replace)
    {
        var obsolete = new DescriptorSource();
        var replacement = new DescriptorSource { Actual = Changed };
        var target = new TextBox();
        Action callback = () =>
        {
            if (replace)
            {
                _ = BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding
                {
                    Source = replacement,
                    Path = new(replacement.Accessor),
                });
            }
            else
            {
                BindingOperations.ClearBinding(target, TextBox.TextProperty);
            }
        };
        obsolete.Adding = duringAdd ? callback : null;
        obsolete.Reading = duringAdd ? null : callback;
        BindingExpressionBase? candidate = null;
        Exception? failure = null;
        try
        {
            candidate = BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding
            {
                Source = obsolete,
                Path = new(obsolete.Accessor),
            });
        }
        catch (Exception error)
        {
            failure = error;
        }

        var current = BindingOperations.GetBindingExpression(target, TextBox.TextProperty);
        var value = target.Text;
        var retained = obsolete.Subscribers;
        var replacementRetained = replacement.Subscribers;
        BindingOperations.ClearBinding(target, TextBox.TextProperty);
        await Assert.That(failure?.GetType()).IsEqualTo(duringAdd ? typeof(NullReferenceException) : typeof(InvalidOperationException));
        await Assert.That(candidate).IsNull();
        await Assert.That(current is not null).IsEqualTo(replace);
        await Assert.That(current?.ParentBinding.Source).IsSameReferenceAs(replace ? replacement : null);
        await Assert.That(value).IsEqualTo(replace ? Changed.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty);
        await Assert.That(retained).IsEqualTo(0);
        await Assert.That(replacementRetained).IsEqualTo(replace ? 1 : 0);
        await Assert.That(replacement.Subscribers).IsEqualTo(0);
    }

    /// <summary>Descriptor removal callbacks retain their replacement expression or literal assignment.</summary>
    /// <param name="replace">Whether the callback attaches a replacement binding.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DescriptorRemovalCallbackPreservesCurrentWinner(bool replace)
    {
        var source = new DescriptorSource();
        var replacement = new DescriptorSource { Actual = Changed };
        var target = new TextBox();
        _ = BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding
        {
            Source = source,
            Path = new(source.Accessor),
        });
        source.Removing = () =>
        {
            if (replace)
            {
                _ = BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding
                {
                    Source = replacement,
                    Path = new(replacement.Accessor),
                });
            }
            else
            {
                target.SetValue(TextBox.TextProperty, "literal");
            }
        };
        BindingOperations.ClearBinding(target, TextBox.TextProperty);
        var value = target.Text;
        var current = BindingOperations.GetBindingExpression(target, TextBox.TextProperty);
        var retained = replacement.Subscribers;
        BindingOperations.ClearBinding(target, TextBox.TextProperty);
        await Assert.That(value).IsEqualTo(replace ? Changed.ToString(System.Globalization.CultureInfo.InvariantCulture) : "literal");
        await Assert.That(current?.ParentBinding.Source).IsSameReferenceAs(replace ? replacement : null);
        await Assert.That(source.Subscribers).IsEqualTo(0);
        await Assert.That(retained).IsEqualTo(replace ? 1 : 0);
        await Assert.That(replacement.Subscribers).IsEqualTo(0);
    }

    /// <summary>An intermediate owner change during a getter cannot restore the old leaf or old listeners.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantIntermediateReplacementCannotPublishObsoleteDescriptorValue()
    {
        var oldSource = new DescriptorSource();
        var replacement = new DescriptorSource { Actual = Edited };
        var root = new DependencyObject();
        root.SetValue(ChildProperty, oldSource);
        var target = new TextBox();
        var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding
        {
            Source = root,
            Path = new("(0).(1)", ChildProperty, oldSource.Accessor),
        });
        oldSource.Reading = () => root.SetValue(ChildProperty, replacement);
        oldSource.Actual = Changed;
        var value = target.Text;
        var owner = expression.ResolvedSource;
        var oldRetained = oldSource.Subscribers;
        var newRetained = replacement.Subscribers;
        BindingOperations.ClearBinding(target, TextBox.TextProperty);
        await Assert.That(value).IsEqualTo(Edited.ToString(System.Globalization.CultureInfo.InvariantCulture));
        await Assert.That(owner).IsSameReferenceAs(replacement);
        await Assert.That(oldRetained).IsEqualTo(0);
        await Assert.That(newRetained).IsEqualTo(1);
        await Assert.That(replacement.Subscribers).IsEqualTo(0);
    }
}
