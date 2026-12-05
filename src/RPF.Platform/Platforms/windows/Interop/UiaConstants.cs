// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>The constants of UI Automation and of the OLE automation types it uses; values follow the Windows SDK headers.</summary>
internal static class UiaConstants
{
    /// <summary>The <c>WM_GETOBJECT</c> message.</summary>
    internal const uint WmGetObject = 0x003D;

    /// <summary>The <c>UiaRootObjectId</c>, the object identifier with which a client asks for the provider of a window.</summary>
    internal const int RootObjectId = -25;

    /// <summary>The <c>VT_EMPTY</c> type.</summary>
    internal const ushort VtEmpty = 0;

    /// <summary>The <c>VT_I4</c> type.</summary>
    internal const ushort VtInt = 3;

    /// <summary>The <c>VT_R8</c> type.</summary>
    internal const ushort VtDouble = 5;

    /// <summary>The <c>VT_BSTR</c> type.</summary>
    internal const ushort VtString = 8;

    /// <summary>The <c>VT_BOOL</c> type.</summary>
    internal const ushort VtBool = 11;

    /// <summary>The <c>VT_UNKNOWN</c> type.</summary>
    internal const ushort VtUnknown = 13;

    /// <summary>The <c>VT_ARRAY</c> flag.</summary>
    internal const ushort VtArray = 0x2000;

    /// <summary>The value of a <c>VARIANT_BOOL</c> that is true.</summary>
    internal const long VariantTrue = -1;

    /// <summary>The <c>UIA_E_ELEMENTNOTENABLED</c> result.</summary>
    internal const int ElementNotEnabled = unchecked((int)0x80040200);

    /// <summary>The <c>UIA_E_ELEMENTNOTAVAILABLE</c> result.</summary>
    internal const int ElementNotAvailable = unchecked((int)0x80040201);

    /// <summary>The <c>UIA_E_NOTSUPPORTED</c> result.</summary>
    internal const int NotSupported = unchecked((int)0x80040204);

    /// <summary>The <c>UIA_E_INVALIDOPERATION</c> result.</summary>
    internal const int InvalidOperation = unchecked((int)0x80131509);

    /// <summary>The <c>E_FAIL</c> result.</summary>
    internal const int Failed = unchecked((int)0x80004005);

    /// <summary>The number of values in a bounding rectangle.</summary>
    internal const int RectangleLength = 4;

    /// <summary>The number of values in a point.</summary>
    internal const int PointLength = 2;

    /// <summary>The number of device-independent units per inch.</summary>
    internal const double UnitsPerInch = 96.0;

    /// <summary>The size of a pointer on 32-bit Windows, where a <c>VARIANT</c> that is passed by value is pushed on the stack.</summary>
    internal const int X86PointerSize = 4;

    /// <summary>The identifier of the Text pattern 2, which the Text pattern object of the bridge answers as well.</summary>
    internal const int Text2PatternId = 10_024;
}
