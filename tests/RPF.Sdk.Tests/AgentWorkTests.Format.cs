// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Nodes;
using RPF.BuildTools;

namespace RPF.Sdk.Tests;

/// <summary>Checks that published queue documents use one line-ending convention on every host.</summary>
public sealed partial class AgentWorkTests
{
    /// <summary>Formatted queue documents contain line feeds only, so Windows and Linux publish identical bytes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FormattedQueueUsesLineFeedsOnly()
    {
        var document = new JsonObject
        {
            ["version"] = 1,
            ["items"] = new JsonArray(new JsonObject { ["id"] = "task", ["status"] = "ready" }),
        };

        var text = AgentWork.Format(document);

        await Assert.That(text.Contains('\r')).IsFalse();
        await Assert.That(text.Contains('\n')).IsTrue();
    }
}
