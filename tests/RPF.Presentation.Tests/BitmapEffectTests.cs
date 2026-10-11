// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the retired bitmap effects: their defaults, settable values, clone behaviour, and the bitmap effect collection and group.</summary>
[NotInParallel]
public sealed class BitmapEffectTests
{
    /// <summary>The blur radius set by the checks.</summary>
    private const double ChangedRadius = 9;

    /// <summary>The default blur radius.</summary>
    private const double DefaultRadius = 5;

    /// <summary>The default shadow direction, in degrees.</summary>
    private const double DefaultDirection = 315;

    /// <summary>The number of effects the collection checks add.</summary>
    private const int EffectCount = 2;

    /// <summary>A blur bitmap effect has its defaults, accepts a new radius, and keeps it when cloned.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlurBitmapEffectHasDefaultsAndKeepsItsRadiusWhenCloned()
    {
        var effect = new BlurBitmapEffect();
        await Assert.That(effect.Radius).IsEqualTo(DefaultRadius);
        await Assert.That(effect.KernelType).IsEqualTo(KernelType.Gaussian);

        effect.Radius = ChangedRadius;
        await Assert.That(effect.Clone().Radius).IsEqualTo(ChangedRadius);
    }

    /// <summary>A drop shadow bitmap effect has its defaults and accepts a new colour.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DropShadowBitmapEffectHasDefaults()
    {
        var effect = new DropShadowBitmapEffect();
        await Assert.That(effect.Color).IsEqualTo(Colors.Black);
        await Assert.That(effect.Direction).IsEqualTo(DefaultDirection);

        effect.Color = Colors.Red;
        await Assert.That(effect.Clone().Color).IsEqualTo(Colors.Red);
    }

    /// <summary>An outer glow bitmap effect has its defaults.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OuterGlowBitmapEffectHasDefaults()
    {
        var effect = new OuterGlowBitmapEffect();
        await Assert.That(effect.GlowColor).IsEqualTo(Colors.Red);
        await Assert.That(effect.GlowSize).IsEqualTo(DefaultRadius);
    }

    /// <summary>A bevel and an emboss bitmap effect have their defaults.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BevelAndEmbossBitmapEffectsHaveDefaults()
    {
        var bevel = new BevelBitmapEffect();
        await Assert.That(bevel.EdgeProfile).IsEqualTo(EdgeProfile.Linear);
        await Assert.That(bevel.LightAngle).IsEqualTo(DefaultDirection);

        var emboss = new EmbossBitmapEffect();
        await Assert.That(emboss.LightAngle).IsEqualTo(DefaultDirection);
    }

    /// <summary>A new group holds an empty set of children, and the children it is given are the ones it keeps.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GroupHoldsItsChildren()
    {
        var group = new BitmapEffectGroup();
        await Assert.That(group.Children).IsNotNull();
        await Assert.That(group.Children.Count).IsEqualTo(0);

        var children = new BitmapEffectCollection();
        group.Children = children;
        await Assert.That(group.Children).IsSameReferenceAs(children);
    }

    /// <summary>A collection holds the effects added to it, and inserting and removing keep its order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionKeepsItsEffectsInOrder()
    {
        var first = new BlurBitmapEffect();
        var second = new BevelBitmapEffect();
        var collection = new BitmapEffectCollection { first };
        collection.Insert(0, second);
        await Assert.That(collection.Count).IsEqualTo(EffectCount);
        await Assert.That(collection[0]).IsSameReferenceAs(second);
        await Assert.That(collection.IndexOf(first)).IsEqualTo(1);

        _ = collection.Remove(second);
        await Assert.That(collection.Count).IsEqualTo(1);
        await Assert.That(collection[0]).IsSameReferenceAs(first);
    }

    /// <summary>A collection rejects a null effect, and its clone holds the same effects.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionRejectsNullAndClonesItsEffects()
    {
        var collection = new BitmapEffectCollection { new BlurBitmapEffect() };
        await Assert.That(() => collection.Add(null!)).Throws<ArgumentNullException>();

        var clone = collection.Clone();
        await Assert.That(clone.Count).IsEqualTo(1);
        await Assert.That(clone.Count).IsEqualTo(collection.Count);
    }

    /// <summary>The enumerator visits every effect in the collection in order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratorVisitsEveryEffect()
    {
        var first = new BlurBitmapEffect();
        var second = new EmbossBitmapEffect();
        var collection = new BitmapEffectCollection([first, second]);
        var enumerator = collection.GetEnumerator();
        var visited = new List<BitmapEffect>();
        while (enumerator.MoveNext())
        {
            visited.Add(enumerator.Current);
        }

        await Assert.That(visited.Count).IsEqualTo(EffectCount);
        await Assert.That(visited[0]).IsSameReferenceAs(first);
        await Assert.That(visited[1]).IsSameReferenceAs(second);
    }
}
