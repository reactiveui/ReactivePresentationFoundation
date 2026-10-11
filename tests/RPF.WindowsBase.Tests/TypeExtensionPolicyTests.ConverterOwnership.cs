// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks real descriptor ownership independently from creating-thread stack lifetime.</summary>
public sealed partial class TypeExtensionPolicyTests
{
    /// <summary>Retained converter/descriptor objects do not root an unresolved extension or its name.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ConverterAndDescriptorDoNotRetainExtensionWhileCreatingThreadIsIdle()
    {
        var state = new ConverterLifetimeState();
        using var ready = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var worker = new Thread(() => ObserveConverterLifetime(state, ready, release)) { IsBackground = true };
        var joined = false;
        worker.Start();
        try
        {
            Require(ready.Wait(TimeSpan.FromSeconds(WorkerSeconds)), "The physical creating thread produced both graphs.");
            Require(state.Error is null && state.Released is not null && state.Held is not null, "Both lifetime graphs were constructed.");
            var released = state.Released!;
            var held = state.Held!;
            CollectConverterGraph(released);
            Require(worker.IsAlive && !released.Extension.IsAlive && !released.Name.IsAlive, "Retained converter and descriptor release the extension and its name on an idle creating thread.");
            Require(held.Extension.IsAlive && held.Name.IsAlive, "The deliberate held extension/name remain real positive roots.");
            held.Release();
            CollectConverterGraph(held);
            Require(!held.Extension.IsAlive && !held.Name.IsAlive, "Removing the explicit positive root releases the second graph too.");
            GC.KeepAlive(released.Converter);
            GC.KeepAlive(released.Descriptor);
            GC.KeepAlive(held.Converter);
            GC.KeepAlive(held.Descriptor);
        }
        finally
        {
            release.Set();
            joined = worker.Join(TimeSpan.FromSeconds(WorkerSeconds));
        }

        Require(joined && state.Error is null, "The worker exits without replacing an original failure.");
        return Task.CompletedTask;
    }

    /// <summary>Builds both graphs before waiting without retaining construction locals.</summary>
    /// <param name="state">The synchronized result.</param>
    /// <param name="ready">Signals completed construction.</param>
    /// <param name="release">Signals finite exit.</param>
    private static void ObserveConverterLifetime(ConverterLifetimeState state, ManualResetEventSlim ready, ManualResetEventSlim release)
    {
        try
        {
            state.Released = CreateConverterGraph(hold: false);
            state.Held = CreateConverterGraph(hold: true);
            ready.Set();
            Require(release.Wait(TimeSpan.FromSeconds(WorkerSeconds)), "The lifetime observer releases its creating thread.");
        }
        catch (Exception error)
        {
            state.Error = error;
            ready.Set();
        }
    }

    /// <summary>Creates an unresolved name and retains only the observed converter/descriptor plus an optional positive root.</summary>
    /// <param name="hold">Whether to keep the explicit positive root.</param>
    /// <returns>The observed ownership graph.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ConverterLifetimeGraph CreateConverterGraph(bool hold)
    {
        var name = new string('c', PayloadNameLength);
        var extension = new TypeExtension(name);
        var converter = PublicConverter();
        var descriptor = (InstanceDescriptor)converter.ConvertTo(null, CultureInfo.InvariantCulture, extension, typeof(InstanceDescriptor))!;
        return new(converter, descriptor, new WeakReference(extension), new WeakReference(name)) { Held = hold ? extension : null };
    }

    /// <summary>Observes both weak targets through the existing finite collection bound.</summary>
    /// <param name="graph">The retained descriptor graph.</param>
    private static void CollectConverterGraph(ConverterLifetimeGraph graph)
    {
        for (var attempt = 0; attempt < CollectionAttempts && (graph.Extension.IsAlive || graph.Name.IsAlive); attempt++)
        {
            CollectReleased();
        }
    }

    /// <summary>Contains synchronized worker observations.</summary>
    private sealed class ConverterLifetimeState
    {
        /// <summary>Gets or sets the released graph.</summary>
        public ConverterLifetimeGraph? Released { get; set; }

        /// <summary>Gets or sets the held positive graph.</summary>
        public ConverterLifetimeGraph? Held { get; set; }

        /// <summary>Gets or sets an actual worker error.</summary>
        public Exception? Error { get; set; }
    }

    /// <summary>Retains descriptor/converter evidence without accidentally retaining the observed extension.</summary>
    /// <param name="Converter">The held real converter.</param>
    /// <param name="Descriptor">The held real descriptor.</param>
    /// <param name="Extension">The weak extension.</param>
    /// <param name="Name">The weak noninterned name.</param>
    private sealed record ConverterLifetimeGraph(TypeConverter Converter, InstanceDescriptor Descriptor, WeakReference Extension, WeakReference Name)
    {
        /// <summary>Gets or sets the sole deliberate positive extension root.</summary>
        [SuppressMessage("Style", "SST1802", Justification = "Release clears this positive root after construction for the second lifetime observation.")]
        public TypeExtension? Held { get; set; }

        /// <summary>Removes the sole positive root during the real second collection observation.</summary>
        public void Release() => Held = null;
    }
}
