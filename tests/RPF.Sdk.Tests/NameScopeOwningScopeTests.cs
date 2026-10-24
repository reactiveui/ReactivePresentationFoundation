// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Sdk.Tests;

/// <summary>Checks owning-scope services against the WPF v10.0.13 logical-parent contract.</summary>
public sealed class NameScopeOwningScopeTests
{
    /// <summary>The registered Child test name.</summary>
    private const string ChildName = "Child";

    /// <summary>The registered Shared test name.</summary>
    private const string SharedName = "Shared";

    /// <summary>The registered Outside test name.</summary>
    private const string OutsideName = "Outside";

    /// <summary>The registered Unregistered test name.</summary>
    private const string UnregisteredName = "Unregistered";

    /// <summary>The registered FromContent test name.</summary>
    private const string FromContentName = "FromContent";

    /// <summary>The registered Inside test name.</summary>
    private const string InsideName = "Inside";

    /// <summary>The registered PageValue test name.</summary>
    private const string PageValueName = "PageValue";

    /// <summary>Raw Name values do not register the receiver or any descendant.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnregisteredNamesAreInvisibleWithoutAnOwningScope()
    {
        var root = new StackPanel { Name = "Root" };
        var child = new Border { Name = ChildName };
        _ = root.Children.Add(child);

        await Assert.That(root.FindName("Root")).IsNull();
        await Assert.That(root.FindName(ChildName)).IsNull();
        await Assert.That(child.FindName(ChildName)).IsNull();
        await Assert.That(root.FindName(null!)).IsNull();
        await Assert.That(root.FindName(string.Empty)).IsNull();
        await Assert.That(NameScope.GetNameScope(root)).IsNull();
        await Assert.That(NameScope.GetNameScope(child)).IsNull();
    }

    /// <summary>A descendant mutates its nearest attached owner without receiving a local scope.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DescendantServicesUseTheNearestLogicalOwningScope()
    {
        var outer = new StackPanel();
        var inner = new StackPanel();
        var child = new Border();
        _ = outer.Children.Add(inner);
        _ = inner.Children.Add(child);
        var outerScope = new NameScope();
        var innerScope = new NameScope();
        NameScope.SetNameScope(outer, outerScope);
        NameScope.SetNameScope(inner, innerScope);
        var outerValue = new object();
        var innerValue = new object();
        outerScope.RegisterName(SharedName, outerValue);
        outerScope.RegisterName(OutsideName, outerValue);
        child.RegisterName(SharedName, innerValue);

        await Assert.That(ReferenceEquals(child.FindName(SharedName), innerValue)).IsTrue();
        await Assert.That(ReferenceEquals(innerScope.FindName(SharedName), innerValue)).IsTrue();
        await Assert.That(ReferenceEquals(outer.FindName(SharedName), outerValue)).IsTrue();
        await Assert.That(child.FindName(OutsideName)).IsNull();
        await Assert.That(NameScope.GetNameScope(child)).IsNull();

        child.UnregisterName(SharedName);

        await Assert.That(inner.FindName(SharedName)).IsNull();
        await Assert.That(child.FindName(SharedName)).IsNull();
        await Assert.That(ReferenceEquals(outerScope.FindName(SharedName), outerValue)).IsTrue();
    }

    /// <summary>An owning scope miss cannot fall back to the receiver or its named descendants.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitScopeMissDoesNotScanNamesOrNestedScopes()
    {
        var root = new StackPanel { Name = "Root" };
        var child = new Border { Name = ChildName };
        _ = root.Children.Add(child);
        NameScope.SetNameScope(root, new NameScope());
        var nestedScope = new NameScope();
        NameScope.SetNameScope(child, nestedScope);
        nestedScope.RegisterName("Private", new());

        await Assert.That(root.FindName("Root")).IsNull();
        await Assert.That(root.FindName(ChildName)).IsNull();
        await Assert.That(root.FindName("Private")).IsNull();
        await Assert.That(child.FindName(ChildName)).IsNull();
        await Assert.That(root.FindName(null!)).IsNull();
    }

    /// <summary>Visual and content receivers reject registration without implicitly allocating a scope.</summary>
    /// <param name="contentElement">Whether to exercise a nonvisual framework receiver.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MissingScopeRejectsMutationsBeforeValidatingArguments(bool contentElement)
    {
        if (contentElement)
        {
            var content = new FrameworkContentElement { Name = UnregisteredName };
            await Assert.That(() => content.RegisterName(UnregisteredName, content)).Throws<InvalidOperationException>();
            await Assert.That(() => content.UnregisterName(UnregisteredName)).Throws<InvalidOperationException>();
            await Assert.That(() => content.RegisterName(null!, null!)).Throws<InvalidOperationException>();
            await Assert.That(() => content.UnregisterName(null!)).Throws<InvalidOperationException>();
            await Assert.That(content.FindName(UnregisteredName)).IsNull();
            await Assert.That(content.FindName(null!)).IsNull();
            await Assert.That(NameScope.GetNameScope(content)).IsNull();
        }
        else
        {
            var element = new FrameworkElement { Name = UnregisteredName };
            await Assert.That(() => element.RegisterName(UnregisteredName, element)).Throws<InvalidOperationException>();
            await Assert.That(() => element.UnregisterName(UnregisteredName)).Throws<InvalidOperationException>();
            await Assert.That(() => element.RegisterName(null!, null!)).Throws<InvalidOperationException>();
            await Assert.That(() => element.UnregisterName(null!)).Throws<InvalidOperationException>();
            await Assert.That(element.FindName(UnregisteredName)).IsNull();
            await Assert.That(element.FindName(null!)).IsNull();
            await Assert.That(NameScope.GetNameScope(element)).IsNull();
        }
    }

