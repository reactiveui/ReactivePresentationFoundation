// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if RPF_NATIVE_ORACLE
using System.ComponentModel;
using System.Windows.Controls;
#endif
using System.Collections;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks indexed replacement of an interrupted inline attachment.</summary>
public sealed partial class TextBlockInlineParentPublicationParityTests
{
    /// <summary>The source callback phase.</summary>
    private const string SourcePhase = "source";

    /// <summary>The source event prefix.</summary>
    private const string SourceEvent = "event=source:";

    /// <summary>The destination event prefix.</summary>
    private const string DestinationEvent = "event=dest:";

    /// <summary>Matches native replacement ordering and the state retained when a callback fails.</summary>
    /// <param name="failurePhase">The callback phase that throws, or none.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("none")]
    [Arguments(SourcePhase)]
    [Arguments("dest")]
    [Arguments("destinsert")]
    public async Task IndexedReplacementOfInterruptedInlineMatchesNative(string failurePhase)
    {
        var actual = await OnSta(() => CaptureIndexReplacement(failurePhase));
        await Assert.That(actual).IsEqualTo(ExpectedIndexReplacement(failurePhase));
    }

    /// <summary>Revalidates a recovered inline moved to another host during replacement removal.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task IndexedReplacementRejectsInlineMovedDuringRemoval()
    {
        var actual = await OnSta(CaptureIndexReplacementReentry);
        const string expected = """
            source:src=S:S dst=A,D,B:ADB third=: Sparent=null Dparent=dest
            initial=expected
            before:src=S:S dst=A,D,B:ADB third=: Sparent=null Dparent=dest
            dest:src=S:S dst=A,B:AB third=: Sparent=null Dparent=null
            source:src=: dst=A,B:AB third=S: Sparent=null Dparent=null
            inner=returned
            innerafter:src=: dst=A,B:AB third=S:S Sparent=third Dparent=null
            outer=ArgumentException
            after:src=: dst=A,B:AB third=S:S Sparent=third Dparent=null
            """;
        await Assert.That(actual).IsEqualTo(expected.ReplaceLineEndings("\n"));
    }

    /// <summary>Records a destination removal callback moving the recovered inline to a third host.</summary>
    /// <returns>The observed callback and ownership transcript.</returns>
    private static string CaptureIndexReplacementReentry()
    {
        var source = new TextBlock();
        var destination = new TextBlock();
        var third = new TextBlock();
        MeasureIndexHosts(source, destination, third);

        var recovered = new Run("S");
        var existing = new Run("D");
        destination.Inlines.Add(new Run("A"));
        destination.Inlines.Add(existing);
        destination.Inlines.Add(new Run("B"));
        var failure = new InvalidOperationException("recover");
        var trace = new List<string>();
        var first = true;
        string State() => $"src={IndexItems(source)}:{source.Text} dst={IndexItems(destination)}:{destination.Text} " +
            $"third={IndexItems(third)}:{third.Text} Sparent={IndexParent(recovered, source, destination, third)} Dparent={IndexParent(existing, source, destination, third)}";
        EventHandler sourceChanged = (_, _) =>
        {
            trace.Add($"source:{State()}");
            if (!first)
            {
                return;
            }

            first = false;
            throw failure;
        };
        EventHandler destinationChanged = (_, _) =>
        {
            trace.Add($"dest:{State()}");
            third.Inlines.Add(recovered);
            trace.Add("inner=returned");
            trace.Add($"innerafter:{State()}");
        };
        var descriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
        descriptor.AddValueChanged(source, sourceChanged);
        try
        {
            RecordIndexAttempt(
                () => source.Inlines.Add(recovered),
                trace,
                "initial=returned",
                error => ReferenceEquals(error, failure) ? "initial=expected" : $"initial={error.GetType().Name}");

            descriptor.AddValueChanged(destination, destinationChanged);
            try
            {
                trace.Add($"before:{State()}");
                RecordIndexAttempt(() => ((IList)destination.Inlines)[1] = recovered, trace, "outer=returned", static error => $"outer={error.GetType().Name}");
                trace.Add($"after:{State()}");
            }
            finally
            {
                descriptor.RemoveValueChanged(destination, destinationChanged);
            }
        }
        finally
        {
            descriptor.RemoveValueChanged(source, sourceChanged);
        }

        return string.Join('\n', trace);
    }

