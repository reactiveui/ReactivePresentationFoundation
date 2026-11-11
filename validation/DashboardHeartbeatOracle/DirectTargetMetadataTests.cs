// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Windows.Media;
using System.Windows.Media.Animation;
using TUnit.Core.Executors;

namespace DashboardHeartbeatOracle;

/// <summary>Records the native explicit-target storage and clone contract.</summary>
[STAThreadExecutor]
public sealed class DirectTargetMetadataTests
{
    /// <summary>Native targets survive frozen copies while their storage is weak.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeExplicitTargetStorageAndFrozenClone()
    {
        var target = new Border();
        var animation = new DoubleAnimation();
        Storyboard.SetTarget(animation, target);
        var entries = animation.GetLocalValueEnumerator();
        var metadata = new List<string>();
        while (entries.MoveNext())
        {
            var entry = entries.Current;
            var publicField = typeof(Storyboard).GetField($"{entry.Property.Name}Property", BindingFlags.Public | BindingFlags.Static);
            metadata.Add($"{entry.Property.Name}: propertyType={entry.Property.PropertyType}; valueType={entry.Value?.GetType()}; isPublicField={publicField is not null}");
        }

        var frozen = (DoubleAnimation)animation.GetCurrentValueAsFrozen();
        var frozenTarget = Storyboard.GetTarget(frozen);
        Storyboard.SetTarget(animation, null);
        var clearedTarget = Storyboard.GetTarget(animation);
        await File.WriteAllLinesAsync(Path.Combine(Path.GetTempPath(), "rpf-native-storyboard-target-metadata.txt"), metadata);
        await Assert.That(ReferenceEquals(frozenTarget, target)).IsTrue();
        await Assert.That(clearedTarget).IsNull();
        GC.KeepAlive(target);
    }

    /// <summary>Records native copy and freeze semantics when the explicit target is mutable Freezable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeMutableFreezableTargetCopySemantics()
    {
        var target = new SolidColorBrush(Colors.Red);
        var animation = new DoubleAnimation();
        Storyboard.SetTarget(animation, target);
        var clone = animation.Clone();
        var currentClone = animation.CloneCurrentValue();
        var frozen = animation.GetAsFrozen();
        var currentFrozen = animation.GetCurrentValueAsFrozen();
        var copies = new Freezable[] { clone, currentClone, frozen, currentFrozen };
        var metadata = new List<string>();
        foreach (var copy in copies)
        {
            var copiedTarget = (SolidColorBrush)Storyboard.GetTarget(copy);
            metadata.Add($"copyFrozen={copy.IsFrozen}; sameTarget={ReferenceEquals(copiedTarget, target)}; targetFrozen={copiedTarget.IsFrozen}");
        }

        var originalFrozen = target.IsFrozen;
        await File.WriteAllLinesAsync(Path.Combine(Path.GetTempPath(), "rpf-native-storyboard-freezable-target.txt"), metadata);
        await Assert.That(originalFrozen).IsFalse();
    }
}
