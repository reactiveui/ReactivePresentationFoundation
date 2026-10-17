// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises the standalone group description selector delegate contract.</summary>
public sealed class GroupDescriptionSelectorCallbackTests
{
    /// <summary>Callbacks preserve group and result identity, nulls, and all integer levels.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task InvocationPreservesIdentityNullsAndLevels()
    {
        var group = new TestGroup();
        var result = new PropertyGroupDescription();
        foreach (var level in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
        {
            var observed = false;
            GroupDescriptionSelectorCallback callback = (actualGroup, actualLevel) =>
            {
                observed = ReferenceEquals(group, actualGroup) && actualLevel == level;
                return result;
            };
            var returned = callback(group: group, level: level);
            await Assert.That(observed && ReferenceEquals(returned, result)).IsTrue();
            callback = (actualGroup, actualLevel) =>
            {
                observed = actualGroup is null && actualLevel == level;
                return null!;
            };
            returned = callback(group: null!, level: level);
            await Assert.That(observed && returned is null).IsTrue();
        }
    }

    /// <summary>Multicast invocation preserves order, the last result, and the original exception.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task MulticastPreservesResultsAndErrors()
    {
        var result = new PropertyGroupDescription();
        var order = new List<int>();
        GroupDescriptionSelectorCallback first = (_, _) => { order.Add(1); return null!; };
        GroupDescriptionSelectorCallback last = (_, _) => { order.Add(2); return result; };
        var callback = first + last;
        var returned = callback(null!, 0);
        await Assert.That(ReferenceEquals(returned, result) && order.SequenceEqual(new[] { 1, 2 })).IsTrue();
        order.Clear();
        var failure = new ArgumentException("selector");
        GroupDescriptionSelectorCallback failing = (_, _) => { order.Add(3); throw failure; };
        callback = first + failing + last;
        Exception? caught = null;
        try { callback(null!, 0); }
        catch (ArgumentException error) { caught = error; }
        await Assert.That(ReferenceEquals(caught, failure) && order.SequenceEqual(new[] { 1, 3 })).IsTrue();
    }

    /// <summary>The delegate has its canonical base, owner, return type, and argument names.</summary>
    /// <returns>The asynchronous assertion task.</returns>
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
            && parameters.Length == 2
            && parameters[0].ParameterType == typeof(CollectionViewGroup) && parameters[0].Name == "group"
            && parameters[1].ParameterType == typeof(int) && parameters[1].Name == "level").IsTrue();
    }

    /// <summary>Provides a concrete parent group for typed invocation.</summary>
    private sealed class TestGroup : CollectionViewGroup
    {
        /// <summary>Initializes a new instance of the <see cref="TestGroup"/> class.</summary>
        public TestGroup() : base("parent")
        {
        }

        /// <inheritdoc />
        public override bool IsBottomLevel => true;
    }
}