    /// <summary>Captures collection, text, parent, and callback states throughout replacement.</summary>
    /// <param name="failurePhase">The callback phase that throws, or none.</param>
    /// <returns>The observed transcript.</returns>
    private static string CaptureIndexReplacement(string failurePhase)
    {
        var source = new TextBlock();
        var destination = new TextBlock();
        MeasureIndexHosts(source, destination);

        var recovered = new Run("S");
        var existing = new Run("D");
        destination.Inlines.Add(existing);
        var initialFailure = new InvalidOperationException("initial callback");
        var transferFailure = new InvalidOperationException(failurePhase == SourcePhase ? "source transfer" : "dest transfer");
        var trace = new List<string>();
        var first = true;
        string State() => $"sourceCount={source.Inlines.Count} sourceContains={source.Inlines.Contains(recovered)} sourceText=[{source.Text}] " +
            $"destCount={destination.Inlines.Count} destContainsRecovered={destination.Inlines.Contains(recovered)} destContainsExisting={destination.Inlines.Contains(existing)} " +
            $"destText=[{destination.Text}] recoveredParent={IndexParent(recovered, source, destination)} existingParent={IndexParent(existing, source, destination)}";
        EventHandler sourceChanged = (_, _) =>
        {
            trace.Add($"{SourceEvent}{State()}");
            if (first)
            {
                first = false;
                throw initialFailure;
            }

            if (failurePhase != SourcePhase)
            {
                return;
            }

            throw transferFailure;
        };
        EventHandler destinationChanged = (_, _) => RecordIndexDestination(
            trace,
            State(),
            failurePhase,
            destination.Inlines.Contains(recovered),
            transferFailure);
        var descriptor = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
        descriptor.AddValueChanged(source, sourceChanged);
        descriptor.AddValueChanged(destination, destinationChanged);
        try
        {
            RecordIndexAttempt(() => source.Inlines.Add(recovered), trace, "initial=returned", error => $"initial={error.GetType().Name}; expected={ReferenceEquals(error, initialFailure)}");

            trace.Add($"before={State()}");
            IList list = destination.Inlines;
            trace.Add($"list IsReadOnly={list.IsReadOnly} IsFixedSize={list.IsFixedSize}");
            trace.Add($"get=returned existing={ReferenceEquals(list[0], existing)}");
            RecordIndexAttempt(
                () => list[0] = recovered,
                trace,
                "set=returned",
                error => $"set={error.GetType().Name}: {error.Message}; expected={ReferenceEquals(error, transferFailure)}");
            trace.Add($"after={State()}");
        }
        finally
        {
            descriptor.RemoveValueChanged(source, sourceChanged);
            descriptor.RemoveValueChanged(destination, destinationChanged);
        }

        return string.Join('\n', trace);
    }

