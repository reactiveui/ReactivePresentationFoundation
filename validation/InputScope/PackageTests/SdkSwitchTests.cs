// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Executes the packaged SDK's generated WPF view.</summary>
[NotInParallel]
public sealed class SdkSwitchTests
{
    /// <summary>The unchanged WPF code and markup retain scope semantics on Linux.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PackagedSdkViewExecutes()
    {
        var view = new InputScopeSdkSwitch.View();
        await Assert.That(view.Describe()).IsEqualTo("EmailSmtpAddress:Number:Digits:[0-9]+:123");
    }
}
