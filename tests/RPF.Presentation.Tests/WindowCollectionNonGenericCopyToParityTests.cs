// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Checks WindowCollection's non-generic copy against the WPF ArrayList backing.</summary>
public sealed class WindowCollectionNonGenericCopyToParityTests
{
    /// <summary>The size of the ordinary destination arrays.</summary>
    private const int DestinationSize = 4;

    /// <summary>The extent of each dimension of an invalid rank-two array.</summary>
    private const int MatrixExtent = 2;

    /// <summary>The nonzero lower bound used for one-dimensional destinations.</summary>
    private const int LowerBound = 3;

    /// <summary>The length of the nonzero-lower-bound destination.</summary>
    private const int ShiftedLength = 3;

    /// <summary>The runtime destination array parameter name.</summary>
    private const string DestinationArrayParameter = "destinationArray";

    /// <summary>The runtime destination index parameter name.</summary>
    private const string DestinationIndexParameter = "destinationIndex";

    /// <summary>Null, rank, index and capacity errors retain ArrayList's type, parameter and validation order.</summary>
    /// <param name="throughInterface">Whether to invoke the ICollection path.</param>
    /// <param name="populated">Whether the collection contains a window.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task InvalidArrayArgumentsMatchArrayList(bool throughInterface, bool populated)
    {
        var (collection, oracle) = populated ? CreateCollection(new Window()) : CreateCollection();
        var nullDestination = Failures(collection, oracle, null, null, -1, throughInterface);
        var rankBeforeNegative = Failures(
            collection,
            oracle,
            Array.CreateInstance(typeof(object), MatrixExtent, MatrixExtent),
            Array.CreateInstance(typeof(object), MatrixExtent, MatrixExtent),
            -1,
            throughInterface);
        var rankBeforeHuge = Failures(
            collection,
            oracle,
            Array.CreateInstance(typeof(object), MatrixExtent, MatrixExtent),
            Array.CreateInstance(typeof(object), MatrixExtent, MatrixExtent),
            int.MaxValue,
            throughInterface);
        var negative = Failures(collection, oracle, new object[DestinationSize], new object[DestinationSize], -1, throughInterface);
        var huge = Failures(collection, oracle, new object[DestinationSize], new object[DestinationSize], int.MaxValue, throughInterface);
        var negativeBeforeType = Failures(collection, oracle, new int[DestinationSize], new int[DestinationSize], -1, throughInterface);
        var hugeBeforeType = Failures(collection, oracle, new int[DestinationSize], new int[DestinationSize], int.MaxValue, throughInterface);
        var beyondEnd = Failures(collection, oracle, new object[DestinationSize], new object[DestinationSize], DestinationSize + 1, throughInterface);
        var shortDestination = populated ? Failures(collection, oracle, Array.Empty<object>(), Array.Empty<object>(), 0, throughInterface) : default;

        await AssertFailure(nullDestination, typeof(ArgumentNullException), DestinationArrayParameter);
        await AssertFailure(rankBeforeNegative, typeof(ArgumentException), "array");
        await AssertFailure(rankBeforeHuge, typeof(ArgumentException), "array");
        await AssertFailure(negative, typeof(ArgumentOutOfRangeException), DestinationIndexParameter);
        await AssertFailure(huge, typeof(ArgumentException), DestinationArrayParameter);
        await AssertFailure(negativeBeforeType, typeof(ArgumentOutOfRangeException), DestinationIndexParameter);
        await AssertFailure(hugeBeforeType, typeof(ArgumentException), DestinationArrayParameter);
        await AssertFailure(beyondEnd, typeof(ArgumentException), DestinationArrayParameter);
        if (!populated)
        {
            return;
        }

        await AssertFailure(shortDestination, typeof(ArgumentException), DestinationArrayParameter);
    }

    /// <summary>A valid shifted lower bound is honored and invalid indices match ArrayList.</summary>
    /// <param name="throughInterface">Whether to invoke the ICollection path.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NonzeroLowerBoundUsesActualArrayIndices(bool throughInterface)
    {
        var first = new Window();
        var second = new Window();
        var (collection, oracle) = CreateCollection(first, second);
        var actual = Array.CreateInstance(typeof(object), [ShiftedLength], [LowerBound]);
        var expected = Array.CreateInstance(typeof(object), [ShiftedLength], [LowerBound]);
        Copy(collection, actual, LowerBound, throughInterface);
        oracle.CopyTo(expected, LowerBound);
        var firstActual = actual.GetValue(LowerBound);
        var secondActual = actual.GetValue(LowerBound + 1);
        var firstExpected = expected.GetValue(LowerBound);
        var secondExpected = expected.GetValue(LowerBound + 1);
        var below = Failures(
            collection,
            oracle,
            Array.CreateInstance(typeof(object), [ShiftedLength], [LowerBound]),
            Array.CreateInstance(typeof(object), [ShiftedLength], [LowerBound]),
            0,
            throughInterface);
        var beyond = Failures(
            collection,
            oracle,
            Array.CreateInstance(typeof(object), [ShiftedLength], [LowerBound]),
            Array.CreateInstance(typeof(object), [ShiftedLength], [LowerBound]),
            LowerBound + ShiftedLength,
            throughInterface);

        await Assert.That(firstActual).IsSameReferenceAs(first);
        await Assert.That(secondActual).IsSameReferenceAs(second);
        await Assert.That(firstActual).IsSameReferenceAs(firstExpected);
        await Assert.That(secondActual).IsSameReferenceAs(secondExpected);
        await AssertFailure(below, typeof(ArgumentOutOfRangeException), DestinationIndexParameter);
        await AssertFailure(beyond, typeof(ArgumentException), DestinationArrayParameter);
    }

