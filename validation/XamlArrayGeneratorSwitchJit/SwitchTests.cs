// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.XamlArrayGeneratorSwitchJit.Tests;

/// <summary>Checks the generated initializer's switch timing in an isolated process.</summary>
public sealed class SwitchTests
{
    /// <summary>A later switch change requires explicit registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LaterSwitchChangeNeedsExplicitRegistration()
    {
        const string switchName = "RPF.XamlArrayDynamicCodeFallbackEnabled";
        const int sample = 42;
        await Assert.That(XamlArrayRegistry.DynamicCodeFallbackEnabled).IsTrue();
        AppContext.SetSwitch(switchName, false);
        try
        {
            var extension = new ArrayExtension(typeof(LateItem));
            extension.AddChild(new LateItem(sample));
            await Assert.That(() => extension.ProvideValue(null!)).ThrowsExactly<InvalidOperationException>();
            XamlArrayRegistration<LateItem>.Register();
            var result = (LateItem[])extension.ProvideValue(null!);
            await Assert.That(result[0].Number).IsEqualTo(sample);
        }
        finally
        {
            AppContext.SetSwitch(switchName, true);
        }
    }
}
