// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>The OLE and clipboard constants of drag and drop; values follow the Windows SDK headers.</summary>
internal static class OleConstants
{
    /// <summary>The <c>S_OK</c> result.</summary>
    internal const int Ok = 0;

    /// <summary>The <c>S_FALSE</c> result.</summary>
    internal const int False = 1;

    /// <summary>The <c>E_NOTIMPL</c> result.</summary>
    internal const int NotImplemented = unchecked((int)0x80004001);

    /// <summary>The <c>E_NOINTERFACE</c> result.</summary>
    internal const int NoInterface = unchecked((int)0x80004002);

    /// <summary>The <c>E_POINTER</c> result.</summary>
    internal const int InvalidPointer = unchecked((int)0x80004003);

    /// <summary>The <c>E_UNEXPECTED</c> result.</summary>
    internal const int Unexpected = unchecked((int)0x8000FFFF);

    /// <summary>The <c>E_OUTOFMEMORY</c> result.</summary>
    internal const int OutOfMemory = unchecked((int)0x8007000E);

    /// <summary>The <c>E_INVALIDARG</c> result.</summary>
    internal const int InvalidArgument = unchecked((int)0x80070057);

    /// <summary>The <c>DV_E_FORMATETC</c> result: the format is not offered.</summary>
    internal const int InvalidFormat = unchecked((int)0x80040064);

    /// <summary>The <c>DV_E_DVASPECT</c> result: the aspect is not offered.</summary>
    internal const int InvalidAspect = unchecked((int)0x80040065);

    /// <summary>The <c>DV_E_TYMED</c> result: the storage kind is not offered.</summary>
    internal const int InvalidMedium = unchecked((int)0x80040069);

    /// <summary>The <c>OLE_E_ADVISENOTSUPPORTED</c> result.</summary>
    internal const int AdviseNotSupported = unchecked((int)0x80040003);

    /// <summary>The <c>DATA_S_SAMEFORMATETC</c> result: the format is its own canonical form.</summary>
    internal const int DataSameFormat = 0x00040130;

    /// <summary>The <c>DRAGDROP_S_DROP</c> result: the drag ends with a drop.</summary>
    internal const int DragDropDrop = 0x00040100;

    /// <summary>The <c>DRAGDROP_S_CANCEL</c> result: the drag is cancelled.</summary>
    internal const int DragDropCancel = 0x00040101;

    /// <summary>The <c>DRAGDROP_S_USEDEFAULTCURSORS</c> result: the standard cursors are shown.</summary>
    internal const int DragDropUseDefaultCursors = 0x00040102;

    /// <summary>The <c>CLIPBRD_E_CANT_OPEN</c> result: another process holds the clipboard open.</summary>
    internal const int ClipboardCannotOpen = unchecked((int)0x800401D0);

    /// <summary>The <c>STG_E_INVALIDFUNCTION</c> result.</summary>
    internal const int StorageInvalidFunction = unchecked((int)0x80030001);

    /// <summary>The <c>STG_E_ACCESSDENIED</c> result.</summary>
    internal const int StorageAccessDenied = unchecked((int)0x80030005);

    /// <summary>The <c>STG_E_INVALIDPOINTER</c> result.</summary>
    internal const int StorageInvalidPointer = unchecked((int)0x80030009);

    /// <summary>The <c>STG_E_INVALIDFLAG</c> result.</summary>
    internal const int StorageInvalidFlag = unchecked((int)0x800300FF);

    /// <summary>The <c>RPC_E_CHANGED_MODE</c> result: the thread is in another apartment mode.</summary>
    internal const int ChangedMode = unchecked((int)0x80010106);

    /// <summary>The <c>TYMED_HGLOBAL</c> storage kind.</summary>
    internal const uint MediumGlobal = 1;

    /// <summary>The <c>TYMED_FILE</c> storage kind.</summary>
    internal const uint MediumFile = 2;

    /// <summary>The <c>TYMED_ISTREAM</c> storage kind.</summary>
    internal const uint MediumStream = 4;

    /// <summary>The <c>TYMED_ISTORAGE</c> storage kind.</summary>
    internal const uint MediumStorage = 8;

    /// <summary>The <c>TYMED_GDI</c> storage kind.</summary>
    internal const uint MediumGdi = 16;

    /// <summary>The <c>TYMED_MFPICT</c> storage kind.</summary>
    internal const uint MediumMetafilePicture = 32;

    /// <summary>The <c>TYMED_ENHMF</c> storage kind.</summary>
    internal const uint MediumEnhancedMetafile = 64;

    /// <summary>The <c>DVASPECT_CONTENT</c> aspect.</summary>
    internal const uint AspectContent = 1;

