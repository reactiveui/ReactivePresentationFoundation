// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Declares owned native browsing-context navigation.</content>
internal static partial class NativeMethods
{
    /// <summary>Submits a correlated request to one browsing context in this view.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <param name="uri">The destination UTF-8 bytes.</param>
    /// <param name="uriLength">The destination byte count.</param>
    /// <param name="target">The target UTF-8 bytes.</param>
    /// <param name="targetLength">The target byte count.</param>
    /// <param name="headers">The additional header bytes.</param>
    /// <param name="headersLength">The header byte count.</param>
    /// <param name="body">The optional request body.</param>
    /// <param name="bodyLength">The body byte count.</param>
    /// <param name="bodyPresent">One for POST, including an empty body; zero for GET.</param>
    /// <param name="requestId">The nonzero host request identifier.</param>
    /// <returns>The native submission status.</returns>
    [LibraryImport("rpf_servo", EntryPoint = "rpf_servo_load_target_navigation")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static unsafe partial int LoadTargetNavigation(
        ulong handle,
        byte* uri,
        nuint uriLength,
        byte* target,
        nuint targetLength,
        byte* headers,
        nuint headersLength,
        byte* body,
        nuint bodyLength,
        uint bodyPresent,
        ulong requestId);
}
