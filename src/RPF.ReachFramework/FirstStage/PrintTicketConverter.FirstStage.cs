// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Interop;

#nullable disable annotations

/// <content>The first-stage assembly builds before System.Printing, so it knows no printers and no defaults.</content>
public sealed partial class PrintTicketConverter
{
    /// <summary>Gets no defaults.</summary>
    /// <returns>Null.</returns>
    private static partial IPrintTicketDefaults CreateDefaults() => null;
}
