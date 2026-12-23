// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows.Interop;

#nullable disable annotations
#pragma warning disable CA1066, SST1181, SST1204, SST1418, SST1420, SST1426, SST1442, SST1460, SST1642, SST2200, SST2328

/// <summary>Contains the parameters used to describe an <c>HwndSource</c> window.</summary>
public struct HwndSourceParameters
{
    /// <summary>Identifies the Win32 child-window style bit.</summary>
    private const int ChildWindowStyle = 0x40000000;

    /// <summary>Identifies the Win32 clip-children style bit.</summary>
    private const int ClipChildrenWindowStyle = 0x02000000;

    /// <summary>Defines the standard visible top-level window style.</summary>
    private const int DefaultWindowStyle = 0x12CF0000;

    /// <summary>Identifies the Win32 use-default position value.</summary>
    private const int UseDefaultPosition = int.MinValue;

    /// <summary>Stores the window class style.</summary>
    private int _classStyleBits;

    /// <summary>Stores the window style.</summary>
    private int _styleBits;

    /// <summary>Stores the extended window style.</summary>
    private int _extendedStyleBits;

    /// <summary>Stores the horizontal position.</summary>
    private int _x;

    /// <summary>Stores the vertical position.</summary>
    private int _y;

    /// <summary>Stores the width.</summary>
    private int _width;

    /// <summary>Stores the height.</summary>
    private int _height;

    /// <summary>Stores the window name.</summary>
    private string _name;

    /// <summary>Stores the parent window handle.</summary>
    private IntPtr _parent;

    /// <summary>Stores the optional initial message hook.</summary>
    private HwndSourceHook _hwndSourceHook;

    /// <summary>Stores whether layout uses the non-client area.</summary>
    private bool _adjustSizingForNonClientArea;

    /// <summary>Stores whether a size was explicitly assigned.</summary>
    private bool _hasAssignedSize;

    /// <summary>Stores the legacy per-pixel opacity setting.</summary>
    private bool _usesPerPixelOpacity;

    /// <summary>Stores the per-pixel transparency setting.</summary>
    private bool _usesPerPixelTransparency;

    /// <summary>Stores an explicit input-root setting.</summary>
    private bool? _treatAsInputRoot;

    /// <summary>Stores whether ancestors count as non-client area.</summary>
    private bool _treatAncestorsAsNonClientArea;

    /// <summary>Stores an explicit focus restoration mode.</summary>
    private RestoreFocusMode? _restoreFocusMode;

    /// <summary>Stores an explicit menu-mode focus setting.</summary>
    private bool? _acquireHwndFocusInMenuMode;

    /// <summary>Initializes a new instance of the <see cref="HwndSourceParameters"/> class with the specified window name.</summary>
    /// <param name="name">The window name.</param>
    public HwndSourceParameters(string name)
        : this()
    {
        _styleBits = DefaultWindowStyle;
        _width = 1;
        _height = 1;
        _x = UseDefaultPosition;
        _y = UseDefaultPosition;
        WindowName = name;
    }

    /// <summary>Initializes a new instance of the <see cref="HwndSourceParameters"/> class with the specified window name and size.</summary>
    /// <param name="name">The window name.</param>
    /// <param name="width">The initial width.</param>
    /// <param name="height">The initial height.</param>
    public HwndSourceParameters(string name, int width, int height)
        : this(name)
    {
        Width = width;
        Height = height;
    }

    /// <summary>Gets or sets the window class style.</summary>
    public int WindowClassStyle
    {
        get => _classStyleBits;
        set => _classStyleBits = value;
    }

    /// <summary>Gets or sets the window style, always including the clip-children bit after assignment.</summary>
    public int WindowStyle
    {
        get => _styleBits;
        set => _styleBits = value | ClipChildrenWindowStyle;
    }

    /// <summary>Gets or sets the extended window style.</summary>
    public int ExtendedWindowStyle
    {
        get => _extendedStyleBits;
        set => _extendedStyleBits = value;
    }

    /// <summary>Gets or sets the horizontal window position.</summary>
    public int PositionX
    {
        get => _x;
        set => _x = value;
    }

    /// <summary>Gets or sets the vertical window position.</summary>
    public int PositionY
    {
        get => _y;
        set => _y = value;
    }

    /// <summary>Gets or sets the window width.</summary>
    public int Width
    {
        get => _width;
        set
        {
            _width = value;
            _hasAssignedSize = true;
        }
    }

    /// <summary>Gets or sets the window height.</summary>
    public int Height
    {
        get => _height;
        set
        {
            _height = value;
            _hasAssignedSize = true;
        }
    }

    /// <summary>Gets a value indicating whether a size was explicitly assigned.</summary>
    public bool HasAssignedSize => _hasAssignedSize;

    /// <summary>Gets or sets the window name.</summary>
    public string WindowName
    {
        get => _name;
        set => _name = value;
    }

    /// <summary>Gets or sets the parent window handle.</summary>
    public IntPtr ParentWindow
    {
        get => _parent;
        set => _parent = value;
    }

