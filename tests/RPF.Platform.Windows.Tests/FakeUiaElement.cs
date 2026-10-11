// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows.Tests;

/// <summary>A managed provider of a fragment root, as an automation peer presents itself, with settable answers.</summary>
internal sealed class FakeUiaElement : IRawElementProviderFragmentRoot, IRawElementProviderAdviseEvents
{
    /// <summary>The left edge of the bounding rectangle.</summary>
    public const double Left = 10;

    /// <summary>The top edge of the bounding rectangle.</summary>
    public const double Top = 20;

    /// <summary>The width of the bounding rectangle.</summary>
    public const double Width = 30;

    /// <summary>The height of the bounding rectangle.</summary>
    public const double Height = 40;

    /// <summary>Gets or sets the options.</summary>
    public ProviderOptions ProviderOptions { get; set; } = ProviderOptions.ServerSideProvider;

    /// <summary>Gets or sets the provider of the host window.</summary>
    public IRawElementProviderSimple HostRawElementProvider { get; set; } = null!;

    /// <summary>Gets or sets the bounding rectangle in units of the window.</summary>
    public Rect BoundingRectangle { get; set; } = new(Left, Top, Width, Height);

    /// <summary>Gets or sets the root of the fragment.</summary>
    public IRawElementProviderFragmentRoot FragmentRoot { get; set; } = null!;

    /// <summary>Gets the values of properties, by property identifier.</summary>
    internal Dictionary<int, object?> Properties { get; } = [];

    /// <summary>Gets the pattern providers, by pattern identifier.</summary>
    internal Dictionary<int, object> Patterns { get; } = [];

    /// <summary>Gets the neighbours, by direction.</summary>
    internal Dictionary<NavigateDirection, IRawElementProviderFragment?> Neighbours { get; } = [];

    /// <summary>Gets the log of the calls that reached the provider.</summary>
    internal List<string> Log { get; } = [];

    /// <summary>Gets or sets the exception that every call throws, or null.</summary>
    internal Exception? Failure { get; set; }

    /// <summary>Gets or sets the element at every point.</summary>
    internal IRawElementProviderFragment? AtPoint { get; set; }

    /// <summary>Gets or sets the focused element.</summary>
    internal IRawElementProviderFragment? Focused { get; set; }

    /// <summary>Gets the embedded roots.</summary>
    internal List<IRawElementProviderSimple> Embedded { get; } = [];

    /// <summary>Gets or sets a value indicating whether the provider has no embedded roots at all, which it reports as null.</summary>
    internal bool EmbeddedMissing { get; set; }

    /// <summary>Gets the runtime identifier.</summary>
    internal List<int> RuntimeId { get; } = [3, 7];

    /// <summary>Gets the last point that was asked for.</summary>
    internal Point LastPoint { get; private set; }

    /// <summary>Gets the event identifiers that were added.</summary>
    internal List<int> AddedEvents { get; } = [];

    /// <summary>Gets the event identifiers that were removed.</summary>
    internal List<int> RemovedEvents { get; } = [];

    /// <inheritdoc/>
    public object GetPatternProvider(int patternId)
    {
        Throw();
        Log.Add($"pattern {patternId}");
        return Patterns.TryGetValue(patternId, out var provider) ? provider : null!;
    }

    /// <inheritdoc/>
    public object GetPropertyValue(int propertyId)
    {
        Throw();
        Log.Add($"property {propertyId}");
        return Properties.TryGetValue(propertyId, out var value) ? value! : null!;
    }

    /// <inheritdoc/>
    public IRawElementProviderFragment Navigate(NavigateDirection direction)
    {
        Throw();
        Log.Add($"navigate {direction}");
        return Neighbours.TryGetValue(direction, out var neighbour) ? neighbour! : null!;
    }

    /// <inheritdoc/>
    public int[] GetRuntimeId() => [.. RuntimeId];

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetEmbeddedFragmentRoots() => EmbeddedMissing ? null! : [.. Embedded];

    /// <inheritdoc/>
    public void SetFocus() => Log.Add("focus");

    /// <inheritdoc/>
    public IRawElementProviderFragment ElementProviderFromPoint(double x, double y)
    {
        LastPoint = new(x, y);
        return AtPoint!;
    }

    /// <inheritdoc/>
    public IRawElementProviderFragment GetFocus() => Focused!;

    /// <inheritdoc/>
    public void AdviseEventAdded(int eventId, int[] properties)
    {
        AddedEvents.Add(eventId);
        Log.Add($"advise {properties.Length}");
    }

    /// <inheritdoc/>
    public void AdviseEventRemoved(int eventId, int[] properties) => RemovedEvents.Add(eventId);

    /// <summary>Throws the configured failure.</summary>
    private void Throw()
    {
        if (Failure is { } failure)
        {
            throw failure;
        }
    }
}
