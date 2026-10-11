// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises constructor metadata through actual reflection and component-model consumers.</summary>
public sealed class ConstructorArgumentAttributeTests
{
    /// <summary>The noninterned metadata payload length.</summary>
    private const int PayloadLength = 17;

    /// <summary>The example constructor value.</summary>
    private const int SampleMode = 37;

    /// <summary>The number of reads performed on a foreign thread.</summary>
    private const int GetterReads = 1_000;

    /// <summary>The bounded full-collection attempts.</summary>
    private const int CollectionAttempts = 8;

    /// <summary>The bounded foreign-thread join deadline.</summary>
    private const int JoinSeconds = 10;

    /// <summary>Metadata retains the exact supplied string, including the approved nullable edge cases.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task SuppliedNameRemainsUnmodified()
    {
        var supplied = new string('m', PayloadLength);
        await Assert.That(ReferenceEquals(new ConstructorArgumentAttribute(supplied).ArgumentName, supplied)).IsTrue()
            .Because("The supplied object is retained.");
        await Assert.That(new ConstructorArgumentAttribute(null).ArgumentName is null).IsTrue()
            .Because("The approved nullable policy preserves null.");
        await Assert.That(ReferenceEquals(new ConstructorArgumentAttribute(string.Empty).ArgumentName, string.Empty)).IsTrue()
            .Because("An empty argument name is not normalized.");
        await Assert.That(new ConstructorArgumentAttribute(" \t").ArgumentName == " \t").IsTrue()
            .Because("Whitespace is not normalized.");
    }

    /// <summary>A real constructor can be matched with a property using its reflected metadata.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task ReflectionConnectsPropertyAndConstructorParameter()
    {
        var property = typeof(ConstructionHost).GetProperty(nameof(ConstructionHost.Mode)) ?? throw new InvalidOperationException("Missing example property.");
        var metadata = property.GetCustomAttribute<ConstructorArgumentAttribute>() ?? throw new InvalidOperationException("Missing constructor argument metadata.");
        var constructor = typeof(ConstructionHost).GetConstructor([typeof(int)]) ?? throw new InvalidOperationException("Missing example constructor.");
        await Assert.That(constructor.GetParameters()[0].Name == metadata.ArgumentName).IsTrue()
            .Because("Metadata names the actual constructor parameter.");
        var original = new ConstructionHost(SampleMode);
        var recreated = (ConstructionHost)constructor.Invoke([property.GetValue(original)]);
        await Assert.That(recreated.Mode == original.Mode).IsTrue()
            .Because("A reflection consumer can use the metadata to recreate the example value.");
    }

    /// <summary>Component-model discovery resolves ordinary, inherited and explicitly replaced metadata.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task TypeDescriptorReadsInheritedAndReplacedProperties()
    {
        await Assert.That(DescriptorName(new BaseHost(SampleMode)) == "mode").IsTrue()
            .Because("The ordinary descriptor exposes the declared metadata.");
        await Assert.That(DescriptorName(new InheritedHost(SampleMode)) == "mode").IsTrue()
            .Because("An unchanged inherited property retains its own metadata.");
        await Assert.That(DescriptorName(new ReplacedHost(SampleMode)) == "replacement").IsTrue()
            .Because("A redecorated override supplies its own metadata.");
    }

    /// <summary>Static attribute reflection does not transfer metadata onto an undecorated override.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task AttributeInheritanceStopsAtUndecoratedOverride()
    {
        var target = new UndecoratedHost(SampleMode);
        var property = target.GetType().GetProperty(nameof(BaseHost.Mode)) ?? throw new InvalidOperationException("Missing override.");
        await Assert.That(property.GetValue(target) is SampleMode).IsTrue()
            .Because("The undecorated override still exposes its actual constructor value.");
        await Assert.That(Attribute.GetCustomAttribute(property, typeof(ConstructorArgumentAttribute), inherit: true) is null).IsTrue()
            .Because("Inherited=false is honored for an overriding declaration.");
        var replaced = typeof(ReplacedHost).GetProperty(nameof(BaseHost.Mode)) ?? throw new InvalidOperationException("Missing replacement override.");
        await Assert.That(
            Attribute.GetCustomAttribute(replaced, typeof(ConstructorArgumentAttribute), inherit: true) is ConstructorArgumentAttribute { ArgumentName: "replacement" })
            .IsTrue().Because("A local replacement remains available.");
    }

