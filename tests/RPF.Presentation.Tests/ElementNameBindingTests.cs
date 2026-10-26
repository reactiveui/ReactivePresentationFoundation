// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies bindings that resolve their source by element name.</summary>
public sealed class ElementNameBindingTests
{
    /// <summary>The initial source width.</summary>
    private const double InitialWidth = 12D;

    /// <summary>The updated source width.</summary>
    private const double UpdatedWidth = 24D;

    /// <summary>The replacement source width.</summary>
    private const double ReplacementWidth = 36D;

    /// <summary>The element name used by these bindings.</summary>
    private const string SourceName = "SourceName";

    /// <summary>The element name used by the template target.</summary>
    private const string TargetName = "TargetName";

    /// <summary>An element name that is not registered.</summary>
    private const string MissingName = "MissingName";

    /// <summary>Verifies a named sibling drives an attached property independently of the target context.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task NamedSiblingDrivesAttachedPropertyInsteadOfDataContext()
    {
        var source = new Border { Width = InitialWidth };
        var target = new Border { DataContext = new Border { Width = ReplacementWidth } };
        var root = new StackPanel();
        NameScope.SetNameScope(root, new NameScope());
        root.RegisterName(SourceName, source);
        _ = root.Children.Add(source);
        _ = root.Children.Add(target);
        using var expression = target.SetBinding(Canvas.LeftProperty, new Binding(nameof(Border.Width)) { ElementName = SourceName });
        var initial = (double)target.GetValue(Canvas.LeftProperty)!;

        source.Width = UpdatedWidth;
        var updated = (double)target.GetValue(Canvas.LeftProperty)!;

        await Assert.That(initial).IsEqualTo(InitialWidth);
        await Assert.That(updated).IsEqualTo(UpdatedWidth);
    }

    /// <summary>Verifies an unresolved name is picked up when its named source is later registered and attached.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task BindingResolvesNameRegisteredAfterTargetAttachment()
    {
        var root = new StackPanel();
        NameScope.SetNameScope(root, new NameScope());
        var target = new Border();
        _ = root.Children.Add(target);
        using var expression = target.SetBinding(Canvas.LeftProperty, new Binding(nameof(Border.Width)) { ElementName = SourceName });
        var source = new Border { Width = InitialWidth };
        root.RegisterName(SourceName, source);
        _ = root.Children.Add(source);

        var initial = (double)target.GetValue(Canvas.LeftProperty)!;
        source.Width = UpdatedWidth;
        var updated = (double)target.GetValue(Canvas.LeftProperty)!;

        await Assert.That(initial).IsEqualTo(InitialWidth);
        await Assert.That(updated).IsEqualTo(UpdatedWidth);
    }

    /// <summary>Verifies the nearest name scope wins and reparenting retargets the binding.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task NearestScopeWinsAndReparentingRetargetsName()
    {
        var outerSource = new Border { Width = InitialWidth };
        var innerSource = new Border { Width = UpdatedWidth };
        var firstRoot = new StackPanel();
        NameScope.SetNameScope(firstRoot, new NameScope());
        var innerScope = new StackPanel();
        NameScope.SetNameScope(innerScope, new NameScope());
        var target = new Border();
        firstRoot.RegisterName(SourceName, outerSource);
        innerScope.RegisterName(SourceName, innerSource);
        _ = firstRoot.Children.Add(innerScope);
        _ = innerScope.Children.Add(target);
        using var expression = target.SetBinding(Canvas.LeftProperty, new Binding(nameof(Border.Width)) { ElementName = SourceName });
        var nearestValue = (double)target.GetValue(Canvas.LeftProperty)!;

        var otherSource = new Border { Width = ReplacementWidth };
        var otherRoot = new StackPanel();
        NameScope.SetNameScope(otherRoot, new NameScope());
        otherRoot.RegisterName(SourceName, otherSource);
        innerScope.Children.Remove(target);
        var removedFromOldScope = !innerScope.Children.Contains(target);
        _ = otherRoot.Children.Add(target);
        var reparentedValue = (double)target.GetValue(Canvas.LeftProperty)!;
        innerSource.Width = InitialWidth;
        outerSource.Width = ReplacementWidth;
        var afterOldSourcesChanged = (double)target.GetValue(Canvas.LeftProperty)!;
        otherSource.Width = UpdatedWidth;
        var afterNewSourceChanged = (double)target.GetValue(Canvas.LeftProperty)!;

        await Assert.That(nearestValue).IsEqualTo(UpdatedWidth);
        await Assert.That(removedFromOldScope).IsTrue();
        await Assert.That(reparentedValue).IsEqualTo(ReplacementWidth);
        await Assert.That(afterOldSourcesChanged).IsEqualTo(ReplacementWidth);
        await Assert.That(afterNewSourceChanged).IsEqualTo(UpdatedWidth);
    }

