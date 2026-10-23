// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks routed-event member invocation through WPF's shared XAML schema.</summary>
public sealed class WpfSchemaRoutingTests
{
    /// <summary>The fully qualified name of WPF's shared XAML schema context.</summary>
    private const string SharedSchemaContextTypeName = "System.Windows.Baml2006.WpfSharedXamlSchemaContext";

    /// <summary>The shared schema context used to discover routed-event members.</summary>
    private static readonly XamlSchemaContext SchemaContext = GetSharedSchemaContext();

    /// <summary>Registers a routed-event member on a UI element and dispatches it through WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UiElementMemberInvokerRegistersAndDispatchesRoutedEvent()
    {
        XamlMember member = GetSignalMember();
        var target = new SchemaEventTarget();
        var invocationCount = 0;
        RoutedEventHandler handler = (_, _) => invocationCount++;

        member.Invoker.SetValue(target, handler);
        target.RaiseEvent(new(SchemaEventTarget.SignalEvent, target));

        await Assert.That(invocationCount).IsEqualTo(1);
    }

    /// <summary>Registers the same routed event on a content element and dispatches it there.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContentElementMemberInvokerRegistersAndDispatchesRoutedEvent()
    {
        XamlMember member = GetSignalMember();
        var target = new ContentElement();
        var invocationCount = 0;
        RoutedEventHandler handler = (_, _) => invocationCount++;

        member.Invoker.SetValue(target, handler);
        target.RaiseEvent(new(SchemaEventTarget.SignalEvent, target));

        await Assert.That(invocationCount).IsEqualTo(1);
    }

    /// <summary>Rejects routed-event handler registration on a dependency object without event routing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PlainDependencyObjectCannotReceiveRoutedEventHandler()
    {
        XamlMember member = GetSignalMember();
        RoutedEventHandler handler = static (_, _) => { };

        await Assert.That(() => member.Invoker.SetValue(new DependencyObject(), handler)).Throws<ArgumentException>();
    }

    /// <summary>Finds the custom routed-event member from the shared schema context.</summary>
    /// <returns>The routed-event member.</returns>
    private static XamlMember GetSignalMember() =>
        SchemaContext.GetXamlType(typeof(SchemaEventTarget)).GetMember(nameof(SchemaEventTarget.Signal))
        ?? throw new InvalidOperationException("The routed-event member was not found in the shared schema context.");

    /// <summary>Finds the shared context through its internal singleton property.</summary>
    /// <returns>The WPF schema context.</returns>
    private static XamlSchemaContext GetSharedSchemaContext()
    {
        Type contextType = typeof(FrameworkElement).Assembly.GetType(SharedSchemaContextTypeName, throwOnError: true)!;
        PropertyInfo instanceProperty = contextType.GetProperty("Instance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("The shared WPF schema context singleton was not found.");
        return instanceProperty.GetValue(null) as XamlSchemaContext
            ?? throw new InvalidOperationException("The shared WPF schema context singleton did not contain a schema context.");
    }
}
