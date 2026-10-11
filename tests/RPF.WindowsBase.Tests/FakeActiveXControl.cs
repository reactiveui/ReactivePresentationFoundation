// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;
using RPF.Presentation;

namespace RPF.WindowsBase.Tests;

/// <summary>A control that records the calls an <see cref="ActiveXHost"/> makes, as the Windows control does over its OLE interfaces.</summary>
internal sealed class FakeActiveXControl : IActiveXControl
{
    /// <summary>Gets or sets whether the control asks for its site before it runs.</summary>
    public bool NeedsClientSiteFirst { get; set; }

    /// <summary>Gets or sets whether the control is windowless.</summary>
    public bool IsWindowless { get; set; }

    /// <summary>Gets the calls in the order they were made.</summary>
    internal List<string> Calls { get; } = [];

    /// <summary>Gets the rectangles that were set, in order.</summary>
    internal List<ActiveXBounds> Rects { get; } = [];

    /// <summary>Gets or sets the window the control reports.</summary>
    internal nint Window { get; set; }

    /// <summary>Gets or sets the <c>HRESULT</c> of the window call.</summary>
    internal int WindowResult { get; set; }

    /// <summary>Gets or sets the <c>HRESULT</c> of the verb call.</summary>
    internal int VerbResult { get; set; }

    /// <summary>Gets or sets whether the control handles the keys it is offered.</summary>
    internal bool AcceleratorHandled { get; set; }

    /// <summary>Gets or sets an action that runs inside the accelerator call, to let a test call back into the host.</summary>
    internal Action? OnAccelerator { get; set; }

    /// <summary>Gets the parent of the last verb.</summary>
    internal nint VerbParent { get; private set; }

    /// <summary>Gets the position of the last verb.</summary>
    internal ActiveXBounds VerbBounds { get; private set; }

    /// <summary>Gets the window of the last reparenting.</summary>
    internal nint ReparentedWindow { get; private set; }

    /// <summary>Gets the parent of the last reparenting.</summary>
    internal nint ReparentedTo { get; private set; }

    /// <summary>Gets the last keyboard message.</summary>
    internal MSG LastMessage { get; private set; }

    /// <summary>Gets whether the control was disposed.</summary>
    internal bool IsDisposed { get; private set; }

    /// <inheritdoc/>
    public void SetClientSite(bool attach) => Calls.Add($"SetClientSite:{attach}");

    /// <inheritdoc/>
    public void Run() => Calls.Add("Run");

    /// <inheritdoc/>
    public int DoVerb(int verb, nint parentWindow, ActiveXBounds bounds)
    {
        Calls.Add($"DoVerb:{verb}");
        VerbParent = parentWindow;
        VerbBounds = bounds;
        return VerbResult;
    }

    /// <inheritdoc/>
    public void InPlaceDeactivate() => Calls.Add("InPlaceDeactivate");

    /// <inheritdoc/>
    public int UIDeactivate()
    {
        Calls.Add("UIDeactivate");
        return 0;
    }

    /// <inheritdoc/>
    public int GetWindow(out nint window)
    {
        window = Window;
        return WindowResult;
    }

    /// <inheritdoc/>
    public void SetObjectRects(ActiveXBounds bounds)
    {
        Calls.Add("SetObjectRects");
        Rects.Add(bounds);
    }

    /// <inheritdoc/>
    public void SetWindowParent(nint window, nint parent)
    {
        Calls.Add("SetWindowParent");
        ReparentedWindow = window;
        ReparentedTo = parent;
    }

    /// <inheritdoc/>
    public bool TranslateAccelerator(ref MSG message)
    {
        Calls.Add("TranslateAccelerator");
        LastMessage = message;
        OnAccelerator?.Invoke();
        return AcceleratorHandled;
    }

    /// <inheritdoc/>
    public void StartEvents() => Calls.Add("StartEvents");

    /// <inheritdoc/>
    public void StopEvents() => Calls.Add("StopEvents");

    /// <inheritdoc/>
    public void Dispose()
    {
        Calls.Add("Dispose");
        IsDisposed = true;
    }
}
