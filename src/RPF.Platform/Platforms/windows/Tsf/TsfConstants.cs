// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Shared/MS/Win32/UnsafeNativeMethodsTextServices.cs.
namespace RPF.Platform.Windows;

/// <summary>The Text Services Framework constants the text store uses; values follow the Windows SDK headers (<c>textstor.h</c>, <c>msctf.h</c>).</summary>
internal static class TsfConstants
{
    /// <summary>The <c>TS_LF_SYNC</c> lock flag: the lock must be granted before the request returns.</summary>
    internal const int LockSync = 0x1;

    /// <summary>The <c>TS_LF_READ</c> lock flag.</summary>
    internal const int LockRead = 0x2;

    /// <summary>The <c>TS_LF_WRITE</c> lock flag.</summary>
    internal const int LockWrite = 0x4;

    /// <summary>The <c>TS_LF_READWRITE</c> lock flags.</summary>
    internal const int LockReadWrite = 0x6;

    /// <summary>The <c>TS_SD_READONLY</c> dynamic status flag.</summary>
    internal const int StatusReadOnly = 0x1;

    /// <summary>The <c>TS_SS_NOHIDDENTEXT</c> static status flag: the document has no hidden text.</summary>
    internal const int StatusNoHiddenText = 0x8;

    /// <summary>The <c>TS_IAS_QUERYONLY</c> flag: the insertion is only asked about.</summary>
    internal const int InsertQueryOnly = 0x1;

    /// <summary>The <c>TS_DEFAULT_SELECTION</c> index: the only selection.</summary>
    internal const int DefaultSelection = -1;

    /// <summary>The <c>TS_AE_START</c> active selection end.</summary>
    internal const int ActiveEndStart = 1;

    /// <summary>The <c>TS_AE_END</c> active selection end.</summary>
    internal const int ActiveEndEnd = 2;

    /// <summary>The <c>TS_S_ASYNC</c> result: the lock is granted later.</summary>
    internal const int AsyncLock = 0x00040300;

    /// <summary>The <c>TS_E_INVALIDPOS</c> result: a position is outside the document.</summary>
    internal const int InvalidPosition = unchecked((int)0x80040200);

    /// <summary>The <c>TS_E_NOLOCK</c> result: the call needs a lock the caller does not hold.</summary>
    internal const int NoLock = unchecked((int)0x80040201);

    /// <summary>The <c>CONNECT_E_ADVISELIMIT</c> result: a sink is already advised.</summary>
    internal const int AdviseLimit = unchecked((int)0x80040201);

    /// <summary>The <c>TS_E_NOSELECTION</c> result: the document has no selection.</summary>
    internal const int NoSelection = unchecked((int)0x80040205);

    /// <summary>The <c>TS_E_NOLAYOUT</c> result: the layout of the document is not available.</summary>
    internal const int NoLayout = unchecked((int)0x80040206);

    /// <summary>The <c>TS_E_SYNCHRONOUS</c> result: a lock that must be synchronous cannot be granted.</summary>
    internal const int Synchronous = unchecked((int)0x80040208);

    /// <summary>The <c>TS_E_READONLY</c> result: the document is read only.</summary>
    internal const int ReadOnly = unchecked((int)0x80040209);

    /// <summary>The <c>TS_E_FORMAT</c> result: the format is not supported.</summary>
    internal const int Format = unchecked((int)0x8004020a);

    /// <summary>The <c>TF_CONVERSIONMODE_NATIVE</c> bit; the conversion and sentence compartments use the bits of <c>IME_CMODE_*</c> and <c>IME_SMODE_*</c>.</summary>
    internal const int ConversionNative = 0x1;

    /// <summary>The <c>TF_ES_SYNC</c> edit session flag.</summary>
    internal const int EditSync = 0x1;

    /// <summary>The <c>TF_ES_READ</c> edit session flag.</summary>
    internal const int EditRead = 0x2;

    /// <summary>The <c>VT_I4</c> variant type that the compartments of the keyboard use.</summary>
    internal const ushort VariantInt = 3;

    /// <summary>The <c>TF_LS_NONE</c> line style.</summary>
    internal const int LineNone = 0;

