// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace DeferredFixture;

/// <summary>Observes a deferred x:Null assignment without shared mutable fixture state.</summary>
[XamlSetMarkupExtension(nameof(ReceiveMarkup))]
public sealed class DeferrableContentBridgeIntegrationNullProbe
{
    /// <summary>The initial non-null reference and later assigned value.</summary>
    private object? _reference = new();

    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationNullProbe"/> class.</summary>
    public DeferrableContentBridgeIntegrationNullProbe()
    {
        InitialReference = _reference!;
        var state = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        if (state is null)
        {
            return;
        }

        state.ValueConstructions++;
    }

    /// <summary>Gets the original non-null reference.</summary>
    public object InitialReference { get; }

    /// <summary>Gets or sets whether the receiver handles the extension.</summary>
    public bool HandleNull { get; set; }

    /// <summary>Gets the count of destination markup callbacks.</summary>
    public int MarkupCalls { get; private set; }

    /// <summary>Gets the extension offered to the receiver.</summary>
    public MarkupExtension? MarkupValue { get; private set; }

    /// <summary>Gets the member offered to the receiver.</summary>
    public XamlMember? MarkupMember { get; private set; }

    /// <summary>Gets the service target observed by the receiver.</summary>
    public object? ServiceTarget { get; private set; }

    /// <summary>Gets the service property observed by the receiver.</summary>
    public object? ServiceProperty { get; private set; }

    /// <summary>Gets the number of Reference setter calls.</summary>
    public int ReferenceSetterCalls { get; private set; }

    /// <summary>Gets or sets the value targeted by the SDK x:Null extension.</summary>
    public object? Reference
    {
        get => _reference;
        set
        {
            ReferenceSetterCalls++;
            _reference = value;
        }
    }

    /// <summary>Observes the markup extension before its value is supplied.</summary>
    /// <param name="sender">The actual destination instance.</param>
    /// <param name="args">The markup assignment and services.</param>
    public static void ReceiveMarkup(object sender, XamlSetMarkupExtensionEventArgs args)
    {
        var target = (DeferrableContentBridgeIntegrationNullProbe)sender;
        target.MarkupCalls++;
        target.MarkupValue = args.MarkupExtension;
        target.MarkupMember = args.Member;
        var service = (IProvideValueTarget?)args.ServiceProvider.GetService(typeof(IProvideValueTarget));
        target.ServiceTarget = service?.TargetObject;
        target.ServiceProperty = service?.TargetProperty;
        args.Handled = target.HandleNull;
    }
}