    /// <summary>Verifies a two-way named-element binding writes attached-property changes back to the source.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task TwoWayAttachedBindingUpdatesNamedSource()
    {
        var source = new Border { Width = InitialWidth };
        var target = new Border();
        var root = new StackPanel();
        NameScope.SetNameScope(root, new NameScope());
        root.RegisterName(SourceName, source);
        _ = root.Children.Add(source);
        _ = root.Children.Add(target);
        using var expression = target.SetBinding(Canvas.LeftProperty, new Binding(nameof(Border.Width))
        {
            ElementName = SourceName,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
        });

        target.SetCurrentValue(Canvas.LeftProperty, UpdatedWidth);
        var sourceWidth = source.Width;
        var targetOffset = (double)target.GetValue(Canvas.LeftProperty)!;

        await Assert.That(sourceWidth).IsEqualTo(UpdatedWidth);
        await Assert.That(targetOffset).IsEqualTo(UpdatedWidth);
    }

    /// <summary>Verifies clearing a named binding detaches it when the target enters a new name scope.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task ClearBindingDetachesSourceAndNameScope()
    {
        var source = new Border { Width = InitialWidth };
        var root = new StackPanel();
        NameScope.SetNameScope(root, new NameScope());
        var target = new Border();
        root.RegisterName(SourceName, source);
        _ = root.Children.Add(source);
        _ = root.Children.Add(target);
        _ = target.SetBinding(Canvas.LeftProperty, new Binding(nameof(Border.Width)) { ElementName = SourceName });
        target.ClearBinding(Canvas.LeftProperty);

        var replacementSource = new Border { Width = ReplacementWidth };
        var replacementRoot = new StackPanel();
        NameScope.SetNameScope(replacementRoot, new NameScope());
        replacementRoot.RegisterName(SourceName, replacementSource);
        root.Children.Remove(target);
        var removedFromOldScope = !root.Children.Contains(target);
        _ = replacementRoot.Children.Add(target);
        source.Width = UpdatedWidth;
        replacementSource.Width = InitialWidth;
        var defaultRestored = double.IsNaN((double)target.GetValue(Canvas.LeftProperty)!);

        await Assert.That(target.GetBindingExpression(Canvas.LeftProperty)).IsNull();
        await Assert.That(removedFromOldScope).IsTrue();
        await Assert.That(defaultRestored).IsTrue();
    }

    /// <summary>Verifies a binding resolves when an attached source receives its name.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task BindingResolvesWhenAttachedSourceIsNamed()
    {
        var source = new Border { Width = InitialWidth };
        var target = new Border();
        var root = new StackPanel();
        _ = root.Children.Add(source);
        _ = root.Children.Add(target);
        using var expression = target.SetBinding(Canvas.LeftProperty, new Binding(nameof(Border.Width)) { ElementName = SourceName });
        var unresolved = double.IsNaN((double)target.GetValue(Canvas.LeftProperty)!);

        source.Name = SourceName;
        var resolved = (double)target.GetValue(Canvas.LeftProperty)!;
        source.Width = UpdatedWidth;
        var updated = (double)target.GetValue(Canvas.LeftProperty)!;

        await Assert.That(unresolved).IsTrue();
        await Assert.That(resolved).IsEqualTo(InitialWidth);
        await Assert.That(updated).IsEqualTo(UpdatedWidth);
    }

