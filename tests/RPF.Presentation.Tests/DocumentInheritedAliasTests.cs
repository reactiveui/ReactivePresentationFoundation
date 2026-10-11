// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies document propagation retains actual inherited alias history.</summary>
public sealed class DocumentInheritedAliasTests
{
    /// <summary>The initial inherited formatting value.</summary>
    private const double InitialSize = 24;

    /// <summary>The replacement inherited formatting value.</summary>
    private const double ChangedSize = 30;

    /// <summary>The explicit child formatting value.</summary>
    private const double LocalSize = 40;

    /// <summary>The latest inherited formatting value.</summary>
    private const double LatestSize = 50;

    /// <summary>The initial inherited context identity.</summary>
    private const string FirstContext = "first";

    /// <summary>The accepted nested context identity.</summary>
    private const string WinningContext = "winner";

    /// <summary>The effective context selected by historical coercion.</summary>
    private const string ConstrainedContext = "constrained";

    /// <summary>Historical inherited bases enter normal coercion while actual higher sources and alias reads retain precedence.</summary>
    /// <param name="source">The nested higher source or historical coercion behavior.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("identity")]
    [Arguments("local")]
    [Arguments("style")]
    [Arguments("current")]
    [Arguments(ConstrainedContext)]
    public async Task HistoricalInheritedBasePreservesCoercionAndHigherSources(string source)
    {
        var run = new HistoricalRun(source == ConstrainedContext);
        var span = new Span(run);
        var owner = new ContentControl { DataContext = FirstContext, Content = span };
        run.Events.Clear();
        run.DataContextChanged += (_, args) => run.Events.Add($"event:{args.OldValue}>{args.NewValue}:{run.DataContext}");
        span.DataContextChanged += (_, args) =>
        {
            if (!Equals(args.NewValue, "next"))
            {
                return;
            }

            ApplyNestedSource(run, source);
            owner.DataContext = WinningContext;
        };

        owner.DataContext = "next";
        var expected = source switch
        {
            "local" => "coerce:local|event:next>local:local",
            "style" => "coerce:style|event:next>style:style",
            ConstrainedContext => "coerce:winner|event:next>winner:winner|coerce:next|event:first>constrained:constrained",
            "current" => "coerce:current|event:next>current:next|coerce:winner|event:next>winner:winner|coerce:next|event:first>next:winner",
            _ => "coerce:winner|event:next>winner:winner|coerce:next|event:first>next:winner",
        };
        var final = source is "local" or "style" or ConstrainedContext ? source : WinningContext;
        await Assert.That(string.Join("|", run.Events)).IsEqualTo(expected);
        await Assert.That(run.DataContext).IsEqualTo(final);
        await Assert.That(span.DataContext).IsEqualTo(WinningContext);
        await Assert.That(owner.DataContext).IsEqualTo(WinningContext);
    }

    /// <summary>Native inherited notifications retain the outer historical change after a nested accepted winner.</summary>
    /// <param name="nestedLocal">Whether the nested winner belongs to the content element.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReentrantDataContextChangeRetainsHistoricalDescendantNotification(bool nestedLocal)
    {
        var run = new Run("text");
        var span = new Span(run);
        var owner = new ContentControl { DataContext = FirstContext, Content = span };
        var changes = new List<string>();
        run.DataContextChanged += (_, args) => changes.Add($"run:{args.OldValue}>{args.NewValue}");
        span.DataContextChanged += (_, args) =>
        {
            changes.Add($"span:{args.OldValue}>{args.NewValue}");
            if (!Equals(args.NewValue, "next"))
            {
                return;
            }

            if (nestedLocal)
            {
                span.DataContext = WinningContext;
            }
            else
            {
                owner.DataContext = WinningContext;
            }
        };

        owner.DataContext = "next";
        await Assert.That(string.Join(",", changes)).IsEqualTo("span:first>next,span:next>winner,run:next>winner,run:first>next");
        await Assert.That(owner.DataContext).IsEqualTo(nestedLocal ? "next" : WinningContext);
        await Assert.That(span.DataContext).IsEqualTo(WinningContext);
        await Assert.That(run.DataContext).IsEqualTo(WinningContext);
    }

