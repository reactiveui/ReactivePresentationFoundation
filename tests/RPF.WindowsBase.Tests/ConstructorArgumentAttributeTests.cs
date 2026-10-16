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
    public Task SuppliedNameRemainsUnmodified()
    {
        var supplied = new string('m', PayloadLength);
        Require(ReferenceEquals(new ConstructorArgumentAttribute(supplied).ArgumentName, supplied), "The supplied object is retained.");
        Require(new ConstructorArgumentAttribute(null).ArgumentName is null, "The approved nullable policy preserves null.");
        Require(ReferenceEquals(new ConstructorArgumentAttribute(string.Empty).ArgumentName, string.Empty), "An empty argument name is not normalized.");
        Require(new ConstructorArgumentAttribute(" \t").ArgumentName == " \t", "Whitespace is not normalized.");
        return Task.CompletedTask;
    }

    /// <summary>A real constructor can be matched with a property using its reflected metadata.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ReflectionConnectsPropertyAndConstructorParameter()
    {
        var property = typeof(ConstructionHost).GetProperty(nameof(ConstructionHost.Mode)) ?? throw new InvalidOperationException("Missing example property.");
        var metadata = property.GetCustomAttribute<ConstructorArgumentAttribute>() ?? throw new InvalidOperationException("Missing constructor argument metadata.");
        var constructor = typeof(ConstructionHost).GetConstructor([typeof(int)]) ?? throw new InvalidOperationException("Missing example constructor.");
        Require(constructor.GetParameters()[0].Name == metadata.ArgumentName, "Metadata names the actual constructor parameter.");
        var original = new ConstructionHost(SampleMode);
        var recreated = (ConstructionHost)constructor.Invoke([property.GetValue(original)]);
        Require(recreated.Mode == original.Mode, "A reflection consumer can use the metadata to recreate the example value.");
        return Task.CompletedTask;
    }

    /// <summary>Component-model discovery resolves ordinary, inherited and explicitly replaced metadata.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task TypeDescriptorReadsInheritedAndReplacedProperties()
    {
        Require(DescriptorName(new BaseHost(SampleMode)) == "mode", "The ordinary descriptor exposes the declared metadata.");
        Require(DescriptorName(new InheritedHost(SampleMode)) == "mode", "An unchanged inherited property retains its own metadata.");
        Require(DescriptorName(new ReplacedHost(SampleMode)) == "replacement", "A redecorated override supplies its own metadata.");
        return Task.CompletedTask;
    }

    /// <summary>Static attribute reflection does not transfer metadata onto an undecorated override.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task AttributeInheritanceStopsAtUndecoratedOverride()
    {
        var target = new UndecoratedHost(SampleMode);
        var property = target.GetType().GetProperty(nameof(BaseHost.Mode)) ?? throw new InvalidOperationException("Missing override.");
        Require(property.GetValue(target) is SampleMode, "The undecorated override still exposes its actual constructor value.");
        Require(Attribute.GetCustomAttribute(property, typeof(ConstructorArgumentAttribute), inherit: true) is null, "Inherited=false is honored for an overriding declaration.");
        var replaced = typeof(ReplacedHost).GetProperty(nameof(BaseHost.Mode)) ?? throw new InvalidOperationException("Missing replacement override.");
        Require(
            Attribute.GetCustomAttribute(replaced, typeof(ConstructorArgumentAttribute), inherit: true) is ConstructorArgumentAttribute { ArgumentName: "replacement" },
            "A local replacement remains available.");
        return Task.CompletedTask;
    }

    /// <summary>One immutable metadata instance can be read on another physical thread.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task SharedMetadataHasNoDispatcherOwnership()
    {
        var name = new string('t', PayloadLength);
        var metadata = new ConstructorArgumentAttribute(name);
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                for (var index = 0; index < GetterReads; index++)
                {
                    Require(ReferenceEquals(metadata.ArgumentName, name), "A foreign thread reads the same immutable payload.");
                }
            }
            catch (Exception error)
            {
                failure = error;
            }
        }) { IsBackground = true };
        thread.Start();
        Require(thread.Join(TimeSpan.FromSeconds(JoinSeconds)), "The background reader must finish within the deadline.");
        Require(failure is null, "Foreign reads must not require a dispatcher.");
        return Task.CompletedTask;
    }

    /// <summary>No global metadata cache keeps otherwise unused instances or their names alive.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task MetadataAndPayloadCanBeCollected()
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

        Require(!references.Metadata.IsAlive && !references.Payload.IsAlive, "Neither released metadata nor its name is rooted by product state.");
        Require(heldMetadataReference.IsAlive && heldPayloadReference.IsAlive, "Held metadata and its name remain visible as a positive control.");
        GC.KeepAlive(heldMetadata);
        GC.KeepAlive(heldPayload);
        return Task.CompletedTask;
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

    /// <summary>Asserts a behavioral invariant.</summary>
    /// <param name="condition">Whether the invariant holds.</param>
    /// <param name="message">The failure message.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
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
        [SuppressMessage(
            "Style",
            "SST1181",
            Justification = "This distinct undecorated override verifies Inherited=false; inheriting the original property tests a different declaration.")]
        public override int Mode => base.Mode;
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