    /// <summary>The <c>TF_LS_SOLID</c> line style.</summary>
    internal const int LineSolid = 1;

    /// <summary>The <c>TF_LS_DOT</c> line style.</summary>
    internal const int LineDot = 2;

    /// <summary>The <c>TF_LS_DASH</c> line style.</summary>
    internal const int LineDash = 3;

    /// <summary>The <c>TF_LS_SQUIGGLE</c> line style.</summary>
    internal const int LineSquiggle = 4;

    /// <summary>The <c>TF_ATTR_INPUT</c> attribute.</summary>
    internal const int AttributeInput = 0;

    /// <summary>The <c>TF_ATTR_TARGET_CONVERTED</c> attribute.</summary>
    internal const int AttributeTargetConverted = 1;

    /// <summary>The <c>TF_ATTR_CONVERTED</c> attribute.</summary>
    internal const int AttributeConverted = 2;

    /// <summary>The <c>TF_ATTR_TARGET_NOTCONVERTED</c> attribute.</summary>
    internal const int AttributeTargetNotConverted = 3;

    /// <summary>The <c>TF_ATTR_INPUT_ERROR</c> attribute.</summary>
    internal const int AttributeInputError = 4;

    /// <summary>The <c>TF_ATTR_FIXEDCONVERTED</c> attribute.</summary>
    internal const int AttributeFixedConverted = 5;

    /// <summary>The slot of <c>ITextStoreACP::AdviseSink</c>.</summary>
    internal const int StoreAdviseSlot = 3;

    /// <summary>The slot of <c>ITextStoreACP::UnadviseSink</c>.</summary>
    internal const int StoreUnadviseSlot = 4;

    /// <summary>The slot of <c>ITextStoreACP::RequestLock</c>.</summary>
    internal const int StoreRequestLockSlot = 5;

    /// <summary>The slot of <c>ITextStoreACP::GetStatus</c>.</summary>
    internal const int StoreGetStatusSlot = 6;

    /// <summary>The slot of <c>ITextStoreACP::QueryInsert</c>.</summary>
    internal const int StoreQueryInsertSlot = 7;

    /// <summary>The slot of <c>ITextStoreACP::GetSelection</c>.</summary>
    internal const int StoreGetSelectionSlot = 8;

    /// <summary>The slot of <c>ITextStoreACP::SetSelection</c>.</summary>
    internal const int StoreSetSelectionSlot = 9;

    /// <summary>The slot of <c>ITextStoreACP::GetText</c>.</summary>
    internal const int StoreGetTextSlot = 10;

    /// <summary>The slot of <c>ITextStoreACP::SetText</c>.</summary>
    internal const int StoreSetTextSlot = 11;

    /// <summary>The slot of <c>ITextStoreACP::GetFormattedText</c>.</summary>
    internal const int StoreGetFormattedTextSlot = 12;

    /// <summary>The slot of <c>ITextStoreACP::GetEmbedded</c>.</summary>
    internal const int StoreGetEmbeddedSlot = 13;

    /// <summary>The slot of <c>ITextStoreACP::QueryInsertEmbedded</c>.</summary>
    internal const int StoreQueryInsertEmbeddedSlot = 14;

    /// <summary>The slot of <c>ITextStoreACP::InsertEmbedded</c>.</summary>
    internal const int StoreInsertEmbeddedSlot = 15;

    /// <summary>The slot of <c>ITextStoreACP::InsertTextAtSelection</c>.</summary>
    internal const int StoreInsertTextAtSelectionSlot = 16;

    /// <summary>The slot of <c>ITextStoreACP::InsertEmbeddedAtSelection</c>.</summary>
    internal const int StoreInsertEmbeddedAtSelectionSlot = 17;

    /// <summary>The slot of <c>ITextStoreACP::RequestSupportedAttrs</c>.</summary>
    internal const int StoreRequestSupportedAttrsSlot = 18;

    /// <summary>The slot of <c>ITextStoreACP::RequestAttrsAtPosition</c>.</summary>
    internal const int StoreRequestAttrsAtPositionSlot = 19;

