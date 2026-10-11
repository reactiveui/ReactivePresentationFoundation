// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Tmds.DBus.Protocol;

namespace RPF.Linux.AtSpi.Interfaces;

/// <summary>Answers the methods of <c>org.a11y.atspi.Application</c>, which only the root node has.</summary>
internal static class ApplicationMethods
{
    /// <summary>Answers a method.</summary>
    /// <param name="call">The request.</param>
    /// <param name="member">The method name as UTF-8.</param>
    /// <param name="reader">The arguments.</param>
    internal static void Handle(in AtSpiCall call, ReadOnlySpan<byte> member, ref Reader reader)
    {
        if (member.SequenceEqual("GetLocale"u8) || member.SequenceEqual("GetApplicationBusAddress"u8))
        {
            call.ReplyString(string.Empty);
        }
        else
        {
            call.ReplyUnknownMethod();
        }
    }
}
