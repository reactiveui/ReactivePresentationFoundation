// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF typed window collection copy contract.</summary>
public sealed class WindowCollectionCopyToParityTests
{
    /// <summary>The number of typed copy parameters.</summary>
    private const int CopyParameterCount = 2;

    /// <summary>The typed overload has the WPF public shape and nullable-oblivious array parameter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypedCopyToHasWpfApiShape()
    {
        var method = typeof(WindowCollection).GetMethod(nameof(WindowCollection.CopyTo), [typeof(Window[]), typeof(int)]);
        var parameters = method!.GetParameters();
        var nullability = new NullabilityInfoContext().Create(parameters[0]);

        await Assert.That(method).IsNotNull();
        await Assert.That(method.IsPublic && !method.IsStatic).IsTrue();
        await Assert.That(method.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(parameters.Length).IsEqualTo(CopyParameterCount);
        await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(Window[]));
        await Assert.That(parameters[1].ParameterType).IsEqualTo(typeof(int));
        await Assert.That(nullability.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.ElementType!.ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Copies preserve ordering, destination offsets, and unrelated destination entries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypedCopyPreservesOrderAndDestinationEntries()
    {
        var first = new Window();
        var second = new Window();
        var sentinel = new Window();
        var (collection, oracle) = CreateCollection(first, second);
        Window[] actual = [sentinel, null!, null!, sentinel];
        Window[] expected = [sentinel, null!, null!, sentinel];
        collection.CopyTo(actual, 1);
        oracle.CopyTo(expected, 1);
        var empty = new WindowCollection();
        Window[] emptyDestination = [sentinel];
        empty.CopyTo(emptyDestination, emptyDestination.Length);

        await Assert.That(actual[0]).IsSameReferenceAs(sentinel);
        await Assert.That(actual[1]).IsSameReferenceAs(first);
        await Assert.That(actual[2]).IsSameReferenceAs(second);
        await Assert.That(actual[3]).IsSameReferenceAs(sentinel);
        await Assert.That(actual[0]).IsSameReferenceAs(expected[0]);
        await Assert.That(actual[1]).IsSameReferenceAs(expected[1]);
        await Assert.That(actual[2]).IsSameReferenceAs(expected[2]);
        await Assert.That(actual[3]).IsSameReferenceAs(expected[3]);
        await Assert.That(emptyDestination[0]).IsSameReferenceAs(sentinel);
    }

    /// <summary>Invalid destination and index failures follow the same runtime path as WPF's ArrayList.</summary>
    /// <param name="populated">Whether the collection contains a window.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InvalidArgumentsMatchArrayList(bool populated)
    {
        var windows = populated ? new[] { new Window() } : Array.Empty<Window>();
        var (collection, oracle) = CreateCollection(windows);
        var nullActual = Capture(() => collection.CopyTo(null!, 0));
        var nullExpected = Capture(() => oracle.CopyTo(null!, 0));
        var negativeActual = Capture(() => collection.CopyTo(new Window[1], -1));
        var negativeExpected = Capture(() => oracle.CopyTo(new Window[1], -1));
        var oversizedActual = Capture(() => collection.CopyTo(new Window[1], int.MaxValue));
        var oversizedExpected = Capture(() => oracle.CopyTo(new Window[1], int.MaxValue));
        var shortActual = Capture(() => collection.CopyTo([], 1));
        var shortExpected = Capture(() => oracle.CopyTo(Array.Empty<Window>(), 1));
        var exactShortActual = populated ? Capture(() => collection.CopyTo([], 0)) : null;
        var exactShortExpected = populated ? Capture(() => oracle.CopyTo(Array.Empty<Window>(), 0)) : null;

        await AssertFailureMatches(nullActual, nullExpected);
        await AssertFailureMatches(negativeActual, negativeExpected);
        await AssertFailureMatches(oversizedActual, oversizedExpected);
        await AssertFailureMatches(shortActual, shortExpected);
        if (!populated)
        {
            return;
        }

        await AssertFailureMatches(exactShortActual, exactShortExpected);
    }

    /// <summary>Covariant arrays copy compatible windows and retain WPF's partial-copy behavior on failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Correctness", "SST2434", Justification = "Array covariance is the behavior under test.")]
    public async Task CovariantDestinationMatchesArrayListAndPartialCopy()
    {
        var compatible = new SpecializedWindow();
        var incompatible = new Window();
        var (collection, oracle) = CreateCollection(compatible, incompatible);
        var actual = new SpecializedWindow[2];
        var expected = new SpecializedWindow[2];
        var actualFailure = Capture(() => collection.CopyTo(actual, 0));
        var expectedFailure = Capture(() => oracle.CopyTo(expected, 0));
        var compatibleCollection = CreateCollection(compatible).Collection;
        var compatibleDestination = new SpecializedWindow[1];
        compatibleCollection.CopyTo(compatibleDestination, 0);
        var empty = new WindowCollection();
        var emptyDestination = Array.Empty<SpecializedWindow>();
        empty.CopyTo(emptyDestination, 0);
        await AssertFailureMatches(actualFailure, expectedFailure);
        await Assert.That(expected[0]).IsSameReferenceAs(compatible);
        await Assert.That(actual[0]).IsSameReferenceAs(expected[0]);
        await Assert.That(actual[1]).IsSameReferenceAs(expected[1]);
        await Assert.That(compatibleDestination[0]).IsSameReferenceAs(compatible);
    }

    /// <summary>Creates matching collections without showing a native window.</summary>
    /// <param name="windows">The windows to register.</param>
    /// <returns>The RPF collection and WPF-source ArrayList reference.</returns>
    private static (WindowCollection Collection, ArrayList Oracle) CreateCollection(params Window[] windows)
    {
        var collection = new WindowCollection();
        var oracle = new ArrayList();
        var add = typeof(WindowCollection).GetMethod("Add", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The internal window registration method is missing.");
        foreach (var window in windows)
        {
            _ = add.Invoke(collection, [window]);
            _ = oracle.Add(window);
        }

        return (collection, oracle);
    }

    /// <summary>Captures a synchronous copy failure.</summary>
    /// <param name="action">The operation to attempt.</param>
    /// <returns>The exception, or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Compares both exception type and argument name with the ArrayList reference.</summary>
    /// <param name="actual">The RPF failure.</param>
    /// <param name="expected">The reference failure.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertFailureMatches(Exception? actual, Exception? expected)
    {
        await Assert.That(actual).IsNotNull();
        await Assert.That(expected).IsNotNull();
        await Assert.That(actual!.GetType()).IsEqualTo(expected!.GetType());
        await Assert.That((actual as ArgumentException)?.ParamName).IsEqualTo((expected as ArgumentException)?.ParamName);
    }

    /// <summary>Provides a derived array element type for covariance tests.</summary>
    private sealed class SpecializedWindow : Window;
}