    /// <summary>The slot of <c>ITextStoreACP::RequestAttrsTransitioningAtPosition</c>.</summary>
    internal const int StoreRequestAttrsTransitioningSlot = 20;

    /// <summary>The slot of <c>ITextStoreACP::FindNextAttrTransition</c>.</summary>
    internal const int StoreFindNextAttrTransitionSlot = 21;

    /// <summary>The slot of <c>ITextStoreACP::RetrieveRequestedAttrs</c>.</summary>
    internal const int StoreRetrieveRequestedAttrsSlot = 22;

    /// <summary>The slot of <c>ITextStoreACP::GetEndACP</c>.</summary>
    internal const int StoreGetEndSlot = 23;

    /// <summary>The slot of <c>ITextStoreACP::GetActiveView</c>.</summary>
    internal const int StoreGetActiveViewSlot = 24;

    /// <summary>The slot of <c>ITextStoreACP::GetACPFromPoint</c>.</summary>
    internal const int StoreGetAcpFromPointSlot = 25;

    /// <summary>The slot of <c>ITextStoreACP::GetTextExt</c>.</summary>
    internal const int StoreGetTextExtSlot = 26;

    /// <summary>The slot of <c>ITextStoreACP::GetScreenExt</c>.</summary>
    internal const int StoreGetScreenExtSlot = 27;

    /// <summary>The slot of <c>ITextStoreACP::GetWnd</c>.</summary>
    internal const int StoreGetWndSlot = 28;

    /// <summary>The number of slots of <c>ITextStoreACP</c>.</summary>
    internal const int StoreSlots = 29;

    /// <summary>The slot of <c>ITextStoreACPSink::OnLockGranted</c>.</summary>
    internal const int SinkLockGrantedSlot = 8;

    /// <summary>The slot of <c>ITextStoreACPSink::OnTextChange</c>.</summary>
    internal const int SinkTextChangeSlot = 3;

    /// <summary>The slot of <c>ITextStoreACPSink::OnSelectionChange</c>.</summary>
    internal const int SinkSelectionChangeSlot = 4;

    /// <summary>The slot of <c>ITextStoreACPSink::OnLayoutChange</c>.</summary>
    internal const int SinkLayoutChangeSlot = 5;

    /// <summary>The slot of <c>ITextStoreACPSink::OnStatusChange</c>.</summary>
    internal const int SinkStatusChangeSlot = 6;

    /// <summary>The slot of <c>ITfContextOwnerCompositionSink::OnStartComposition</c>.</summary>
    internal const int CompositionStartSlot = 3;

    /// <summary>The slot of <c>ITfContextOwnerCompositionSink::OnUpdateComposition</c>.</summary>
    internal const int CompositionUpdateSlot = 4;

    /// <summary>The slot of <c>ITfContextOwnerCompositionSink::OnEndComposition</c>.</summary>
    internal const int CompositionEndSlot = 5;

    /// <summary>The number of slots of <c>ITfContextOwnerCompositionSink</c>.</summary>
    internal const int CompositionSinkSlots = 6;

    /// <summary>The slot of <c>ITfCompartmentEventSink::OnChange</c>.</summary>
    internal const int CompartmentChangeSlot = 3;

    /// <summary>The number of slots of <c>ITfCompartmentEventSink</c>.</summary>
    internal const int CompartmentSinkSlots = 4;

    /// <summary>The slot of <c>ITfEditSession::DoEditSession</c>.</summary>
    internal const int EditSessionSlot = 3;

    /// <summary>The number of slots of <c>ITfEditSession</c>.</summary>
    internal const int EditSessionSlots = 4;

    /// <summary>The interface id of <c>ITextStoreACP</c>.</summary>
    internal static readonly Guid TextStoreAcp = new("28888fe3-c2a0-483a-a3ea-8cb1ce51ff3d");

    /// <summary>The interface id of <c>ITextStoreACPSink</c>.</summary>
    internal static readonly Guid TextStoreAcpSink = new("22d44c94-a419-4542-a272-ae26093ececf");

