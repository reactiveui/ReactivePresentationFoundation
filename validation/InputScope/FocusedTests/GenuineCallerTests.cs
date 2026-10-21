// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if NET10_0
namespace RPF.Presentation.Tests;

/// <summary>Executes an unmodified official-reference-compiled caller against the Linux implementation.</summary>
public sealed class GenuineCallerTests
{
    /// <summary>Calls bind to canonical portable owners without recompiling the caller against RPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OfficialWpfCallerExecutesOnLinux()
    {
        await Assert.That(InputScopeCompatibility.Caller.Run()).IsEqualTo("EmailSmtpAddress:address");
    }
}
#endif
