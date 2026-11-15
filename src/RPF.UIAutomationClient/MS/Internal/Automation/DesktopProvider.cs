// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace MS.Internal.Automation;

/// <summary>The provider of the desktop element: the root of the tree, whose children are the top-level windows of the process.</summary>
internal sealed class DesktopProvider : IRawElementProviderFragmentRoot
{
    /// <summary>The first number of the runtime identifier of the desktop, as UI Automation numbers its root.</summary>
    private const int DesktopRuntimeId = 0x2A;

    /// <summary>The class name of the desktop window.</summary>
    private const string DesktopClassName = "#32769";

    /// <summary>The name of the desktop.</summary>
    private const string DesktopName = "Desktop";

    /// <summary>The number of numbers that describe a rectangle.</summary>
    private const int RectLength = 4;

    /// <summary>Initializes a new instance of the <see cref="DesktopProvider"/> class.</summary>
    private DesktopProvider()
    {
    }

    /// <inheritdoc/>
    public ProviderOptions ProviderOptions => ProviderOptions.ServerSideProvider;

    /// <inheritdoc/>
    public IRawElementProviderSimple HostRawElementProvider => null!;

    /// <inheritdoc/>
    public Rect BoundingRectangle => UnionOfRoots();

    /// <inheritdoc/>
    public IRawElementProviderFragmentRoot FragmentRoot => this;

    /// <summary>Gets the only desktop provider.</summary>
    internal static DesktopProvider Instance { get; } = new();

    /// <inheritdoc/>
    public object GetPatternProvider(int patternId) => null!;

    /// <inheritdoc/>
    public object GetPropertyValue(int propertyId)
    {
        if (propertyId == AutomationElementIdentifiers.NameProperty.Id)
        {
            return DesktopName;
        }

        if (propertyId == AutomationElementIdentifiers.ClassNameProperty.Id)
        {
            return DesktopClassName;
        }

        if (propertyId == AutomationElementIdentifiers.ControlTypeProperty.Id)
        {
            return ControlType.Pane.Id;
        }

        if (propertyId == AutomationElementIdentifiers.LocalizedControlTypeProperty.Id)
        {
            return ControlType.Pane.LocalizedControlType;
        }

        if (propertyId == AutomationElementIdentifiers.BoundingRectangleProperty.Id)
        {
            var bounds = UnionOfRoots();
            return new double[] { bounds.X, bounds.Y, bounds.Width, bounds.Height };
        }

        if (propertyId == AutomationElementIdentifiers.IsControlElementProperty.Id || propertyId == AutomationElementIdentifiers.IsEnabledProperty.Id)
        {
            return true;
        }

        if (propertyId == AutomationElementIdentifiers.IsContentElementProperty.Id || propertyId == AutomationElementIdentifiers.IsOffscreenProperty.Id)
        {
            return false;
        }

        return null!;
    }

    /// <inheritdoc/>
    public IRawElementProviderFragment Navigate(NavigateDirection direction)
    {
        var roots = AutomationRootRegistry.Snapshot();
        return roots.Length == 0 ? null! : direction switch
        {
            NavigateDirection.FirstChild => roots[0],
            NavigateDirection.LastChild => roots[^1],
            _ => null!,
        };
    }

    /// <inheritdoc/>
    public int[] GetRuntimeId() => [DesktopRuntimeId, 0];

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetEmbeddedFragmentRoots() => null!;

    /// <inheritdoc/>
    public void SetFocus()
    {
    }

    /// <inheritdoc/>
    public IRawElementProviderFragment ElementProviderFromPoint(double x, double y)
    {
        var roots = AutomationRootRegistry.Snapshot();
        for (var index = roots.Length - 1; index >= 0; index--)
        {
            if (roots[index].ElementProviderFromPoint(x, y) is { } hit)
            {
                return hit;
            }
        }

        return null!;
    }

    /// <inheritdoc/>
    public IRawElementProviderFragment GetFocus()
    {
        var roots = AutomationRootRegistry.Snapshot();
        for (var index = 0; index < roots.Length; index++)
        {
            if (roots[index].GetFocus() is { } focused)
            {
                return focused;
            }
        }

        return null!;
    }

    /// <summary>Finds the rectangle that holds the bounds of all the windows.</summary>
    /// <returns>The rectangle, or an empty rectangle when there is no window.</returns>
    private static Rect UnionOfRoots()
    {
        var union = Rect.Empty;
        var roots = AutomationRootRegistry.Snapshot();
        for (var index = 0; index < roots.Length; index++)
        {
            union.Union(roots[index].BoundingRectangle);
        }

        return union;
    }
}
