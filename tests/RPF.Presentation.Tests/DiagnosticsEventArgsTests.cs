// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Windows.Diagnostics;

namespace RPF.Presentation.Tests;

/// <summary>Verifies binding failure and resource dictionary diagnostics data.</summary>
public sealed class DiagnosticsEventArgsTests
{
    /// <summary>The failure code used by the binding failure check.</summary>
    private const int FailureCode = 42;

    /// <summary>The failure message used by the binding failure check.</summary>
    private const string FailureMessage = "binding failed";

    /// <summary>The default binding failure data has no details.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultBindingFailureHasNoDetails()
    {
        var args = new BindingFailedEventArgs();
        await Assert.That(args.EventType).IsEqualTo(default(TraceEventType));
        await Assert.That(args.Code).IsEqualTo(0);
        await Assert.That(args.Message).IsNull();
        await Assert.That(args.Binding).IsNull();
        await Assert.That(args.Parameters).IsNull();
    }

    /// <summary>The binding failure constructor stores each detail unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BindingFailureConstructorStoresDetails()
    {
        object[] parameters = [FailureCode];
        var args = (BindingFailedEventArgs)Activator.CreateInstance(
            typeof(BindingFailedEventArgs),
            BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            [TraceEventType.Error, FailureCode, FailureMessage, null, parameters],
            null)!;
        await Assert.That(args.EventType).IsEqualTo(TraceEventType.Error);
        await Assert.That(args.Code).IsEqualTo(FailureCode);
        await Assert.That(args.Message).IsEqualTo(FailureMessage);
        await Assert.That(args.Binding).IsNull();
        await Assert.That(args.Parameters).IsSameReferenceAs(parameters);
    }

    /// <summary>The loaded and unloaded notifications expose the dictionary description they receive.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceDictionaryNotificationsExposeDescription()
    {
        var info = (ResourceDictionaryInfo)Activator.CreateInstance(
            typeof(ResourceDictionaryInfo),
            BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            [typeof(DiagnosticsEventArgsTests).Assembly, typeof(DiagnosticsEventArgsTests).Assembly, new ResourceDictionary(), null],
            null)!;
        var loaded = (ResourceDictionaryLoadedEventArgs)Activator.CreateInstance(
            typeof(ResourceDictionaryLoadedEventArgs),
            BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            [info],
            null)!;
        var unloaded = (ResourceDictionaryUnloadedEventArgs)Activator.CreateInstance(
            typeof(ResourceDictionaryUnloadedEventArgs),
            BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            [info],
            null)!;
        await Assert.That(loaded.ResourceDictionaryInfo).IsSameReferenceAs(info);
        await Assert.That(unloaded.ResourceDictionaryInfo).IsSameReferenceAs(info);
        await Assert.That(loaded).IsAssignableTo<EventArgs>();
        await Assert.That(unloaded).IsAssignableTo<EventArgs>();
    }
}
