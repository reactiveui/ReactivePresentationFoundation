// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks the genuine internal compatibility rule used by subsequent stylus metadata contracts.</summary>
public sealed partial class StylusPointPropertyInfoTests
{
    /// <summary>Compatibility considers both identity and button status but ignores every metric.</summary>
    /// <returns>A task representing the asynchronous assertion checks.</returns>
    [Test]
    public async Task CompatibilityComparesIdentityAndButtonClassification()
    {
        var id = Guid.Parse("01234567-89ab-cdef-0123-456789abcdef");
        var first = new StylusPointPropertyInfo(new StylusPointProperty(id, false), -1, 1, StylusPointPropertyUnit.Inches, 0);
        var same = new StylusPointPropertyInfo(new StylusPointProperty(id, false), int.MinValue, int.MaxValue, StylusPointPropertyUnit.Grams, float.NaN);
        var button = new StylusPointPropertyInfo(new StylusPointProperty(id, true));
        var different = new StylusPointPropertyInfo(new StylusPointProperty(Guid.Empty, false));
        await Assert.That(Compatible(first, first)).IsTrue();
        Check(Compatible(first, same) && Compatible(same, first), "Metrics ignored symmetrically");
        Check(!Compatible(first, button) && !Compatible(button, first), "Same identity with different button flag");
        Check(!Compatible(first, different) && !Compatible(different, first), "Different identities");
        Check(Compatible(new(StylusPointProperties.TipButton), new(StylusPointProperties.TipButton)), "Known button");
        Check(!Compatible(new(StylusPointProperties.TipButton), new(StylusPointProperties.BarrelButton)), "Different known buttons");
    }

    /// <summary>Each null position preserves the shared canonical exception parameter.</summary>
    /// <returns>A task representing the asynchronous assertion checks.</returns>
    [Test]
    public async Task CompatibilityRejectsEitherNullArgument()
    {
        var info = new StylusPointPropertyInfo(StylusPointProperties.NormalPressure);
        foreach (var pair in new (StylusPointPropertyInfo? First, StylusPointPropertyInfo? Second)[]
        {
            (null, info),
            (info, null),
            (null, null),
        })
        {
            var wrapper = Capture<TargetInvocationException>(() => _ = Compatible(pair.First!, pair.Second!));
            await Assert.That(wrapper.InnerException?.GetType()).IsEqualTo(typeof(ArgumentNullException));
            Check(((ArgumentNullException)wrapper.InnerException!).ParamName == "stylusPointPropertyInfo", "Shared internal null parameter");
        }
    }

    /// <summary>Invokes the genuine internal compatibility operation.</summary>
    /// <param name="first">The first property metadata.</param>
    /// <param name="second">The second property metadata.</param>
    /// <returns>Whether the metadata is compatible.</returns>
    private static bool Compatible(StylusPointPropertyInfo first, StylusPointPropertyInfo second) =>
        (bool)typeof(StylusPointPropertyInfo).GetMethod("AreCompatible", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [first, second])!;
}
