// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Validates and prepares release data for SafeMessage.</summary>
    /// <param name="message">The message value.</param>
    /// <returns>The requested release value.</returns>
    private static string SafeMessage(string message)
    {
        foreach (var name in new[] { "CERTUM_USER_ID", "CERTUM_OTP_URI", CertificateFingerprint })
        {
            if (Environment.GetEnvironmentVariable(name) is { Length: > 0 } value)
            {
                message = message.Replace(value, "[redacted]", StringComparison.Ordinal);
            }
        }

        return message;
    }
}