    /// <summary>An unrelated accepted property cannot erase the current inherited identity's old history.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnrelatedFormattingAcceptancePreservesDataContextHistory()
    {
        var run = new Run("text");
        var span = new Span(run);
        var owner = new ContentControl { DataContext = FirstContext, Content = span };
        var changes = new List<DependencyPropertyChangedEventArgs>();
        run.DataContextChanged += (_, args) => changes.Add(args);
        span.DataContextChanged += (_, _) => span.FontSize = LocalSize;
        owner.DataContext = "next";
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].OldValue).IsEqualTo(FirstContext);
        await Assert.That(changes[0].NewValue).IsEqualTo("next");
        await Assert.That(run.DataContext).IsEqualTo("next");
    }

    /// <summary>A native owner or intermediate content handler interrupts notifications while aliases remain current.</summary>
    /// <param name="throwOnSpan">Whether the intermediate content owner throws.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NativeHandlerFailureStopsDocumentDescendantNotification(bool throwOnSpan)
    {
        var run = new Run("text");
        var span = new Span(run);
        var owner = new ContentControl { DataContext = FirstContext, Content = span };
        var changes = new List<DependencyPropertyChangedEventArgs>();
        run.DataContextChanged += (_, args) => changes.Add(args);
        if (throwOnSpan)
        {
            span.DataContextChanged += static (_, _) => throw new InvalidOperationException("span");
        }
        else
        {
            owner.DataContextChanged += static (_, _) => throw new InvalidOperationException("owner");
        }

        await Assert.That(() => owner.DataContext = "next").Throws<InvalidOperationException>();
        await Assert.That(changes.Count).IsEqualTo(0);
        await Assert.That(span.DataContext).IsEqualTo("next");
        await Assert.That(run.DataContext).IsEqualTo("next");
        await Assert.That(changes.Count).IsEqualTo(0);
    }

    /// <summary>Starts new accepted inheritance history after a failed intermediate notification.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedInheritanceNotificationDoesNotPoisonTheNextChange()
    {
        var run = new Run("text");
        var span = new Span(run);
        var owner = new ContentControl { DataContext = FirstContext, Content = span };
        var changes = new List<DependencyPropertyChangedEventArgs>();
        run.DataContextChanged += (_, args) => changes.Add(args);
        DependencyPropertyChangedEventHandler fail = static (_, _) => throw new InvalidOperationException("span");
        span.DataContextChanged += fail;
        await Assert.That(() => owner.DataContext = "interrupted").Throws<InvalidOperationException>();
        span.DataContextChanged -= fail;

        owner.DataContext = WinningContext;

        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].OldValue).IsEqualTo("interrupted");
        await Assert.That(changes[0].NewValue).IsEqualTo(WinningContext);
        await Assert.That(run.DataContext).IsEqualTo(WinningContext);
    }

    /// <summary>Promoted formatting snapshots refresh without requiring a prior formatting observer or Core entry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LazyPromotedFormattingTracksParentClearAndDetach()
    {
        var run = new Run("text");
        var span = new Span(run);
        var owner = new TextBlock { FontSize = InitialSize };
        owner.Inlines.Add(span);
        span.DataContext = "promote-span";
        run.DataContext = "promote-run";
        await Assert.That(run.FontSize).IsEqualTo(InitialSize);
        owner.FontSize = ChangedSize;
        await Assert.That(run.FontSize).IsEqualTo(ChangedSize);
        run.FontSize = LocalSize;
        owner.FontSize = LatestSize;
        await Assert.That(run.FontSize).IsEqualTo(LocalSize);
        run.ClearValue(TextElement.FontSizeProperty);
        await Assert.That(run.FontSize).IsEqualTo(LatestSize);
        await Assert.That(owner.Inlines.Remove(span)).IsTrue();
        await Assert.That(run.FontSize).IsEqualTo(new Run().FontSize);
    }

    /// <summary>Installs the native public source selected by a reentrant inheritance handler.</summary>
    /// <param name="run">The descendant target.</param>
    /// <param name="source">The nested source.</param>
    private static void ApplyNestedSource(Run run, string source)
    {
        if (source == "local")
        {
            run.DataContext = source;
        }
        else if (source == "current")
        {
            run.SetCurrentValue(FrameworkContentElement.DataContextProperty, source);
        }
        else if (source == "style")
        {
            var style = new Style(typeof(HistoricalRun));
            style.Setters.Add(new Setter(FrameworkContentElement.DataContextProperty, source));
            run.Style = style;
        }
    }

    /// <summary>Exposes the real metadata coercion input and current getter during native document inheritance.</summary>
    private sealed class HistoricalRun : Run
    {
        /// <summary>Stores whether the historical base acquires an actual owner-local constraint.</summary>
        private readonly bool _constrain;

        /// <summary>Initializes static members of the <see cref="HistoricalRun"/> class.</summary>
        static HistoricalRun() => DataContextProperty.OverrideMetadata(
            typeof(HistoricalRun),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.Inherits,
                null,
                static (owner, value) => ((HistoricalRun)owner).CoerceContext(value)));

        /// <summary>Initializes a new instance of the <see cref="HistoricalRun"/> class.</summary>
        /// <param name="constrain">Whether historical next values receive a real constraint.</param>
        internal HistoricalRun(bool constrain) => _constrain = constrain;

        /// <summary>Gets actual coercer inputs and public event payloads.</summary>
        internal List<string> Events { get; } = [];

        /// <summary>Records the actual coercer input before applying the optional native constraint.</summary>
        /// <param name="value">The actual inherited base.</param>
        /// <returns>The accepted effective value.</returns>
        private object? CoerceContext(object? value)
        {
            Events.Add($"coerce:{value}");
            return _constrain && Equals(value, "next") ? ConstrainedContext : value;
        }
    }
}
