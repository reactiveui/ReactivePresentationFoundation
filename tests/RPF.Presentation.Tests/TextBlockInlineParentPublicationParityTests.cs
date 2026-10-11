// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if RPF_NATIVE_ORACLE
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
#endif
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks TextBlock inline attachment against native parent-publication boundaries.</summary>
[NotInParallel]
public sealed partial class TextBlockInlineParentPublicationParityTests
{
    /// <summary>The empty Run case.</summary>
    private const string EmptyRun = "empty-run";

    /// <summary>The populated Run case.</summary>
    private const string TextRun = "text-run";

    /// <summary>The empty Span case.</summary>
    private const string EmptySpan = "empty-span";

    /// <summary>The populated Span case.</summary>
    private const string TextSpan = "text-span";

    /// <summary>The throwing callback action.</summary>
    private const string ThrowAction = "throw";

    /// <summary>The removal callback action.</summary>
    private const string RemoveAction = "remove";

    /// <summary>The direct reinsertion recovery action.</summary>
    private const string ReinsertAction = "reinsert";

    /// <summary>The host-originated selection action.</summary>
    private const string SelectFromHost = "selectfromhost";

    /// <summary>The invalid inline kind message.</summary>
    private const string UnknownInlineKind = "Unknown inline kind.";

    /// <summary>The layout extent used to activate host text publication.</summary>
    private const double LayoutExtent = 300;

    /// <summary>The empty inline element end offset.</summary>
    private const int EmptyElementEnd = 2;

    /// <summary>The populated Run element end offset.</summary>
    private const int RunElementEnd = 3;

    /// <summary>The populated Span element end offset.</summary>
    private const int SpanElementEnd = 5;

#if !RPF_NATIVE_ORACLE
    /// <summary>The measurement service replaced during each test.</summary>
    private ITextMeasurer? _previousMeasurer;

#endif

    /// <summary>Gets native attachment, interruption, and removal cases.</summary>
    /// <returns>The inline kind, callback action, and measurement combinations.</returns>
    public static IEnumerable<(string Kind, string Action, bool Measured)> AttachmentCases()
    {
        foreach (var kind in new[] { EmptyRun, TextRun, EmptySpan, TextSpan })
        {
            foreach (var action in new[] { "none", ThrowAction, RemoveAction })
            {
                yield return (kind, action, false);
                yield return (kind, action, true);
            }
        }
    }

    /// <summary>Gets native pointer inspection and selection cases.</summary>
    /// <returns>The inline kind and callback action combinations.</returns>
    public static IEnumerable<(string Kind, string Action)> PointerCases()
    {
        foreach (var kind in new[] { EmptyRun, TextRun, EmptySpan, TextSpan })
        {
            foreach (var action in new[] { "inspect", SelectFromHost, "selectfromitem" })
            {
                yield return (kind, action);
            }
        }
    }

    /// <summary>Gets native recovery actions after a failed host callback.</summary>
    /// <returns>The inline kind and subsequent collection operation.</returns>
    public static IEnumerable<(string Kind, string Recovery)> RecoveryCases()
    {
        foreach (var kind in new[] { EmptyRun, TextRun, EmptySpan, TextSpan })
        {
            foreach (var recovery in new[] { RemoveAction, "move", ReinsertAction, "clear" })
            {
                yield return (kind, recovery);
            }
        }
    }

#if !RPF_NATIVE_ORACLE
    /// <summary>Installs deterministic host measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;
#endif

    /// <summary>Publishes physical membership before the logical parent and preserves callback failure state.</summary>
    /// <param name="kind">The inserted Run or Span and whether it contains text.</param>
    /// <param name="action">The host callback action.</param>
    /// <param name="measured">Whether layout activates host publication.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [MethodDataSource(nameof(AttachmentCases))]
    public async Task InlineAttachmentMatchesNative(string kind, string action, bool measured)
    {
        var actual = await OnSta(() => Capture(kind, action, measured));
        await Assert.That(actual).IsEqualTo(Expected(kind, action, measured));
    }

