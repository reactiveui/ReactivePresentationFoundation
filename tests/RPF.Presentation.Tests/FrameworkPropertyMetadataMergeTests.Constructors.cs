// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks ordinary callers of every canonical constructor without private representation assumptions.</summary>
public sealed partial class FrameworkPropertyMetadataMergeTests
{
    /// <summary>All eleven ordinary overloads preserve the supplied callback, default and framework options.</summary>
    /// <returns>The captured assertions.</returns>
    [Test]
    public async Task CanonicalConstructorsForwardDefaultsCallbacksAndOptions()
    {
        var value = new object();
        PropertyChangedCallback changed = static (_, _) => { };
        CoerceValueCallback coerce = static (_, proposed) => proposed;
        const FrameworkPropertyMetadataOptions Render = FrameworkPropertyMetadataOptions.AffectsRender;
        ConstructorCase[] cases =
        [
            new(new(), null, null, null, false, false, UpdateSourceTrigger.PropertyChanged),
            new(new(value), value, null, null, false, false, UpdateSourceTrigger.PropertyChanged),
            new(new(changed), null, changed, null, false, false, UpdateSourceTrigger.PropertyChanged),
            new(new(value, Render), value, null, null, true, false, UpdateSourceTrigger.PropertyChanged),
            new(new(value, changed), value, changed, null, false, false, UpdateSourceTrigger.PropertyChanged),
            new(new(changed, coerce), null, changed, coerce, false, false, UpdateSourceTrigger.PropertyChanged),
            new(new(value, Render, changed), value, changed, null, true, false, UpdateSourceTrigger.PropertyChanged),
            new(new(value, changed, coerce), value, changed, coerce, false, false, UpdateSourceTrigger.PropertyChanged),
            new(new(value, Render, changed, coerce), value, changed, coerce, true, false, UpdateSourceTrigger.PropertyChanged),
            new(new(value, Render, changed, coerce, true), value, changed, coerce, true, true, UpdateSourceTrigger.PropertyChanged),
            new(new(value, Render, changed, coerce, true, UpdateSourceTrigger.LostFocus), value, changed, coerce, true, true, UpdateSourceTrigger.LostFocus),
        ];
        var results = new List<bool>();
        for (var index = 0; index < cases.Length; index++)
        {
            var item = cases[index];
            _ = Register($"{nameof(CanonicalConstructorsForwardDefaultsCallbacksAndOptions)}{index}", item.Metadata);
            results.Add(ConstructorMatches(item));
        }

        foreach (var result in results)
        {
            await Assert.That(result).IsTrue();
        }
    }

    /// <summary>Compares observable forwarding after ordinary application resolves an omitted default.</summary>
    /// <param name="item">The constructor and its actual supplied arguments.</param>
    /// <returns>Whether the public metadata retained each supplied argument.</returns>
    private static bool ConstructorMatches(ConstructorCase item) =>
        ReferenceEquals(item.Metadata.DefaultValue, item.Default) && ReferenceEquals(item.Metadata.PropertyChangedCallback, item.Changed) &&
        ReferenceEquals(item.Metadata.CoerceValueCallback, item.Coerce) && item.Metadata.AffectsRender == item.Render &&
        item.Metadata.IsAnimationProhibited == item.Animation && item.Metadata.DefaultUpdateSourceTrigger == item.Trigger;

    /// <summary>Describes independent public constructor inputs and observable results.</summary>
    /// <param name="Metadata">The ordinary constructed metadata.</param>
    /// <param name="Default">The resolved expected default.</param>
    /// <param name="Changed">The supplied change callback.</param>
    /// <param name="Coerce">The supplied coercion callback.</param>
    /// <param name="Render">Whether render invalidation was requested.</param>
    /// <param name="Animation">Whether animation was prohibited.</param>
    /// <param name="Trigger">The explicit or existing default update timing.</param>
    private sealed record ConstructorCase(
        FrameworkPropertyMetadata Metadata,
        object? Default,
        PropertyChangedCallback? Changed,
        CoerceValueCallback? Coerce,
        bool Render,
        bool Animation,
        UpdateSourceTrigger Trigger);
}
