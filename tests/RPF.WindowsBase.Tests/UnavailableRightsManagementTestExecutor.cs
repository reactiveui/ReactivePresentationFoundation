// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.RightsManagement;
using MS.Internal.Security.RightsManagement;
using TUnit.Core.Interfaces;

namespace RPF.WindowsBase.Tests;

/// <summary>Runs a test with an unavailable Rights Management client and restores the previous client afterward.</summary>
public sealed class UnavailableRightsManagementTestExecutor : ITestExecutor
{
    /// <inheritdoc/>
    public async ValueTask ExecuteTest(TestContext context, Func<ValueTask> action)
    {
        var previous = RightsManagementPlatform.ClientOverride;
        RightsManagementPlatform.ClientOverride = UnavailableRightsManagementClient.Instance;
        try
        {
            await action();
        }
        finally
        {
            RightsManagementPlatform.ClientOverride = previous;
        }
    }
}