    /// <summary>Incompatible destination types and zero-length empty copies follow the runtime reference path.</summary>
    /// <param name="throughInterface">Whether to invoke the ICollection path.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task IncompatibleArraysAndEmptyCopyMatchArrayList(bool throughInterface)
    {
        var (collection, oracle) = CreateCollection(new Window());
        var valueType = Failures(collection, oracle, new int[DestinationSize], new int[DestinationSize], 0, throughInterface);
        var referenceType = Failures(collection, oracle, new string[DestinationSize], new string[DestinationSize], 0, throughInterface);
        var (empty, emptyOracle) = CreateCollection();
        var actualEmpty = Capture(() => Copy(empty, Array.Empty<int>(), 0, throughInterface));
        var expectedEmpty = Capture(() => emptyOracle.CopyTo(Array.Empty<int>(), 0));
        var actualAtEnd = Capture(() => Copy(empty, new object[DestinationSize], DestinationSize, throughInterface));
        var expectedAtEnd = Capture(() => emptyOracle.CopyTo(new object[DestinationSize], DestinationSize));

        await AssertFailure(valueType, typeof(InvalidCastException), null);
        await AssertFailure(referenceType, typeof(InvalidCastException), null);
        await Assert.That(expectedEmpty).IsNull();
        await Assert.That(actualEmpty).IsNull();
        await Assert.That(expectedAtEnd).IsNull();
        await Assert.That(actualAtEnd).IsNull();
    }

    /// <summary>Covariant destinations retain compatible entries copied before an incompatible window.</summary>
    /// <param name="throughInterface">Whether to invoke the ICollection path.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CovariantArrayPreservesPartialCopy(bool throughInterface)
    {
        var compatible = new SpecializedWindow();
        var incompatible = new Window();
        var (collection, oracle) = CreateCollection(compatible, incompatible);
        Array actual = new SpecializedWindow[ShiftedLength];
        Array expected = new SpecializedWindow[ShiftedLength];
        var failures = Failures(collection, oracle, actual, expected, 1, throughInterface);
        var actualFirst = actual.GetValue(1);
        var actualSecond = actual.GetValue(MatrixExtent);
        var expectedFirst = expected.GetValue(1);
        var expectedSecond = expected.GetValue(MatrixExtent);
        var (allCompatible, compatibleOracle) = CreateCollection(compatible);
        Array successful = new SpecializedWindow[1];
        Array successfulOracle = new SpecializedWindow[1];
        Copy(allCompatible, successful, 0, throughInterface);
        compatibleOracle.CopyTo(successfulOracle, 0);
        var compatibleActual = successful.GetValue(0);
        var compatibleExpected = successfulOracle.GetValue(0);

        await AssertFailure(failures, typeof(InvalidCastException), null);
        await Assert.That(actualFirst).IsSameReferenceAs(compatible);
        await Assert.That(actualFirst).IsSameReferenceAs(expectedFirst);
        await Assert.That(actualSecond).IsNull();
        await Assert.That(actualSecond).IsSameReferenceAs(expectedSecond);
        await Assert.That(compatibleActual).IsSameReferenceAs(compatibleExpected);
        await Assert.That(compatibleActual).IsSameReferenceAs(compatible);
    }