    /// <summary>Constructs the expected trace from the native indexed replacement observations.</summary>
    /// <param name="failurePhase">The callback phase that throws, or none.</param>
    /// <returns>The native transcript.</returns>
    private static string ExpectedIndexReplacement(string failurePhase)
    {
        const string before = "sourceCount=1 sourceContains=True sourceText=[S] destCount=1 " +
            "destContainsRecovered=False destContainsExisting=True destText=[D] recoveredParent=null existingParent=dest";
        const string removed = "sourceCount=1 sourceContains=True sourceText=[S] destCount=0 " +
            "destContainsRecovered=False destContainsExisting=False destText=[] recoveredParent=null existingParent=null";
        const string transferred = "sourceCount=0 sourceContains=False sourceText=[] destCount=1 " +
            "destContainsRecovered=True destContainsExisting=False destText=[] recoveredParent=null existingParent=null";
        const string published = "sourceCount=0 sourceContains=False sourceText=[] destCount=1 " +
            "destContainsRecovered=True destContainsExisting=False destText=[S] recoveredParent=null existingParent=null";
        const string completed = "sourceCount=0 sourceContains=False sourceText=[] destCount=1 " +
            "destContainsRecovered=True destContainsExisting=False destText=[S] recoveredParent=dest existingParent=null";
        var trace = new List<string>
        {
            $"{SourceEvent}{before}",
            "initial=InvalidOperationException; expected=True",
            $"before={before}",
            "list IsReadOnly=False IsFixedSize=False",
            "get=returned existing=True",
            $"{DestinationEvent}{removed}",
        };
        if (failurePhase != "dest")
        {
            trace.Add($"{SourceEvent}{transferred}");
        }

        if (failurePhase is "none" or "destinsert")
        {
            trace.Add($"{DestinationEvent}{published}");
        }

        trace.Add(failurePhase switch
        {
            "none" => "set=returned",
            SourcePhase => "set=InvalidOperationException: source transfer; expected=True",
            "dest" or "destinsert" => "set=InvalidOperationException: dest transfer; expected=True",
            _ => throw new ArgumentException("Unknown replacement phase.", nameof(failurePhase)),
        });
        var after = failurePhase switch
        {
            "none" => completed,
            SourcePhase => transferred,
            "dest" => removed,
            "destinsert" => published,
            _ => throw new ArgumentException("Unknown replacement phase.", nameof(failurePhase)),
        };
        trace.Add($"after={after}");
        return string.Join('\n', trace);
    }

    /// <summary>Arranges hosts to enable text publication.</summary>
    /// <param name="hosts">The hosts to arrange.</param>
    private static void MeasureIndexHosts(params TextBlock[] hosts)
    {
        foreach (var host in hosts)
        {
            host.Measure(new(LayoutExtent, LayoutExtent));
            host.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
        }
    }

    /// <summary>Describes the current parent of an inline.</summary>
    /// <param name="item">The inline to inspect.</param>
    /// <param name="source">The source host.</param>
    /// <param name="destination">The destination host.</param>
    /// <param name="third">The optional third host.</param>
    /// <returns>The parent label.</returns>
    private static string IndexParent(Inline item, TextBlock source, TextBlock destination, TextBlock? third = null)
    {
        if (ReferenceEquals(item.Parent, source))
        {
            return SourcePhase;
        }

        if (ReferenceEquals(item.Parent, destination))
        {
            return "dest";
        }

        if (third is not null && ReferenceEquals(item.Parent, third))
        {
            return "third";
        }

        return item.Parent is null ? "null" : item.Parent.GetType().Name;
    }

    /// <summary>Collects a host's run text in collection order.</summary>
    /// <param name="host">The host to inspect.</param>
    /// <returns>The comma-separated text.</returns>
    private static string IndexItems(TextBlock host)
    {
        var items = new List<string>();
        foreach (var item in host.Inlines)
        {
            items.Add(((Run)item).Text);
        }

        return string.Join(',', items);
    }

    /// <summary>Records whether an operation returned or threw.</summary>
    /// <param name="operation">The operation to perform.</param>
    /// <param name="trace">The transcript.</param>
    /// <param name="success">The successful result.</param>
    /// <param name="describeFailure">The exception description.</param>
    private static void RecordIndexAttempt(Action operation, List<string> trace, string success, Func<Exception, string> describeFailure)
    {
        try
        {
            operation();
            trace.Add(success);
        }
        catch (Exception error)
        {
            trace.Add(describeFailure(error));
        }
    }

    /// <summary>Records a destination publication and its optional failure.</summary>
    /// <param name="trace">The transcript.</param>
    /// <param name="state">The current state.</param>
    /// <param name="failurePhase">The requested failure phase.</param>
    /// <param name="containsRecovered">Whether the recovered inline is present.</param>
    /// <param name="failure">The exception to throw.</param>
    private static void RecordIndexDestination(List<string> trace, string state, string failurePhase, bool containsRecovered, Exception failure)
    {
        trace.Add($"{DestinationEvent}{state}");
        if (failurePhase != "dest" && (failurePhase != "destinsert" || !containsRecovered))
        {
            return;
        }

        throw failure;
    }
}
