// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks effective caching independently of physical character reads after split interruption.</summary>
public sealed class TextBlockPhysicalRunDeferredTests
{
    /// <summary>The effective CLR getter mode.</summary>
    private const int GetterMode = 1;

    /// <summary>The effective dependency-property getter mode.</summary>
    private const int GetValueMode = 2;

    /// <summary>Distinguishes effective caching from noncaching local projections.</summary>
    /// <param name="mode">The read performed before the child changes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    public async Task PhysicalChildEditDoesNotMaterializeParentText(int mode)
    {
        var fixture = await TextBlockPhysicalRunDetachTests.CreateRetainedChild();
        Func<Run, object?>[] reads =
        [
            static _ => null,
            static run => run.Text,
            static run => run.GetValue(Run.TextProperty),
            static run => run.ReadLocalValue(Run.TextProperty),
            ReadEnumeratedText,
        ];
        var before = reads[mode](fixture.Source);
        if (mode != 0)
        {
            await Assert.That(before).IsEqualTo("abcd");
        }

        fixture.Child.ContentStart.InsertTextInRun("!");

        var expected = mode is GetterMode or GetValueMode ? "abcd" : "a!bcd";
        await Assert.That(fixture.Source.ReadLocalValue(Run.TextProperty)).IsEqualTo(expected);
        await Assert.That(ReadEnumeratedText(fixture.Source)).IsEqualTo(expected);
        await Assert.That(fixture.Source.Text).IsEqualTo(expected);
        await Assert.That(fixture.Child.Text).IsEqualTo("!bcd");
        await Assert.That(new TextRange(fixture.Document.ContentStart, fixture.Document.ContentEnd).Text).IsEqualTo("a!bcd\r\n");
    }

    /// <summary>Reads the actual local enumerator projection.</summary>
    /// <param name="run">The run retaining a deferred current reference.</param>
    /// <returns>The enumerated Text value.</returns>
    private static object? ReadEnumeratedText(Run run)
    {
        var values = run.GetLocalValueEnumerator();
        while (values.MoveNext())
        {
            if (values.Current.Property == Run.TextProperty)
            {
                return values.Current.Value;
            }
        }

        return null;
    }
}
