// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises the standalone group description selector delegate contract.</summary>
public sealed class GroupDescriptionSelectorCallbackTests
{
    /// <summary>The first successful callback position.</summary>
    private const int FirstInvocation = 1;

    /// <summary>The final successful callback position.</summary>
    private const int LastInvocation = 2;

    /// <summary>The callback position that throws.</summary>
    private const int FailingInvocation = 3;

    /// <summary>The delegate invocation parameter count.</summary>
    private const int ExpectedParameterCount = 2;

    /// <summary>The boundary and representative group levels to verify.</summary>
    private static readonly int[] Levels = [int.MinValue, -1, 0, 1, int.MaxValue];

    /// <summary>The expected successful multicast order.</summary>
    private static readonly int[] ExpectedSuccessfulOrder = [FirstInvocation, LastInvocation];

    /// <summary>The expected multicast order before an exception.</summary>
    private static readonly int[] ExpectedFailingOrder = [FirstInvocation, FailingInvocation];

    /// <summary>Callbacks preserve group and result identity, nulls, and all integer levels.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvocationPreservesIdentityNullsAndLevels()
    {
        var group = new TestGroup();
        var result = new PropertyGroupDescription();
        foreach (var level in Levels)
        {
            var observed = false;
            GroupDescriptionSelectorCallback callback = (actualGroup, actualLevel) =>
            {
                observed = ReferenceEquals(group, actualGroup) && actualLevel == level;
                return result;
            };
            var returned = callback(group: group, level: level);
            await Assert.That(observed && ReferenceEquals(returned, result)).IsTrue();

            var nullGroupObserved = false;
            callback = (actualGroup, actualLevel) =>
            {
                nullGroupObserved = actualGroup is null && actualLevel == level;
                return ReturnNull();
            };
            returned = callback(group: null!, level: level);
            await Assert.That(nullGroupObserved).IsTrue();
            await Assert.That(returned).IsNull();
        }
    }

    /// <summary>Multicast invocation preserves order, the last result, and the original exception.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MulticastPreservesResultsAndErrors()
    {
        var result = new PropertyGroupDescription();
        var order = new List<int>();
        GroupDescriptionSelectorCallback first = (_, _) =>
        {
            order.Add(FirstInvocation);
            return ReturnNull();
        };
        GroupDescriptionSelectorCallback last = (_, _) =>
        {
            order.Add(LastInvocation);
            return result;
        };
        var callback = first + last;
        var returned = callback(null!, 0);
        await Assert.That(ReferenceEquals(returned, result)).IsTrue();
        await Assert.That(order.SequenceEqual(ExpectedSuccessfulOrder)).IsTrue();

        order.Clear();
        var failure = new ArgumentException("selector");
        GroupDescriptionSelectorCallback failing = (_, _) =>
        {
            order.Add(FailingInvocation);
            throw failure;
        };
        callback = first + failing + last;
        Exception? caught = null;
        try
        {
            _ = callback(null!, 0);
        }
        catch (ArgumentException error)
        {
            caught = error;
        }

        await Assert.That(ReferenceEquals(caught, failure)).IsTrue();
        await Assert.That(order.SequenceEqual(ExpectedFailingOrder)).IsTrue();
    }

    /// <summary>The delegate has its canonical base, owner, return type, and argument names.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContractUsesCanonicalTypes()
    {
        var type = typeof(GroupDescriptionSelectorCallback);
        var invoke = type.GetMethod("Invoke")!;
        var parameters = invoke.GetParameters();
        await Assert.That(type.BaseType == typeof(MulticastDelegate)
            && type.Assembly == typeof(CollectionViewGroup).Assembly
            && type.Assembly.GetName().Name == "PresentationFramework"
            && invoke.ReturnType == typeof(GroupDescription)
            && typeof(GroupDescription).Assembly.GetName().Name == "RPF.WindowsBase"
            && parameters.Length == ExpectedParameterCount
            && parameters[0].ParameterType == typeof(CollectionViewGroup) && parameters[0].Name == "group"
            && parameters[1].ParameterType == typeof(int) && parameters[1].Name == "level").IsTrue();
    }

    /// <summary>Returns the deliberately null callback result.</summary>
    /// <returns>A null value through the delegate's non-nullable contract.</returns>
    private static GroupDescription ReturnNull() => null!;

    /// <summary>Provides a concrete parent group for typed invocation.</summary>
    private sealed class TestGroup : CollectionViewGroup
    {
        /// <summary>Initializes a new instance of the <see cref="TestGroup"/> class.</summary>
        public TestGroup()
            : base("parent")
        {
        }

        /// <inheritdoc />
        public override bool IsBottomLevel => true;
    }
}
