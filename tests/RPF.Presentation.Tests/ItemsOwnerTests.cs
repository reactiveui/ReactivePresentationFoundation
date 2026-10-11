// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks native owner lookup without inferring ownership from arbitrary ancestry.</summary>
public sealed class ItemsOwnerTests
{
    /// <summary>The template's named candidate host.</summary>
    private const string HostName = "Host";

    /// <summary>The public helper retains its native declaration and oblivious null contract.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeclarationMatchesNative()
    {
        var method = typeof(ItemsControl).GetMethod(nameof(ItemsControl.GetItemsOwner))!;
        var parameter = method.GetParameters()[0];
        await Assert.That(method.IsPublic && method.IsStatic && method.ReturnType == typeof(ItemsControl)).IsTrue();
        await Assert.That(parameter.ParameterType == typeof(DependencyObject)).IsTrue();
        await Assert.That(parameter.Name).IsEqualTo("element");
        await Assert.That(new NullabilityInfoContext().Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(new NullabilityInfoContext().Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Null and nonpanel objects have no items owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullAndNonpanelInputsHaveNoOwner()
    {
        var other = new DependencyObject();
        var border = new Border();
        await Assert.That(ItemsControl.GetItemsOwner(null!)).IsNull();
        await Assert.That(ItemsControl.GetItemsOwner(other)).IsNull();
        await Assert.That(ItemsControl.GetItemsOwner(border)).IsNull();
    }

    /// <summary>Logical membership does not establish the template provenance of an items host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LogicalParentAloneDoesNotEstablishOwnership()
    {
        var panel = new StackPanel();
        await Assert.That(ItemsControl.GetItemsOwner(panel)).IsNull();
        panel.IsItemsHost = true;
        await Assert.That(ItemsControl.GetItemsOwner(panel)).IsNull();
        var owner = new ItemsControl();
        _ = owner.Items.Add(panel);
        await Assert.That(panel.Parent).IsSameReferenceAs(owner);
        await Assert.That(ItemsControl.GetItemsOwner(panel)).IsNull();
    }

    /// <summary>Direct and nested template hosts resolve before collection realization.</summary>
    /// <param name="nested">Whether to wrap the candidate host in another template node.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ActualTemplateProvenanceEstablishesOwnership(bool nested)
    {
        var owner = new ItemsControl();
        var host = new FrameworkElementFactory(typeof(StackPanel)) { Name = HostName };
        host.SetValue(Panel.IsItemsHostProperty, true);
        var root = host;
        if (nested)
        {
            root = new(typeof(Border));
            root.AppendChild(host);
        }

        var template = new ControlTemplate(typeof(ItemsControl)) { VisualTree = root };
        owner.Template = template;
        await Assert.That(owner.ApplyTemplate()).IsTrue();
        var panel = (Panel)template.FindName(HostName, owner)!;
        await Assert.That(panel.TemplatedParent).IsSameReferenceAs(owner);
        await Assert.That(ItemsControl.GetItemsOwner(panel)).IsSameReferenceAs(owner);
        panel.IsItemsHost = false;
        await Assert.That(ItemsControl.GetItemsOwner(panel)).IsNull();
        panel.IsItemsHost = true;
        await Assert.That(ItemsControl.GetItemsOwner(panel)).IsSameReferenceAs(owner);
    }

    /// <summary>Foreign nonpanels take the null fast path; panels read their owner-bound flag.</summary>
    /// <param name="designated">The candidate panel's current designation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ForeignAccessPreservesNativeFastPaths(bool designated)
    {
        var panel = new StackPanel { IsItemsHost = designated };
        var other = new DependencyObject();
        var ownerThread = Environment.CurrentManagedThreadId;
        var workerThread = 0;
        var fastPaths = false;
        var rejected = false;
        var thread = new Thread(() =>
        {
            workerThread = Environment.CurrentManagedThreadId;
            fastPaths = ItemsControl.GetItemsOwner(null!) is null && ItemsControl.GetItemsOwner(other) is null;
            try
            {
                _ = ItemsControl.GetItemsOwner(panel);
            }
            catch (InvalidOperationException)
            {
                rejected = true;
            }
        });
        thread.Start();
        thread.Join();
        await Assert.That(workerThread).IsNotEqualTo(ownerThread);
        await Assert.That(fastPaths).IsTrue();
        await Assert.That(rejected).IsTrue();
    }
}
