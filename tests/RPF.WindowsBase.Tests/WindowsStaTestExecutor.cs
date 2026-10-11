// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using TUnit.Core.Interfaces;

namespace RPF.WindowsBase.Tests;

/// <summary>Runs Windows tests on an STA thread and keeps the default execution context on other platforms.</summary>
public sealed class WindowsStaTestExecutor : ITestExecutor
{
    /// <inheritdoc/>
    public ValueTask ExecuteTest(TestContext context, Func<ValueTask> action) =>
        OperatingSystem.IsWindows() ? new STAThreadExecutor().ExecuteTest(context, action) : action();
}
