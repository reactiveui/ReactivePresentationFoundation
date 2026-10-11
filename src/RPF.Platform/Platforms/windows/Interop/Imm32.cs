// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Input method manager constants, with values from the Windows SDK 10.0.26100 headers.</summary>
internal static class Imm32
{
    /// <summary>The WM_IME_STARTCOMPOSITION constant.</summary>
    internal const uint WmImeStartComposition = 0x010D;

    /// <summary>The WM_IME_ENDCOMPOSITION constant.</summary>
    internal const uint WmImeEndComposition = 0x010E;

    /// <summary>The WM_IME_COMPOSITION constant.</summary>
    internal const uint WmImeComposition = 0x010F;

    /// <summary>The WM_IME_NOTIFY constant: the input method reports a change of its state to the window.</summary>
    internal const uint WmImeNotify = 0x0282;

    /// <summary>The IMN_SETCONVERSIONMODE constant: the conversion mode changed.</summary>
    internal const uint ImnSetConversionMode = 0x0006;

    /// <summary>The IMN_SETSENTENCEMODE constant: the sentence mode changed.</summary>
    internal const uint ImnSetSentenceMode = 0x0007;

    /// <summary>The IMN_SETOPENSTATUS constant: the open status changed.</summary>
    internal const uint ImnSetOpenStatus = 0x0008;

    /// <summary>The IME_CONFIG_GENERAL constant: the general configuration dialog of the input method.</summary>
    internal const uint ImeConfigGeneral = 1;

    /// <summary>The IME_CONFIG_REGISTERWORD constant: the word registration dialog of the input method.</summary>
    internal const uint ImeConfigRegisterWord = 2;

    /// <summary>The WM_IME_SETCONTEXT constant.</summary>
    internal const uint WmImeSetContext = 0x0281;

    /// <summary>The WM_IME_REQUEST constant: the input method asks the window for data, such as the string to reconvert.</summary>
    internal const uint WmImeRequest = 0x0288;

    /// <summary>The IMR_RECONVERTSTRING constant: the input method asks for the selected text to reconvert it.</summary>
    internal const uint ImrReconvertString = 0x0004;

    /// <summary>The IMR_CONFIRMRECONVERTSTRING constant: the input method asks whether the window accepts the changed range to reconvert.</summary>
    internal const uint ImrConfirmReconvertString = 0x0005;

    /// <summary>The IMR_DOCUMENTFEED constant: the input method asks for the text before the caret to predict from.</summary>
    internal const uint ImrDocumentFeed = 0x0007;

    /// <summary>The GCS_COMPSTR constant: the composition string.</summary>
    internal const uint GcsCompStr = 0x0008;

    /// <summary>The GCS_COMPATTR constant: the attribute of each character of the composition string.</summary>
    internal const uint GcsCompAttr = 0x0010;

    /// <summary>The GCS_CURSORPOS constant: the cursor position in the composition string.</summary>
    internal const uint GcsCursorPos = 0x0080;

    /// <summary>The GCS_RESULTSTR constant: the result string.</summary>
    internal const uint GcsResultStr = 0x0800;

    /// <summary>The ISC_SHOWUICOMPOSITIONWINDOW constant: the input method draws its own composition window.</summary>
    internal const uint IscShowUiCompositionWindow = 0x80000000;

    /// <summary>The IACE_DEFAULT constant: associates the default input context with a window.</summary>
    internal const uint IaceDefault = 0x0010;

    /// <summary>The NI_COMPOSITIONSTR constant: the action that changes the composition string.</summary>
    internal const uint NiCompositionStr = 0x0015;

    /// <summary>The CPS_CANCEL constant: discards the composition string without a result.</summary>
    internal const uint CpsCancel = 0x0004;

    /// <summary>The CFS_FORCE_POSITION constant: places the composition window exactly at the given point.</summary>
    internal const uint CfsForcePosition = 0x0020;

    /// <summary>The CFS_EXCLUDE constant: places the candidate window outside the given rectangle.</summary>
    internal const uint CfsExclude = 0x0080;

    /// <summary>The ATTR_INPUT constant: text that has been typed and not converted.</summary>
    internal const byte AttrInput = 0;

    /// <summary>The ATTR_TARGET_CONVERTED constant: converted text that the user is working on.</summary>
    internal const byte AttrTargetConverted = 1;

    /// <summary>The ATTR_CONVERTED constant: converted text.</summary>
    internal const byte AttrConverted = 2;

    /// <summary>The ATTR_TARGET_NOTCONVERTED constant: unconverted text that the user is working on.</summary>
    internal const byte AttrTargetNotConverted = 3;

    /// <summary>The ATTR_INPUT_ERROR constant: text that the input method cannot convert.</summary>
    internal const byte AttrInputError = 4;

    /// <summary>The ATTR_FIXEDCONVERTED constant: converted text that is fixed.</summary>
    internal const byte AttrFixedConverted = 5;
}