    /// <summary>The interface id of <c>ITfContextOwnerCompositionSink</c>.</summary>
    internal static readonly Guid ContextOwnerCompositionSink = new("5F20AA40-B57A-4F34-96AB-3576F377CC79");

    /// <summary>The interface id of <c>ITfCompartmentEventSink</c>.</summary>
    internal static readonly Guid CompartmentEventSink = new("743abd5f-f26d-48df-8cc5-238492419b64");

    /// <summary>The interface id of <c>ITfEditSession</c>.</summary>
    internal static readonly Guid EditSession = new("aa80e803-2021-11d2-93e0-0060b067b86e");

    /// <summary>The interface id of <c>ITfThreadMgr</c>.</summary>
    internal static readonly Guid ThreadManager = new("aa80e801-2021-11d2-93e0-0060b067b86e");

    /// <summary>The interface id of <c>ITfCompartmentMgr</c>.</summary>
    internal static readonly Guid CompartmentManager = new("7dcf57ac-18ad-438b-824d-979bffb74b7c");

    /// <summary>The interface id of <c>ITfSource</c>.</summary>
    internal static readonly Guid Source = new("4ea48a35-60ae-446f-8fd6-e6a8d82459f7");

    /// <summary>The interface id of <c>ITfRangeACP</c>.</summary>
    internal static readonly Guid RangeAcp = new("057a6296-029b-4154-b79a-0d461d4ea94c");

    /// <summary>The interface id of <c>ITfFnReconversion</c>.</summary>
    internal static readonly Guid FnReconversion = new("4cea93c0-0a58-11d3-8df0-00105a2799b5");

    /// <summary>The class id of the system function provider.</summary>
    internal static readonly Guid SystemFunctionProvider = new("9a698bb0-0f21-11d3-8df1-00105a2799b5");

    /// <summary>The identity of the property that holds the display attribute of a range, <c>GUID_PROP_ATTRIBUTE</c>.</summary>
    internal static readonly Guid PropertyAttribute = new("34b45670-7526-11d2-a147-00105a2799b5");

    /// <summary>The compartment that holds the open status of the keyboard, <c>GUID_COMPARTMENT_KEYBOARD_OPENCLOSE</c>.</summary>
    internal static readonly Guid CompartmentOpenClose = new("58273aad-01bb-4164-95c6-755ba0b5162d");

    /// <summary>The compartment that holds the conversion mode of the keyboard, <c>GUID_COMPARTMENT_KEYBOARD_INPUTMODE_CONVERSION</c>.</summary>
    internal static readonly Guid CompartmentConversion = new("ccf05dd8-4a87-11d7-a6e2-00065b84435c");

    /// <summary>The compartment that holds the sentence mode of the keyboard, <c>GUID_COMPARTMENT_KEYBOARD_INPUTMODE_SENTENCE</c>.</summary>
    internal static readonly Guid CompartmentSentence = new("ccf05dd9-4a87-11d7-a6e2-00065b84435c");

    /// <summary>The class of the thread manager, <c>CLSID_TF_ThreadMgr</c>.</summary>
    internal static readonly Guid ClassThreadManager = new("529a9e6b-6587-4f23-ab9e-9c7d683e3c50");

    /// <summary>The class of the category manager, <c>CLSID_TF_CategoryMgr</c>.</summary>
    internal static readonly Guid ClassCategoryManager = new("a4b544a1-438d-4b41-9325-869523e2d6c7");

    /// <summary>The interface of the category manager, <c>IID_ITfCategoryMgr</c>.</summary>
    internal static readonly Guid CategoryManager = new("c3acefb5-f69d-4905-938f-fcadcf4be830");

    /// <summary>The class of the display attribute manager, <c>CLSID_TF_DisplayAttributeMgr</c>.</summary>
    internal static readonly Guid ClassDisplayManager = new("3ce74de4-53d3-4d74-8b83-431b3828ba53");

    /// <summary>The interface of the display attribute manager, <c>IID_ITfDisplayAttributeMgr</c>.</summary>
    internal static readonly Guid DisplayManager = new("8ded7393-5db1-475c-9e71-a39111b0ff67");
}
