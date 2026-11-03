// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Optionally applies a borrowed Win32 owner handle to a window host.</summary>
/// <remarks>This additive RPF host capability does not transfer ownership of the supplied HWND.</remarks>
public interface IWin32WindowOwnerHost
{
    /// <summary>Sets the native owner, or clears it when the handle is zero.</summary>
    /// <param name="owner">The borrowed owner HWND.</param>
    void SetOwner(IntPtr owner);
}
