// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>The exact 40-byte scripting packet.</summary>
/// <param name="Version">The ABI version.</param>
/// <param name="Kind">The primitive kind.</param>
/// <param name="Request">The request identifier.</param>
/// <param name="Status">The evaluation status.</param>
/// <param name="Boolean">The Boolean payload.</param>
/// <param name="Number">The numeric payload.</param>
/// <param name="ByteLength">The text byte length.</param>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct NativeScriptResult(uint Version, uint Kind, ulong Request, int Status, uint Boolean, double Number, ulong ByteLength);