    /// <summary>Verifies unregistering and replacing a registered name retargets lookup and the binding.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task UnregisterAndReplaceNameRetargetsBinding()
    {
        var source = new Border { Width = InitialWidth };
        var target = new Border();
        var root = new StackPanel();
        NameScope.SetNameScope(root, new NameScope());
        root.RegisterName(SourceName, source);
        _ = root.Children.Add(source);
        _ = root.Children.Add(target);
        using var expression = target.SetBinding(Canvas.LeftProperty, new Binding(nameof(Border.Width)) { ElementName = SourceName });
        var initial = (double)target.GetValue(Canvas.LeftProperty)!;

        root.UnregisterName(SourceName);
        var missingNameFound = root.FindName(SourceName) is not null;
        var replacement = new Border { Width = ReplacementWidth };
        root.RegisterName(SourceName, replacement);
        var replacementNameFound = ReferenceEquals(root.FindName(SourceName), replacement);
        var replacementValue = (double)target.GetValue(Canvas.LeftProperty)!;
        source.Width = UpdatedWidth;
        replacement.Width = InitialWidth;
        var updatedReplacementValue = (double)target.GetValue(Canvas.LeftProperty)!;

        await Assert.That(initial).IsEqualTo(InitialWidth);
        await Assert.That(missingNameFound).IsFalse();
        await Assert.That(replacementNameFound).IsTrue();
        await Assert.That(replacementValue).IsEqualTo(ReplacementWidth);
        await Assert.That(updatedReplacementValue).IsEqualTo(InitialWidth);
    }

    /// <summary>Verifies unregistering validates null and unregistered names.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task UnregisterNameRejectsNullAndUnknownNames()
    {
        var root = new StackPanel();
        NameScope.SetNameScope(root, new NameScope());

        await Assert.That(() => root.UnregisterName(MissingName)).Throws<ArgumentException>();
        await Assert.That(() => root.UnregisterName(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies an element-name binding resolves only within its own control template.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task TemplateBindingIgnoresNamesOutsideItsTemplate()
    {
        var outsideSource = new Border { Width = ReplacementWidth };
        var localSource = new Border { Width = InitialWidth };
        var firstTemplate = new ControlTemplate { Factory = _ => new Border { Name = TargetName, Child = localSource } };
        var secondTemplate = new ControlTemplate
        {
            Factory = static _ => new Border { Child = new Border { Name = SourceName, Width = UpdatedWidth } }
        };
        var firstControl = new Control { Template = firstTemplate };
        var secondControl = new Control { Template = secondTemplate };
        var outerRoot = new StackPanel();
        NameScope.SetNameScope(firstControl, new NameScope());
        firstControl.RegisterName(SourceName, outsideSource);
        _ = outerRoot.Children.Add(firstControl);
        _ = outerRoot.Children.Add(secondControl);
        _ = firstControl.ApplyTemplate();
        _ = secondControl.ApplyTemplate();
        var target = (Border)firstTemplate.FindName(TargetName, firstControl)!;
        using var expression = target.SetBinding(Canvas.LeftProperty, new Binding(nameof(Border.Width)) { ElementName = SourceName });
        var unresolvedOutsideTemplate = double.IsNaN((double)target.GetValue(Canvas.LeftProperty)!);

        localSource.Name = SourceName;
        var resolvedWithinTemplate = (double)target.GetValue(Canvas.LeftProperty)!;
        localSource.Width = UpdatedWidth;
        var updatedWithinTemplate = (double)target.GetValue(Canvas.LeftProperty)!;

        await Assert.That(unresolvedOutsideTemplate).IsTrue();
        await Assert.That(resolvedWithinTemplate).IsEqualTo(InitialWidth);
        await Assert.That(updatedWithinTemplate).IsEqualTo(UpdatedWidth);
    }
}
