// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;
using RPF.Presentation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies drags that the operating system runs: the drop target of a window and the native drag service of a window.</summary>
[NotInParallel]
public sealed class NativeDragDropTests
{
    /// <summary>The extent of the elements.</summary>
    private const double Extent = 50;

    /// <summary>The size of the window.</summary>
    private const double WindowSize = 200;

    /// <summary>A point inside the element.</summary>
    private const double Inside = 10;

    /// <summary>The number of feedback events the scripted drag causes.</summary>
    private const int FeedbackEvents = 2;

    /// <summary>The text that is dragged.</summary>
    private const string Text = "text";

    /// <summary>Verifies a drag of the operating system over a window raises the events of the element that allows drops, and the drop returns its effect.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DragOverAWindowRaisesTheEventsOfTheTarget()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var log = new List<string>();
            var target = new Border { Width = Extent, Height = Extent, Background = Brushes.Green, AllowDrop = true };
            target.DragEnter += (_, _) => log.Add("enter");
            target.DragOver += (_, _) => log.Add("over");
            target.DragLeave += (_, _) => log.Add("leave");
            var position = default(Point);
            target.Drop += (_, e) =>
            {
                log.Add("drop");
                position = e.GetPosition(target);
            };
            var canvas = new Canvas();
            _ = canvas.Children.Add(target);
            var window = new Window { Width = WindowSize, Height = WindowSize, Content = canvas };
            window.Show();
            var native = new NativeDropTarget(window);
            var data = new DataObject(Text);
            var point = new Point(Inside, Inside);
            var entered = native.DragEnter(data, DragDropKeyStates.LeftMouseButton, point, DragDropEffects.Copy | DragDropEffects.Move);
            var over = native.DragOver(DragDropKeyStates.LeftMouseButton | DragDropKeyStates.ControlKey, point, DragDropEffects.Copy | DragDropEffects.Move);
            var dropped = native.Drop(data, DragDropKeyStates.LeftMouseButton, point, over);
            var outside = native.DragEnter(data, DragDropKeyStates.LeftMouseButton, new(WindowSize - 1, WindowSize - 1), DragDropEffects.Copy);
            native.DragLeave();
            window.Close();
            return (entered, over, dropped, outside, log: string.Join(",", log), position);
        });

        await Assert.That(result.entered).IsEqualTo(DragDropEffects.Move);
        await Assert.That(result.over).IsEqualTo(DragDropEffects.Copy);
        await Assert.That(result.dropped).IsEqualTo(DragDropEffects.Copy);
        await Assert.That(result.outside).IsEqualTo(DragDropEffects.None);
        await Assert.That(result.log).IsEqualTo("enter,over,drop");
        await Assert.That(result.position).IsEqualTo(new(Inside, Inside));
    }

    /// <summary>Verifies the native drag service runs the drag, the source sees feedback, and the effect of the destination is returned.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeDragServiceRunsTheDrag()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var source = new Border { Width = Extent, Height = Extent, Background = Brushes.Blue };
            var window = new Window { Width = WindowSize, Height = WindowSize, Content = source };
            window.Show();
            var service = new FakeDragSource(
                static progress =>
                {
                    progress.EffectChanged(DragDropEffects.Copy);
                    progress.EffectChanged(DragDropEffects.Move);
                    progress.Completed(DragDropEffects.Move);
                });
            NativeDragDropHost.Register(window, service);
            var feedback = new List<DragDropEffects>();
            source.GiveFeedback += (_, e) => feedback.Add(e.Effects);
            var effect = DragDrop.DoDragDrop(source, Text, DragDropEffects.Copy | DragDropEffects.Move);
            NativeDragDropHost.Unregister(window);
            window.Close();
            return (effect, feedback, service.Data?.GetData(DataFormats.UnicodeText), service.Allowed);
        });

        await Assert.That(result.effect).IsEqualTo(DragDropEffects.Move);
        await Assert.That(result.feedback.Count).IsEqualTo(FeedbackEvents);
        await Assert.That(result.feedback[0]).IsEqualTo(DragDropEffects.Copy);
        await Assert.That(result.Item3).IsEqualTo(Text);
        await Assert.That(result.Allowed).IsEqualTo(DragDropEffects.Copy | DragDropEffects.Move);
    }

    /// <summary>Verifies the source can cancel a native drag from the query-continue event, which cancels the native drag too.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceCancelsANativeDrag()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var source = new Border { Width = Extent, Height = Extent, Background = Brushes.Blue };
            var window = new Window { Width = WindowSize, Height = WindowSize, Content = source };
            window.Show();
            var service = new FakeDragSource(static progress => progress.EffectChanged(DragDropEffects.Copy));
            NativeDragDropHost.Register(window, service);
            source.QueryContinueDrag += static (_, e) =>
            {
                e.Action = DragAction.Cancel;
                e.Handled = true;
            };
            var effect = DragDrop.DoDragDrop(source, Text, DragDropEffects.Copy);
            NativeDragDropHost.Unregister(window);
            window.Close();
            return (effect, service.Cancels);
        });

        await Assert.That(result.effect).IsEqualTo(DragDropEffects.None);
        await Assert.That(result.Cancels).IsEqualTo(1);
    }

    /// <summary>Verifies a drag loop of the operating system can ask the source whether to continue and for feedback, with the escape key and key states in the events.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeDragProgressAsksTheSourceForContinuationAndFeedback()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var source = new Border { Width = Extent, Height = Extent, Background = Brushes.Blue };
            var window = new Window { Width = WindowSize, Height = WindowSize, Content = source };
            window.Show();
            var answers = new List<DragAction>();
            var feedback = new List<bool>();
            var service = new FakeDragSource(
                progress =>
                {
                    answers.Add(progress.QueryContinueDrag(false, DragDropKeyStates.LeftMouseButton));
                    answers.Add(progress.QueryContinueDrag(false, DragDropKeyStates.None));
                    answers.Add(progress.QueryContinueDrag(true, DragDropKeyStates.LeftMouseButton | DragDropKeyStates.ControlKey));
                    feedback.Add(progress.GiveFeedback(DragDropEffects.Copy));
                    feedback.Add(progress.GiveFeedback(DragDropEffects.Move));
                    progress.Completed(DragDropEffects.Copy);
                });
            NativeDragDropHost.Register(window, service);
            var queries = new List<(bool Escape, DragDropKeyStates Keys)>();
            source.QueryContinueDrag += (_, e) => queries.Add((e.EscapePressed, e.KeyStates));
            source.GiveFeedback += static (_, e) =>
            {
                e.UseDefaultCursors = e.Effects != DragDropEffects.Move;
                e.Handled = e.Effects == DragDropEffects.Move;
            };
            var effect = DragDrop.DoDragDrop(source, Text, DragDropEffects.Copy | DragDropEffects.Move);
            NativeDragDropHost.Unregister(window);
            window.Close();
            return (effect, answers, feedback, queries);
        });

        await Assert.That(result.effect).IsEqualTo(DragDropEffects.Copy);
        await Assert.That(result.answers).IsEquivalentTo([DragAction.Continue, DragAction.Drop, DragAction.Cancel]);
        await Assert.That(result.feedback).IsEquivalentTo([true, false]);
        await Assert.That(result.queries).IsEquivalentTo(
        [
            (false, DragDropKeyStates.LeftMouseButton),
            (false, DragDropKeyStates.None),
            (true, DragDropKeyStates.LeftMouseButton | DragDropKeyStates.ControlKey),
        ]);
    }

    /// <summary>Verifies the drag runs inside the process when the service declines it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeclinedNativeDragRunsInsideTheProcess()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var source = new Border { Width = Extent, Height = Extent, Background = Brushes.Blue };
            var window = new Window { Width = WindowSize, Height = WindowSize, Content = source };
            window.Show();
            var service = new FakeDragSource(static _ => { }) { Accepts = false };
            NativeDragDropHost.Register(window, service);
            var effect = DragDrop.DoDragDrop(source, Text, DragDropEffects.Copy);
            NativeDragDropHost.Unregister(window);
            window.Close();
            return (effect, service.Begins);
        });

        await Assert.That(result.effect).IsEqualTo(DragDropEffects.None);
        await Assert.That(result.Begins).IsEqualTo(1);
    }

    /// <summary>A native drag service that runs a script of progress reports once the drag started.</summary>
    /// <param name="script">The progress reports the service makes, each in its own dispatcher operation.</param>
    private sealed class FakeDragSource(Action<INativeDragProgress> script) : INativeDragSource
    {
        /// <summary>Gets or sets a value indicating whether the service starts drags.</summary>
        public bool Accepts { get; set; } = true;

        /// <summary>Gets the number of times a drag was requested.</summary>
        public int Begins { get; private set; }

        /// <summary>Gets the number of times a drag was cancelled.</summary>
        public int Cancels { get; private set; }

        /// <summary>Gets the data of the last drag.</summary>
        public IDataObject? Data { get; private set; }

        /// <summary>Gets the effects the source allowed.</summary>
        public DragDropEffects Allowed { get; private set; }

        /// <inheritdoc/>
        public bool TryBegin(IDataObject data, DragDropEffects allowedEffects, INativeDragProgress progress)
        {
            Begins++;
            Data = data;
            Allowed = allowedEffects;
            if (!Accepts)
            {
                return false;
            }

            _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Normal, () => script(progress));
            return true;
        }

        /// <inheritdoc/>
        public void Cancel() => Cancels++;
    }
}
