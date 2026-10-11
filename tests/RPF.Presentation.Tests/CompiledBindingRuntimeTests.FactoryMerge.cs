// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks compiled bindings survive upstream factory and content construction.</summary>
public sealed partial class CompiledBindingRuntimeTests
{
    /// <summary>Checks shared factory definitions create independent inherited compiled expressions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FactoryCompiledBindingTracksInheritedContextAndTemplateRemoval()
    {
        const string Part = "compiledPart";
        var factory = new FrameworkElementFactory(typeof(TextBlock), Part);
        factory.SetBinding(TextBlock.TextProperty, CreateDefinition());
        var template = new ControlTemplate(typeof(Control)) { VisualTree = factory };
        var source = new Model { Text = InitialText };
        var other = new Model { Text = ReplacementText };
        var first = new Control { DataContext = source, Template = template };
        var second = new Control { DataContext = other, Template = template };
        _ = first.ApplyTemplate();
        _ = second.ApplyTemplate();
        var firstRoot = (TextBlock)template.FindName(Part, first);
        var secondRoot = (TextBlock)template.FindName(Part, second);
        var initial = firstRoot.Text;
        source.Text = ChangedText;
        var changed = firstRoot.Text;
        var independent = secondRoot.Text;
        first.Template = null;
        _ = first.ApplyTemplate();
        var detached = source.ListenerCount;
        var retained = other.ListenerCount;
        BindingOperations.ClearBinding(firstRoot, TextBlock.TextProperty);
        BindingOperations.ClearBinding(secondRoot, TextBlock.TextProperty);
        await Assert.That(initial).IsEqualTo(InitialText);
        await Assert.That(changed).IsEqualTo(ChangedText);
        await Assert.That(independent).IsEqualTo(ReplacementText);
        await Assert.That(firstRoot).IsNotSameReferenceAs(secondRoot);
        await Assert.That(detached).IsEqualTo(0);
        await Assert.That(retained).IsEqualTo(1);
        await Assert.That(other.ListenerCount).IsEqualTo(0);
    }

    /// <summary>Checks literal factory text does not discard a preceding bound Run.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FactoryMixedInlineTextRetainsCompiledRun()
    {
        const string Part = "inlinePart";
        const string Suffix = " suffix";
        var root = new FrameworkElementFactory(typeof(TextBlock), Part);
        var run = new FrameworkElementFactory(typeof(Run));
        run.SetBinding(Run.TextProperty, CreateDefinition());
        root.AppendChild(run);
        root.AppendChild(new(typeof(LineBreak)));
        root.AppendChild(new(Suffix));
        var template = new ControlTemplate(typeof(Control)) { VisualTree = root };
        var source = new Model { Text = InitialText };
        var control = new Control { DataContext = source, Template = template };
        _ = control.ApplyTemplate();
        var target = (TextBlock)template.FindName(Part, control);
        var initial = target.Text;
        var count = target.Inlines.Count;
        var boundRun = (Run)target.Inlines[0];
        var initialRunText = boundRun.Text;
        var lineBreak = target.Inlines[1];
        var suffix = (Run)target.Inlines[2];
        source.Text = ChangedText;
        var changed = target.Text;
        var changedRunText = boundRun.Text;
        control.Template = null;
        _ = control.ApplyTemplate();
        const int InlineCount = 3;
        await Assert.That(initial).IsEqualTo(string.Empty);
        await Assert.That(changed).IsEqualTo(string.Empty);
        await Assert.That(count).IsEqualTo(InlineCount);
        await Assert.That(initialRunText).IsEqualTo(InitialText);
        await Assert.That(changedRunText).IsEqualTo(ChangedText);
        await Assert.That(lineBreak).IsTypeOf<LineBreak>();
        await Assert.That(suffix.Text).IsEqualTo(Suffix);
        await Assert.That(source.ListenerCount).IsEqualTo(0);
    }
}