    /// <summary>One immutable metadata instance can be read on another physical thread.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task SharedMetadataHasNoDispatcherOwnership()
    {
        var name = new string('t', PayloadLength);
        var metadata = new ConstructorArgumentAttribute(name);
        var reads = new bool[GetterReads];
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                for (var index = 0; index < GetterReads; index++)
                {
                    reads[index] = ReferenceEquals(metadata.ArgumentName, name);
                }
            }
            catch (Exception error)
            {
                failure = error;
            }
        }) { IsBackground = true };
        thread.Start();
        await Assert.That(thread.Join(TimeSpan.FromSeconds(JoinSeconds))).IsTrue()
            .Because("The background reader must finish within the deadline.");
        await Assert.That(Array.TrueForAll(reads, static read => read)).IsTrue()
            .Because("A foreign thread reads the same immutable payload.");
        await Assert.That(failure is null).IsTrue().Because("Foreign reads must not require a dispatcher.");
    }

    /// <summary>No global metadata cache keeps otherwise unused instances or their names alive.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task MetadataAndPayloadCanBeCollected()
    {
        var references = ReleasedPair();
        var heldPayload = new string('h', PayloadLength);
        var heldMetadata = new ConstructorArgumentAttribute(heldPayload);
        var heldMetadataReference = new WeakReference(heldMetadata);
        var heldPayloadReference = new WeakReference(heldPayload);
        for (var attempt = 0; attempt < CollectionAttempts && (references.Metadata.IsAlive || references.Payload.IsAlive); attempt++)
        {
            CollectReleasedPair();
        }

        await Assert.That(!references.Metadata.IsAlive && !references.Payload.IsAlive).IsTrue()
            .Because("Neither released metadata nor its name is rooted by product state.");
        await Assert.That(heldMetadataReference.IsAlive && heldPayloadReference.IsAlive).IsTrue()
            .Because("Held metadata and its name remain visible as a positive control.");
        GC.KeepAlive(heldMetadata);
        GC.KeepAlive(heldPayload);
    }

    /// <summary>Obtains the name through a real property descriptor.</summary>
    /// <param name="instance">The described example instance.</param>
    /// <returns>The constructor argument name.</returns>
    private static string DescriptorName(object instance)
    {
        var property = TypeDescriptor.GetProperties(instance)[nameof(BaseHost.Mode)] ?? throw new InvalidOperationException("Missing descriptor.");
        return property.Attributes[typeof(ConstructorArgumentAttribute)] is ConstructorArgumentAttribute metadata
            ? metadata.ArgumentName
            : throw new InvalidOperationException("Missing descriptor metadata.");
    }

    /// <summary>Creates unreachable metadata without extending its lifetime through a caller local.</summary>
    /// <returns>Weak observations of the metadata and its payload.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Metadata, WeakReference Payload) ReleasedPair()
    {
        var payload = new string('r', PayloadLength);
        var metadata = new ConstructorArgumentAttribute(payload);
        return (new(metadata), new(payload));
    }

    /// <summary>Distinguishes released metadata from the deliberately retained positive control.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "Forced collection is required to distinguish released attributes and names from held positive controls in this lifetime test.")]
    private static void CollectReleasedPair()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Demonstrates meaningful reconstruction from a constructor argument.</summary>
    /// <param name="mode">The represented constructor value.</param>
    private sealed class ConstructionHost(int mode)
    {
        /// <summary>Gets the constructor value.</summary>
        [ConstructorArgument("mode")]
        public int Mode { get; } = mode;
    }

    /// <summary>Declares constructor argument metadata on a virtual property.</summary>
    /// <param name="mode">The represented constructor value.</param>
    private class BaseHost(int mode)
    {
        /// <summary>Gets the declared value.</summary>
        [ConstructorArgument("mode")]
        public virtual int Mode { get; } = mode;
    }

    /// <summary>Inherits the original property without creating a new declaration.</summary>
    /// <param name="mode">The represented constructor value.</param>
    private sealed class InheritedHost(int mode) : BaseHost(mode);

    /// <summary>Creates an overriding property without local metadata.</summary>
    /// <param name="mode">The represented constructor value.</param>
    private sealed class UndecoratedHost(int mode) : BaseHost(mode)
    {
        /// <summary>Gets the overriding value.</summary>
        public override int Mode { get; } = mode;
    }

    /// <summary>Replaces metadata on an overriding property.</summary>
    /// <param name="replacement">The replacement constructor value.</param>
    private sealed class ReplacedHost(int replacement) : BaseHost(replacement)
    {
        /// <summary>Gets the overriding value.</summary>
        [ConstructorArgument("replacement")]
        public override int Mode => base.Mode;
    }
}
