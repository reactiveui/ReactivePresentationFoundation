// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks expression-valued markup assignment preserves exact owner and property identities.</summary>
public sealed class BindingMarkupValueTests
{
    /// <summary>Checks foreign, mismatched and retired expressions cannot become literal property values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MarkupAssignmentRejectsForeignMismatchedAndRetiredExpressions()
    {
        const string initial = "initial";
        const string changed = "changed";
        var source = new TextBlock { Text = initial };
        var target = new TextBlock();
        var other = new ContentControl();
        BindingBase definition = new Binding(nameof(TextBlock.Text)) { Source = source };
        var expression = target.SetBinding(TextBlock.TextProperty, definition);
        DependencyObject owner = target;
        owner.SetValue(TextBlock.TextProperty, expression);
        await Assert.That(() => other.SetValue(ContentControl.ContentProperty, expression)).Throws<ArgumentException>();
        await Assert.That(() => target.SetValue(FrameworkElement.DataContextProperty, expression)).Throws<ArgumentException>();
        source.Text = changed;
        var value = target.Text;
        var current = target.GetBindingExpression(dp: TextBlock.TextProperty);
        BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        await Assert.That(() => owner.SetValue(TextBlock.TextProperty, expression)).Throws<ArgumentException>();
        await Assert.That(value).IsEqualTo(changed);
        await Assert.That(ReferenceEquals(current, expression)).IsTrue();
        await Assert.That(other.Content).IsNull();
        await Assert.That(target.Text).IsEqualTo(string.Empty);
    }
}