    /// <summary>Content lookup crosses content and visual logical parents, stopping at an inner scope.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContentServicesTraverseMixedLogicalParentsAndRespectNestedScopes()
    {
        var host = new ContentControl();
        var paragraph = new Paragraph();
        var run = new Run();
        paragraph.Inlines.Add(run);
        host.Content = paragraph;
        var outerScope = new NameScope();
        NameScope.SetNameScope(host, outerScope);
        var outside = new object();
        outerScope.RegisterName(OutsideName, outside);

        await Assert.That(ReferenceEquals(run.FindName(OutsideName), outside)).IsTrue();
        run.RegisterName(FromContentName, run);
        await Assert.That(ReferenceEquals(host.FindName(FromContentName), run)).IsTrue();
        run.UnregisterName(FromContentName);
        await Assert.That(host.FindName(FromContentName)).IsNull();

        var innerScope = new NameScope();
        NameScope.SetNameScope(paragraph, innerScope);
        run.RegisterName(InsideName, run);
        await Assert.That(ReferenceEquals(innerScope.FindName(InsideName), run)).IsTrue();
        await Assert.That(run.FindName(OutsideName)).IsNull();
        await Assert.That(host.FindName(InsideName)).IsNull();
        await Assert.That(NameScope.GetNameScope(run)).IsNull();
        run.UnregisterName(InsideName);
        await Assert.That(paragraph.FindName(InsideName)).IsNull();
    }

    /// <summary>An object's own INameScope takes precedence over its attached property and its parent's scope.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ImplementedScopePrecedesAttachedAndAncestorScopes()
    {
        var root = new StackPanel();
        var owner = new ScopeElement();
        var child = new Border();
        owner.Child = child;
        _ = root.Children.Add(owner);
        var ancestor = new NameScope();
        var attached = new NameScope();
        NameScope.SetNameScope(root, ancestor);
        NameScope.SetNameScope(owner, attached);
        var ancestorValue = new object();
        var attachedValue = new object();
        var ownValue = new object();
        ancestor.RegisterName(SharedName, ancestorValue);
        attached.RegisterName(SharedName, attachedValue);
        child.RegisterName(SharedName, ownValue);

        await Assert.That(ReferenceEquals(owner.OwnScope.FindName(SharedName), ownValue)).IsTrue();
        await Assert.That(ReferenceEquals(child.FindName(SharedName), ownValue)).IsTrue();
        await Assert.That(ReferenceEquals(owner.FindName(SharedName), ownValue)).IsTrue();
        child.UnregisterName(SharedName);
        await Assert.That(owner.FindName(SharedName)).IsNull();
        await Assert.That(ReferenceEquals(attached.FindName(SharedName), attachedValue)).IsTrue();
        await Assert.That(ReferenceEquals(ancestor.FindName(SharedName), ancestorValue)).IsTrue();
    }

    /// <summary>Template instance names stay outside the page registry after both templates have materialized.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AppliedTemplatePartsRemainSeparateFromPageFindName()
    {
        var page = new StackPanel();
        NameScope.SetNameScope(page, new NameScope());
        var template = new ControlTemplate(typeof(Control))
        {
            VisualTree = new(typeof(Border), "Part"),
        };
        var first = new Control { Template = template };
        var second = new Control { Template = template };
        _ = page.Children.Add(first);
        _ = page.Children.Add(second);
        var pageValue = new object();
        page.RegisterName(PageValueName, pageValue);

        _ = first.ApplyTemplate();
        _ = second.ApplyTemplate();
        var firstPart = template.FindName("Part", first);
        var secondPart = template.FindName("Part", second);

        await Assert.That(firstPart).IsNotNull();
        await Assert.That(secondPart).IsNotNull();
        await Assert.That(ReferenceEquals(firstPart, secondPart)).IsFalse();
        await Assert.That(page.FindName("Part")).IsNull();
        await Assert.That(first.FindName("Part")).IsNull();
        await Assert.That(ReferenceEquals(first.FindName(PageValueName), pageValue)).IsTrue();
        var templateRoot = (FrameworkElement)firstPart!;
        await Assert.That(templateRoot.Parent).IsNull();
        await Assert.That(templateRoot.FindName(PageValueName)).IsNull();
    }

    /// <summary>Supplies an actual interface scope while using Border's ordinary logical-child ownership.</summary>
    private sealed class ScopeElement : Border, INameScope
    {
        /// <summary>Gets the composed registry independently of the attached namescope.</summary>
        public NameScope OwnScope { get; } = new();

        /// <inheritdoc/>
        object? INameScope.FindName(string name) => OwnScope.FindName(name);

        /// <inheritdoc/>
        void INameScope.RegisterName(string name, object scopedElement) => OwnScope.RegisterName(name, scopedElement);

        /// <inheritdoc/>
        void INameScope.UnregisterName(string name) => OwnScope.UnregisterName(name);
    }
}