    /// <summary>Registration mutations preserve enumeration invalidation and stable snapshot behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AddRemoveAndDuplicatePreserveSnapshotsAndEnumeratorInvalidation()
    {
        var first = new Window();
        var second = new Window();
        var missing = new Window();
        var (collection, oracle) = CreateCollection(first);
        var snapshotBefore = Snapshot(collection);
        var enumerator = collection.GetEnumerator();
        var oracleEnumerator = oracle.GetEnumerator();
        var firstMove = enumerator.MoveNext();
        var oracleFirstMove = oracleEnumerator.MoveNext();
        var firstCurrent = enumerator.Current;
        Mutate(collection, "Add", first);
        var duplicateSnapshot = Snapshot(collection);
        Mutate(collection, "Add", second);
        _ = oracle.Add(second);
        var addSnapshot = Snapshot(collection);
        var invalidated = Capture(() => _ = enumerator.MoveNext());
        var oracleInvalidated = Capture(() => _ = oracleEnumerator.MoveNext());
        Mutate(collection, "Remove", missing);
        var unchangedSnapshot = Snapshot(collection);
        Mutate(collection, "Remove", first);
        var removedSnapshot = Snapshot(collection);
        var count = collection.Count;
        var survivor = collection[0];

        await Assert.That(firstMove).IsTrue();
        await Assert.That(oracleFirstMove).IsTrue();
        await Assert.That(firstCurrent).IsSameReferenceAs(first);
        await Assert.That(duplicateSnapshot).IsSameReferenceAs(snapshotBefore);
        await Assert.That(addSnapshot).IsNotSameReferenceAs(snapshotBefore);
        await Assert.That(snapshotBefore.Length).IsEqualTo(1);
        await Assert.That(snapshotBefore[0]).IsSameReferenceAs(first);
        await Assert.That(addSnapshot.Length).IsEqualTo(MatrixExtent);
        await Assert.That(addSnapshot[0]).IsSameReferenceAs(first);
        await Assert.That(addSnapshot[1]).IsSameReferenceAs(second);
        await AssertFailure((invalidated, oracleInvalidated), typeof(InvalidOperationException), null);
        await Assert.That(unchangedSnapshot).IsSameReferenceAs(addSnapshot);
        await Assert.That(removedSnapshot).IsNotSameReferenceAs(addSnapshot);
        await Assert.That(removedSnapshot.Length).IsEqualTo(1);
        await Assert.That(removedSnapshot[0]).IsSameReferenceAs(second);
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(survivor).IsSameReferenceAs(second);
    }

    /// <summary>Creates matching populated collections without displaying native windows.</summary>
    /// <param name="windows">The windows to register.</param>
    /// <returns>The collection and ArrayList oracle.</returns>
    private static (WindowCollection Collection, ArrayList Oracle) CreateCollection(params Window[] windows)
    {
        var collection = new WindowCollection();
        ArrayList oracle = new();
        foreach (var window in windows)
        {
            Mutate(collection, "Add", window);
            _ = oracle.Add(window);
        }

        return (collection, oracle);
    }

    /// <summary>Calls a private collection mutation.</summary>
    /// <param name="collection">The collection.</param>
    /// <param name="methodName">The mutation method name.</param>
    /// <param name="window">The affected window.</param>
    private static void Mutate(WindowCollection collection, string methodName, Window window)
    {
        var method = typeof(WindowCollection).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The internal window mutation method is missing.");
        _ = method.Invoke(collection, [window]);
    }

    /// <summary>Returns the stable internal snapshot without enumerating live state.</summary>
    /// <param name="collection">The collection.</param>
    /// <returns>The captured snapshot.</returns>
    private static Window[] Snapshot(WindowCollection collection)
    {
        var method = typeof(WindowCollection).GetMethod(nameof(Snapshot), BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The internal window snapshot method is missing.");
        return (Window[])method.Invoke(collection, null)!;
    }

    /// <summary>Invokes the selected non-generic copy route.</summary>
    /// <param name="collection">The collection.</param>
    /// <param name="destination">The destination array.</param>
    /// <param name="index">The destination index.</param>
    /// <param name="throughInterface">Whether to use ICollection.</param>
    private static void Copy(WindowCollection collection, Array? destination, int index, bool throughInterface)
    {
        if (throughInterface)
        {
            ((ICollection)collection).CopyTo(destination!, index);
        }
        else
        {
            collection.CopyTo(destination!, index);
        }
    }

    /// <summary>Captures actual and oracle exceptions before assertions yield the thread.</summary>
    /// <param name="collection">The collection under test.</param>
    /// <param name="oracle">The WPF backing-store reference.</param>
    /// <param name="actual">The actual destination.</param>
    /// <param name="expected">The oracle destination.</param>
    /// <param name="index">The destination index.</param>
    /// <param name="throughInterface">Whether to use ICollection.</param>
    /// <returns>The captured failures.</returns>
    private static (Exception? Actual, Exception? Expected) Failures(WindowCollection collection, ArrayList oracle, Array? actual, Array? expected, int index, bool throughInterface) =>
        (Capture(() => Copy(collection, actual, index, throughInterface)), Capture(() => oracle.CopyTo(expected!, index)));

    /// <summary>Captures a synchronous exception for comparison.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The exception, or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Checks exact expected and oracle exception types and argument names.</summary>
    /// <param name="failures">The actual and oracle exceptions.</param>
    /// <param name="expectedType">The WPF runtime failure type.</param>
    /// <param name="parameter">The expected argument name, or null for a non-argument failure.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertFailure((Exception? Actual, Exception? Expected) failures, Type expectedType, string? parameter)
    {
        await Assert.That(failures.Expected).IsNotNull();
        await Assert.That(failures.Actual).IsNotNull();
        await Assert.That(failures.Expected!.GetType()).IsEqualTo(expectedType);
        await Assert.That(failures.Actual!.GetType()).IsEqualTo(expectedType);
        await Assert.That((failures.Expected as ArgumentException)?.ParamName).IsEqualTo(parameter);
        await Assert.That((failures.Actual as ArgumentException)?.ParamName).IsEqualTo(parameter);
    }

    /// <summary>Provides a derived array element type.</summary>
    private sealed class SpecializedWindow : Window;
}