    /// <summary>Exposes the inserted inline's host-container pointers before its logical parent is published.</summary>
    /// <param name="kind">The inserted Run or Span and whether it contains text.</param>
    /// <param name="action">The callback pointer inspection or selection.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [MethodDataSource(nameof(PointerCases))]
    public async Task InlinePointersDuringAttachmentMatchNative(string kind, string action)
    {
        var actual = await OnSta(() => Capture(kind, action, true));
        await Assert.That(actual).IsEqualTo(Expected(kind, action, true));
    }

    /// <summary>Retains physical ownership after a failed callback until an explicit later collection operation.</summary>
    /// <param name="kind">The inserted Run or Span and whether it contains text.</param>
    /// <param name="recovery">The subsequent remove, move, reinsert, or clear operation.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [MethodDataSource(nameof(RecoveryCases))]
    public async Task InlineAttachmentFailureRecoveryMatchesNative(string kind, string recovery)
    {
        var actual = await OnSta(() => Capture(kind, ThrowAction, true, recovery));
        await Assert.That(actual).IsEqualTo(Expected(kind, ThrowAction, true, recovery));
    }

    /// <summary>Builds the observed .NET 10 and .NET 11 callback transcript.</summary>
    /// <param name="kind">The inserted inline kind.</param>
    /// <param name="action">The callback action.</param>
    /// <param name="measured">Whether host text is published.</param>
    /// <param name="recovery">The optional subsequent collection operation.</param>
    /// <returns>The expected transcript.</returns>
    private static string Expected(string kind, string action, bool measured, string? recovery = null)
    {
        var type = kind.EndsWith("run", StringComparison.Ordinal) ? "Run" : "Span";
        var child = kind == TextSpan ? "item" : "null";
        var content = kind.StartsWith("text", StringComparison.Ordinal) && measured ? "S" : string.Empty;
        var before = $"item={type} parent=null contains=False first=False count=0 host=[] other=[] childParent={child}";
        var callback = $"item={type} parent=null contains=True first=True count=1 host=[{content}] other=[] childParent={child}";
        var interrupted = IsInterrupted(measured, action);
        var afterParent = interrupted ? "null" : "host";
        var after = $"item={type} parent={afterParent} contains=True first=True count=1 host=[{content}] other=[] childParent={child}";
        var trace = new List<string> { $"before: {before}" };
        if (measured)
        {
            AppendExpectedCallback(trace, kind, action, callback);
        }

        trace.Add(interrupted ? "caught=InvalidOperationException/True" : "returned");
        trace.Add($"after: {after}");
        if (recovery is not null)
        {
            AppendExpectedRecovery(trace, recovery, type, child, content);
        }

        return string.Join('\n', trace);
    }

    /// <summary>Adds the native host callback and its optional action.</summary>
    /// <param name="trace">The transcript being assembled.</param>
    /// <param name="kind">The inserted inline kind.</param>
    /// <param name="action">The callback action.</param>
    /// <param name="callback">The callback state.</param>
    private static void AppendExpectedCallback(List<string> trace, string kind, string action, string callback)
    {
        trace.Add($"1 host: {callback}");
        if (action == "none")
        {
            return;
        }

        trace.Add($"enter {action}");
        AppendExpectedAction(trace, kind, action);
        if (action == ThrowAction)
        {
            return;
        }

        trace.Add($"leave {action}");
    }

    /// <summary>Determines whether the measured callback interrupts attachment.</summary>
    /// <param name="measured">Whether host publication is active.</param>
    /// <param name="action">The callback action.</param>
    /// <returns>Whether the callback throws.</returns>
    private static bool IsInterrupted(bool measured, string action) => measured && action == ThrowAction;

