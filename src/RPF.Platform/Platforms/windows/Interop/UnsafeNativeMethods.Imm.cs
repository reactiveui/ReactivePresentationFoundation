// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Declares the input method manager calls the window backend makes; signatures follow Microsoft Learn.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>Gets the input context of a window.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The input context, or zero when the window has none.</returns>
    [LibraryImport("imm32.dll", EntryPoint = "ImmGetContext")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint ImmGetContext(nint window);

    /// <summary>Releases an input context that <see cref="ImmGetContext"/> returned.</summary>
    /// <param name="window">The window.</param>
    /// <param name="context">The input context.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("imm32.dll", EntryPoint = "ImmReleaseContext")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int ImmReleaseContext(nint window, nint context);

    /// <summary>Reads a composition string, its attributes or its cursor position.</summary>
    /// <param name="context">The input context.</param>
    /// <param name="index">The GCS_ index of the information.</param>
    /// <param name="buffer">The buffer that receives the information, or null to ask for its size in bytes.</param>
    /// <param name="length">The size of the buffer in bytes.</param>
    /// <returns>The number of bytes, the cursor position, or a negative error.</returns>
    [LibraryImport("imm32.dll", EntryPoint = "ImmGetCompositionStringW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int ImmGetCompositionString(nint context, uint index, byte* buffer, uint length);

    /// <summary>Places the composition window.</summary>
    /// <param name="context">The input context.</param>
    /// <param name="form">The placement.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("imm32.dll", EntryPoint = "ImmSetCompositionWindow")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int ImmSetCompositionWindow(nint context, CompositionForm* form);

    /// <summary>Places a candidate window.</summary>
    /// <param name="context">The input context.</param>
    /// <param name="form">The placement.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("imm32.dll", EntryPoint = "ImmSetCandidateWindow")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int ImmSetCandidateWindow(nint context, CandidateForm* form);

    /// <summary>Associates an input context with a window, or removes the association.</summary>
    /// <param name="window">The window.</param>
    /// <param name="context">The input context, or zero to remove the association.</param>
    /// <param name="flags">The IACE_ flags.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("imm32.dll", EntryPoint = "ImmAssociateContextEx")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int ImmAssociateContextEx(nint window, nint context, uint flags);

    /// <summary>Tells the input method to change its composition.</summary>
    /// <param name="context">The input context.</param>
    /// <param name="action">The NI_ action.</param>
    /// <param name="index">The action index, such as CPS_CANCEL.</param>
    /// <param name="value">The action value.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("imm32.dll", EntryPoint = "ImmNotifyIME")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int ImmNotifyIME(nint context, uint action, uint index, uint value);

    /// <summary>Opens or closes the input method.</summary>
    /// <param name="context">The input context.</param>
    /// <param name="open">Nonzero to open the input method.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("imm32.dll", EntryPoint = "ImmSetOpenStatus")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int ImmSetOpenStatus(nint context, int open);

    /// <summary>Gets the conversion and sentence mode of the input method.</summary>
    /// <param name="context">The input context.</param>
    /// <param name="conversion">Receives the IME_CMODE_ bits.</param>
    /// <param name="sentence">Receives the IME_SMODE_ bits.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("imm32.dll", EntryPoint = "ImmGetConversionStatus")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int ImmGetConversionStatus(nint context, uint* conversion, uint* sentence);

    /// <summary>Sets the conversion and sentence mode of the input method.</summary>
    /// <param name="context">The input context.</param>
    /// <param name="conversion">The IME_CMODE_ bits.</param>
    /// <param name="sentence">The IME_SMODE_ bits.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("imm32.dll", EntryPoint = "ImmSetConversionStatus")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int ImmSetConversionStatus(nint context, uint conversion, uint sentence);

    /// <summary>Gets whether the input method is open.</summary>
    /// <param name="context">The input context.</param>
    /// <returns>Nonzero when the input method is open.</returns>
    [LibraryImport("imm32.dll", EntryPoint = "ImmGetOpenStatus")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int ImmGetOpenStatus(nint context);

    /// <summary>Tells whether a keyboard layout is an IMM32 input method editor.</summary>
    /// <param name="layout">The keyboard layout handle.</param>
    /// <returns>Nonzero when the layout is an IME.</returns>
    [LibraryImport("imm32.dll", EntryPoint = "ImmIsIME")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int ImmIsIme(nint layout);

    /// <summary>Shows the configuration dialog of an IMM32 input method editor.</summary>
    /// <param name="layout">The keyboard layout handle of the IME.</param>
    /// <param name="window">The owner window.</param>
    /// <param name="mode">The IME_CONFIG_ dialog.</param>
    /// <param name="data">A pointer to the <c>REGISTERWORDW</c> of the word registration dialog, or null.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("imm32.dll", EntryPoint = "ImmConfigureIMEW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int ImmConfigureIme(nint layout, nint window, uint mode, void* data);
}