    /// <summary>Gets or sets the hook installed before window creation.</summary>
    public HwndSourceHook HwndSourceHook
    {
        get => _hwndSourceHook;
        set => _hwndSourceHook = value;
    }

    /// <summary>Gets or sets whether layout sizing includes the non-client area.</summary>
    public bool AdjustSizingForNonClientArea
    {
        get => _adjustSizingForNonClientArea;
        set => _adjustSizingForNonClientArea = value;
    }

    /// <summary>Gets or sets whether ancestors are treated as non-client area.</summary>
    public bool TreatAncestorsAsNonClientArea
    {
        get => _treatAncestorsAsNonClientArea;
        set => _treatAncestorsAsNonClientArea = value;
    }

    /// <summary>Gets or sets whether legacy per-pixel opacity is requested.</summary>
    public bool UsesPerPixelOpacity
    {
        get => _usesPerPixelOpacity;
        set => _usesPerPixelOpacity = value;
    }

    /// <summary>Gets or sets whether per-pixel transparency is requested.</summary>
    public bool UsesPerPixelTransparency
    {
        get => _usesPerPixelTransparency;
        set => _usesPerPixelTransparency = value;
    }

    /// <summary>Gets or sets the focus restoration mode.</summary>
    public RestoreFocusMode RestoreFocusMode
    {
        get => _restoreFocusMode ?? RestoreFocusMode.Auto;
        set => _restoreFocusMode = value;
    }

    /// <summary>Gets or sets whether menu mode acquires native window focus.</summary>
    public bool AcquireHwndFocusInMenuMode
    {
        get => _acquireHwndFocusInMenuMode ?? true;
        set => _acquireHwndFocusInMenuMode = value;
    }

    /// <summary>Gets or sets whether the described window is an input root.</summary>
    public bool TreatAsInputRoot
    {
        get => _treatAsInputRoot ?? ((uint)_styleBits & ChildWindowStyle) == 0;
        set => _treatAsInputRoot = value;
    }

    /// <summary>Sets the horizontal and vertical window position.</summary>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    public void SetPosition(int x, int y)
    {
        _x = x;
        _y = y;
    }

    /// <summary>Sets the window width and height.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    public void SetSize(int width, int height)
    {
        _width = width;
        _height = height;
        _hasAssignedSize = true;
    }

    /// <inheritdoc/>
    public override int GetHashCode() => base.GetHashCode();

    /// <inheritdoc/>
    public override bool Equals(object obj)
    {
        if (obj is null)
        {
            return false;
        }

        return Equals((HwndSourceParameters)obj);
    }

    /// <summary>Determines whether this value equals another parameter block.</summary>
    /// <param name="obj">The parameter block to compare.</param>
    /// <returns><see langword="true"/> when the compared creation parameters are equal.</returns>
    public bool Equals(HwndSourceParameters obj) =>
        _classStyleBits == obj._classStyleBits
        && _styleBits == obj._styleBits
        && _extendedStyleBits == obj._extendedStyleBits
        && _x == obj._x
        && _y == obj._y
        && _width == obj._width
        && _height == obj._height
        && _name == obj._name
        && _parent == obj._parent
        && _hwndSourceHook == obj._hwndSourceHook
        && _adjustSizingForNonClientArea == obj._adjustSizingForNonClientArea
        && _hasAssignedSize == obj._hasAssignedSize
        && _usesPerPixelOpacity == obj._usesPerPixelOpacity
        && _usesPerPixelTransparency == obj._usesPerPixelTransparency;

    /// <summary>Determines whether two parameter blocks are equal.</summary>
    /// <param name="a">The first parameter block.</param>
    /// <param name="b">The second parameter block.</param>
    /// <returns><see langword="true"/> when the parameter blocks are equal.</returns>
    public static bool operator ==(HwndSourceParameters a, HwndSourceParameters b) => a.Equals(b);

    /// <summary>Determines whether two parameter blocks are unequal.</summary>
    /// <param name="a">The first parameter block.</param>
    /// <param name="b">The second parameter block.</param>
    /// <returns><see langword="true"/> when the parameter blocks are unequal.</returns>
    public static bool operator !=(HwndSourceParameters a, HwndSourceParameters b) => !a.Equals(b);

    /// <summary>Resolves modern transparency and legacy opacity for native child windows.</summary>
    /// <returns>Whether the source uses a layered window.</returns>
    internal bool GetEffectivePerPixelOpacity()
    {
        if (_usesPerPixelTransparency && _usesPerPixelOpacity)
        {
            throw new InvalidOperationException("UsesPerPixelOpacity cannot be combined with UsesPerPixelTransparency.");
        }

        return _usesPerPixelTransparency || (_usesPerPixelOpacity && (WindowStyle & ChildWindowStyle) == 0);
    }
}

#nullable restore annotations
#pragma warning restore CA1066, SST1181, SST1204, SST1418, SST1420, SST1426, SST1442, SST1460, SST1642, SST2200, SST2328