    /// <summary>Adds the observable native callback action.</summary>
    /// <param name="trace">The transcript being assembled.</param>
    /// <param name="kind">The inserted inline kind.</param>
    /// <param name="action">The callback action.</param>
    private static void AppendExpectedAction(List<string> trace, string kind, string action)
    {
        if (action == RemoveAction)
        {
            trace.Add("remove=False");
        }
        else if (action == "inspect")
        {
            trace.AddRange(ExpectedInspection(kind));
        }
        else if (action is SelectFromHost or "selectfromitem")
        {
            var source = action == SelectFromHost ? "host" : "item";
            var target = source == "host" ? "item" : "host";
            trace.Add($"{source}-range changed");
            trace.Add($"{source}-selected-{target} {ExpectedRange(kind)}");
            trace.Add("changed=1");
        }
    }

    /// <summary>Adds the native state after a later collection operation.</summary>
    /// <param name="trace">The transcript being assembled.</param>
    /// <param name="recovery">The subsequent operation.</param>
    /// <param name="type">The inline type name.</param>
    /// <param name="child">The child parent description.</param>
    /// <param name="content">The host content before recovery.</param>
    private static void AppendExpectedRecovery(List<string> trace, string recovery, string type, string child, string content)
    {
        trace.Add($"post-enter {recovery}");
        if (recovery is RemoveAction or "move")
        {
            trace.Add("post-remove=False");
        }

        trace.Add("post-returned");
        var parent = recovery is "move" or ReinsertAction ? "other" : "null";
        var retained = recovery == RemoveAction;
        var text = retained ? content : string.Empty;
        trace.Add($"post-after: item={type} parent={parent} contains={retained} first={retained} count={(retained ? 1 : 0)} host=[{text}] other=[] childParent={child}");
    }

    /// <summary>Builds native pointer contexts for an inserted inline.</summary>
    /// <param name="kind">The inserted inline kind.</param>
    /// <returns>The inspection transcript lines.</returns>
    private static string[] ExpectedInspection(string kind)
    {
        var (start, end, outerEnd) = kind switch
        {
            EmptyRun => ("1/Run/Backward/ElementEnd", "1/Run/Forward/ElementEnd", EmptyElementEnd),
            TextRun => ("1/Run/Backward/Text", "2/Run/Forward/ElementEnd", RunElementEnd),
            EmptySpan => ("1/Span/Backward/ElementEnd", "1/Span/Forward/ElementEnd", EmptyElementEnd),
            TextSpan => ("1/Span/Backward/ElementStart", "4/Span/Forward/ElementEnd", SpanElementEnd),
            _ => throw new ArgumentException(UnknownInlineKind, nameof(kind)),
        };
        return
        [
            $"content-start={start} content-end={end}",
            $"element-start=0/TextBlock/Forward/ElementStart element-end={outerEnd}/TextBlock/Backward/None",
            $"item-range {ExpectedRange(kind)}",
            $"host-range {ExpectedRange(kind)}",
        ];
    }

    /// <summary>Builds the native normalized content range.</summary>
    /// <param name="kind">The inserted inline kind.</param>
    /// <returns>The range text and endpoints.</returns>
    private static string ExpectedRange(string kind) => kind switch
    {
        EmptyRun => "text=[] start=1/Run/Backward/ElementEnd end=1/Run/Backward/ElementEnd",
        TextRun => "text=[S] start=1/Run/Backward/Text end=2/Run/Forward/ElementEnd",
        EmptySpan => "text=[] start=1/Span/Backward/ElementEnd end=1/Span/Backward/ElementEnd",
        TextSpan => "text=[S] start=2/Run/Backward/Text end=3/Run/Forward/ElementEnd",
        _ => throw new ArgumentException(UnknownInlineKind, nameof(kind)),
    };

    /// <summary>Runs one case on an STA thread where the platform supports it.</summary>
    /// <typeparam name="T">The returned value type.</typeparam>
    /// <param name="action">The synchronous case.</param>
    /// <returns>A task containing the captured result.</returns>
    private static Task<T> OnSta<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return completion.Task;
    }
}
