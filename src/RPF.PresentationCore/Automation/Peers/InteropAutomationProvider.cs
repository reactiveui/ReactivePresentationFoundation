// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/InteropAutomationProvider.cs.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>The provider that stands for a hosted window in the automation tree of its host: it overrides the provider of the window, so the window appears under the peer of the host.</summary>
internal sealed class InteropAutomationProvider : IRawElementProviderFragmentRoot
{
    /// <summary>The wrapper of the hosted window.</summary>
    private readonly HostedWindowWrapper _wrapper;

    /// <summary>The peer of the element that hosts the window.</summary>
    private readonly AutomationPeer _parent;

    /// <summary>Initializes a new instance of the <see cref="InteropAutomationProvider"/> class.</summary>
    /// <param name="wrapper">The wrapper of the hosted window.</param>
    /// <param name="parent">The peer of the element that hosts the window.</param>
    internal InteropAutomationProvider(HostedWindowWrapper wrapper, AutomationPeer parent)
    {
        ArgumentNullException.ThrowIfNull(wrapper);
        ArgumentNullException.ThrowIfNull(parent);
        _wrapper = wrapper;
        _parent = parent;
    }

    /// <inheritdoc/>
    public ProviderOptions ProviderOptions => ProviderOptions.ServerSideProvider | ProviderOptions.OverrideProvider;

    /// <inheritdoc/>
    public IRawElementProviderSimple HostRawElementProvider => AutomationInteropProvider.HostProviderFromHandle(_wrapper.Handle);

    /// <inheritdoc/>
    public Rect BoundingRectangle => Rect.Empty;

    /// <inheritdoc/>
    public IRawElementProviderFragmentRoot FragmentRoot => null!;

    /// <inheritdoc/>
    public object GetPatternProvider(int patternId) => null!;

    /// <inheritdoc/>
    public object GetPropertyValue(int propertyId) => default!;

    /// <inheritdoc/>
    public IRawElementProviderFragment Navigate(NavigateDirection direction) => direction == NavigateDirection.Parent ? _parent.GetProvider() : null!;

    /// <inheritdoc/>
    public int[] GetRuntimeId() => null!;

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetEmbeddedFragmentRoots() => default!;

    /// <inheritdoc/>
    public void SetFocus() => throw new NotSupportedException();

    /// <inheritdoc/>
    public IRawElementProviderFragment ElementProviderFromPoint(double x, double y) => null!;

    /// <inheritdoc/>
    public IRawElementProviderFragment GetFocus() => default(IRawElementProviderFragment)!;
}
