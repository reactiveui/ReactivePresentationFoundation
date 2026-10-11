// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Tmds.DBus.Protocol;

namespace RPF.Linux.AtSpi;

/// <summary>Answers a method call on one AT-SPI interface.</summary>
/// <param name="call">The request.</param>
/// <param name="member">The method name as UTF-8.</param>
/// <param name="reader">The arguments.</param>
internal delegate void AtSpiMethodHandler(in AtSpiCall call, ReadOnlySpan<byte> member, ref Reader reader);