    /// <summary>The <c>DATADIR_GET</c> direction.</summary>
    internal const uint DirectionGet = 1;

    /// <summary>The <c>DROPEFFECT_NONE</c> effect.</summary>
    internal const uint EffectNone = 0;

    /// <summary>The <c>DROPEFFECT_COPY</c> effect.</summary>
    internal const uint EffectCopy = 1;

    /// <summary>The <c>DROPEFFECT_MOVE</c> effect.</summary>
    internal const uint EffectMove = 2;

    /// <summary>The <c>DROPEFFECT_LINK</c> effect.</summary>
    internal const uint EffectLink = 4;

    /// <summary>The <c>DROPEFFECT_SCROLL</c> effect.</summary>
    internal const uint EffectScroll = 0x80000000;

    /// <summary>The <c>CF_TEXT</c> format.</summary>
    internal const ushort FormatText = 1;

    /// <summary>The <c>CF_METAFILEPICT</c> format.</summary>
    internal const ushort FormatMetafilePicture = 3;

    /// <summary>The <c>CF_BITMAP</c> format.</summary>
    internal const ushort FormatBitmap = 2;

    /// <summary>The <c>CF_OEMTEXT</c> format.</summary>
    internal const ushort FormatOemText = 7;

    /// <summary>The <c>CF_DIB</c> format.</summary>
    internal const ushort FormatDib = 8;

    /// <summary>The <c>CF_UNICODETEXT</c> format.</summary>
    internal const ushort FormatUnicodeText = 13;

    /// <summary>The <c>CF_HDROP</c> format.</summary>
    internal const ushort FormatDrop = 15;

    /// <summary>The <c>CF_ENHMETAFILE</c> format.</summary>
    internal const ushort FormatEnhancedMetafile = 14;

    /// <summary>The <c>CF_DIBV5</c> format.</summary>
    internal const ushort FormatDibV5 = 17;

    /// <summary>The <c>MK_LBUTTON</c> key state.</summary>
    internal const uint KeyLeftButton = 1;

    /// <summary>The <c>MK_RBUTTON</c> key state.</summary>
    internal const uint KeyRightButton = 2;

    /// <summary>The <c>MK_SHIFT</c> key state.</summary>
    internal const uint KeyShift = 4;

    /// <summary>The <c>MK_CONTROL</c> key state.</summary>
    internal const uint KeyControl = 8;

    /// <summary>The <c>MK_MBUTTON</c> key state.</summary>
    internal const uint KeyMiddleButton = 16;

    /// <summary>The <c>MK_ALT</c> key state.</summary>
    internal const uint KeyAlt = 32;

    /// <summary>The <c>IID_IUnknown</c> interface id.</summary>
    internal static readonly Guid IUnknown = new("00000000-0000-0000-C000-000000000046");

    /// <summary>The <c>IID_IDataObject</c> interface id.</summary>
    internal static readonly Guid IDataObject = new("0000010e-0000-0000-C000-000000000046");

    /// <summary>The <c>IID_IEnumFORMATETC</c> interface id.</summary>
    internal static readonly Guid IEnumFormatEtc = new("00000103-0000-0000-C000-000000000046");

    /// <summary>The <c>IID_IDropTarget</c> interface id.</summary>
    internal static readonly Guid IDropTarget = new("00000122-0000-0000-C000-000000000046");

    /// <summary>The <c>IID_IDropSource</c> interface id.</summary>
    internal static readonly Guid IDropSource = new("00000121-0000-0000-C000-000000000046");

    /// <summary>The <c>IID_IStream</c> interface id.</summary>
    internal static readonly Guid IStream = new("0000000c-0000-0000-C000-000000000046");

    /// <summary>The <c>IID_ISequentialStream</c> interface id.</summary>
    internal static readonly Guid ISequentialStream = new("0c733a30-2a1c-11ce-ade5-00aa0044773d");

    /// <summary>The <c>CLSID_DragDropHelper</c> class id of the shell's drag image helper.</summary>
    internal static readonly Guid DragDropHelper = new("4657278a-411b-11d2-839a-00c04fd918d0");

    /// <summary>The <c>IID_IDragSourceHelper</c> interface id.</summary>
    internal static readonly Guid IDragSourceHelper = new("de5bf786-477a-11d2-839d-00c04fd918d0");

    /// <summary>The <c>IID_IDropTargetHelper</c> interface id.</summary>
    internal static readonly Guid IDropTargetHelper = new("4657278b-411b-11d2-839a-00c04fd918d0");

    /// <summary>Gets whether a result is a failure.</summary>
    /// <param name="result">The <c>HRESULT</c>.</param>
    /// <returns><see langword="true"/> when the severity bit is set.</returns>
    internal static bool Failed(int result) => result < 0;
}
