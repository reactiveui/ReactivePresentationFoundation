// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies dependency object tests.</summary>
public sealed class DependencyObjectTests
{
    /// <summary>The hello text used in binding assertions.</summary>
    private const string HelloText = "hello";

    /// <summary>Verifies observe value replays filters and clears.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveValueReplaysFiltersAndClears()
    {
        const int expectedValueCount = 3;
        const int clearedValueIndex = 2;
        var source = new TextBlock();
        var values = new List<object?>();
        var subscription = source.ObserveValue(TextBlock.TextProperty).Subscribe(new Observer<object?>(values.Add));
        source.SetValue(FrameworkElement.DataContextProperty, "unrelated");
        source.Text = HelloText;
        source.Text = HelloText;
        source.ClearValue(TextBlock.TextProperty);
        subscription.Dispose();
        source.Text = "detached";
        await Assert.That(values.Count).IsEqualTo(expectedValueCount);
        await Assert.That(values[0]).IsEqualTo(string.Empty);
        await Assert.That(values[1]).IsEqualTo(HelloText);
        await Assert.That(values[clearedValueIndex]).IsEqualTo(string.Empty);
    }
}
