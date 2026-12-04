// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/InkCanvas.cs.
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Input.StylusPlugIns;

namespace System.Windows.Controls;

/// <summary>Dynamic renderer member of <see cref="InkCanvas"/>.</summary>
public partial class InkCanvas
{
    /// <summary>The renderer that draws ink while it is collected.</summary>
    private DynamicRenderer? _dynamicRenderer;

    /// <summary>Whether the dynamic renderer missed the stylus down and has to restart when the next stroke begins.</summary>
    private bool _resetDynamicRenderer;

    /// <summary>Gets the renderer that draws ink while it is being collected, without checking the thread.</summary>
    internal DynamicRenderer? InternalDynamicRenderer => _dynamicRenderer;

    /// <summary>Gets or sets the renderer that draws ink while it is being collected; it is a plug-in of the stylus plug-ins of the canvas.</summary>
    protected DynamicRenderer? DynamicRenderer
    {
        get
        {
            VerifyAccess();
            return _dynamicRenderer;
        }

        set
        {
            VerifyAccess();
            ReplaceDynamicRenderer(value);
        }
    }

    /// <summary>Hooks the dynamic renderer up to the presenter, or takes it off, depending on whether it is enabled.</summary>
    internal void UpdateDynamicRenderer() => UpdateDynamicRenderer(DefaultDrawingAttributes);

    /// <summary>Builds the tree of the canvas as WPF does here, and hooks the dynamic renderer up to the presenter, or takes it off when it is disabled.</summary>
    /// <param name="newDrawingAttributes">The drawing attributes the renderer draws with.</param>
    internal void UpdateDynamicRenderer(DrawingAttributes newDrawingAttributes)
    {
        _ = ApplyTemplate();
        if (_dynamicRenderer is not { } renderer)
        {
            return;
        }

        renderer.DrawingAttributes = newDrawingAttributes;
        var attached = _inkPresenter.ContainsAttachedVisual(renderer.RootVisual);
        if (renderer.Enabled && !attached)
        {
            _inkPresenter.AttachVisuals(renderer.RootVisual, newDrawingAttributes);
        }
        else if (!renderer.Enabled && attached)
        {
            _inkPresenter.DetachVisuals(renderer.RootVisual);
        }
    }

    /// <summary>Remembers that the dynamic renderer has to restart when the next stroke begins.</summary>
    internal void FlagDynamicRendererReset() => _resetDynamicRenderer = true;

    /// <summary>Stops the ink that the dynamic renderer draws, because the canvas no longer collects it, by turning the renderer off and on.</summary>
    internal void RestartDynamicRenderer()
    {
        if (_dynamicRenderer is not { } renderer || !IsInkMode(ActiveEditingMode))
        {
            return;
        }

        renderer.Enabled = false;
        renderer.Enabled = true;
    }

    /// <summary>Turns the dynamic renderer on while the active editing mode collects ink and off otherwise.</summary>
    /// <param name="mode">The active editing mode.</param>
    internal void ApplyDynamicRendererMode(InkCanvasEditingMode mode)
    {
        if (_dynamicRenderer is not { } renderer)
        {
            return;
        }

        var collectsInk = IsInkMode(mode);
        if (renderer.Enabled == collectsInk)
        {
            return;
        }

        renderer.Enabled = collectsInk;
        UpdateDynamicRenderer();
        if (!collectsInk)
        {
            return;
        }

        // A renderer that is turned on in the middle of a stroke missed the stylus down.
        _resetDynamicRenderer = _editingCoordinator.StylusOrMouseIsDown;
    }

    /// <summary>Determines whether an editing mode collects ink.</summary>
    /// <param name="mode">The editing mode.</param>
    /// <returns><see langword="true"/> for the ink and gesture modes.</returns>
    private static bool IsInkMode(InkCanvasEditingMode mode) =>
        mode is InkCanvasEditingMode.Ink or InkCanvasEditingMode.GestureOnly or InkCanvasEditingMode.InkAndGesture;

    /// <summary>Restarts the dynamic renderer from the first points of a stroke when it missed the stylus down.</summary>
    /// <param name="points">The first points of the stroke.</param>
    private void ResetDynamicRendererIfFlagged(StylusPointCollection points)
    {
        if (!_resetDynamicRenderer)
        {
            return;
        }

        _resetDynamicRenderer = false;
        var device = _editingCoordinator.GetInputDeviceForReset();
        if (_dynamicRenderer is null || device is null)
        {
            return;
        }

        _dynamicRenderer.Reset(device as StylusDevice, points);
    }

    /// <summary>Replaces the dynamic renderer, keeping its place among the stylus plug-ins.</summary>
    /// <param name="value">The new renderer, or <see langword="null"/>.</param>
    private void ReplaceDynamicRenderer(DynamicRenderer? value)
    {
        if (ReferenceEquals(value, _dynamicRenderer))
        {
            return;
        }

        var previousIndex = -1;
        if (_dynamicRenderer is { } previous)
        {
            previousIndex = StylusPlugIns.IndexOf(previous);
            if (previousIndex != -1)
            {
                StylusPlugIns.RemoveAt(previousIndex);
            }

            if (_inkPresenter.ContainsAttachedVisual(previous.RootVisual))
            {
                _inkPresenter.DetachVisuals(previous.RootVisual);
            }
        }

        _dynamicRenderer = value;
        if (value is null)
        {
            return;
        }

        if (!StylusPlugIns.Contains(value))
        {
            if (previousIndex != -1)
            {
                StylusPlugIns.Insert(previousIndex, value);
            }
            else
            {
                StylusPlugIns.Add(value);
            }
        }

        UpdateDynamicRenderer();
    }
}
