// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a drag operation runs inside the process, raises the source and target events and negotiates the effect.</summary>
[NotInParallel]
public sealed class DragDropSessionTests
{
    /// <summary>The extent of the source and of the target.</summary>
    private const double Extent = 50;

    /// <summary>The horizontal offset of the target in its window.</summary>
    private const double TargetX = 100;

    /// <summary>The horizontal position of the second window on the screen.</summary>
    private const double SecondWindowX = 400;

    /// <summary>The size of the windows.</summary>
    private const double WindowSize = 300;

    /// <summary>The coordinate that is inside the source and the target.</summary>
    private const double Inside = 10;

    /// <summary>The horizontal coordinate that is over the target, relative to the source.</summary>
    private const double OverTargetX = TargetX + Inside;

    /// <summary>Verifies the data is dropped on the element that allows it, with the move effect by default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DropsOnTheElementThatAllowsIt()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var scene = new Scene(DragDropEffects.Move | DragDropEffects.Copy);
            scene.Script(
                () => scene.Source.DispatchPointerMoved(new(OverTargetX, Inside)),
                () => scene.Source.DispatchPointerReleased(new(OverTargetX, Inside)));
            var effect = scene.Run();
            scene.Close();
            return (effect, scene.Log);
        });

        await Assert.That(result.effect).IsEqualTo(DragDropEffects.Move);
        await Assert.That(string.Join(",", result.Log)).IsEqualTo("enter,drop");
    }

    /// <summary>Verifies that no event is raised and nothing is dropped over an element that does not allow drops.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DoesNotDropOnAnElementThatDoesNotAllowIt()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var scene = new Scene(DragDropEffects.Move);
            scene.Target.AllowDrop = false;
            scene.Script(
                () => scene.Source.DispatchPointerMoved(new(OverTargetX, Inside)),
                () => scene.Source.DispatchPointerReleased(new(OverTargetX, Inside)));
            var effect = scene.Run();
            scene.Close();
            return (effect, scene.Log);
        });

        await Assert.That(result.effect).IsEqualTo(DragDropEffects.None);
        await Assert.That(result.Log.Count).IsEqualTo(0);
    }

    /// <summary>Verifies Escape cancels the drag, tells the element under the pointer that the drag left and drops nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EscapeCancelsTheDrag()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var scene = new Scene(DragDropEffects.Move);
            scene.Script(
                () => scene.Source.DispatchPointerMoved(new(OverTargetX, Inside)),
                static () => PressKey(Key.Escape, ModifierKeys.None));
            var effect = scene.Run();
            scene.Close();
            return (effect, scene.Log, Mouse.LeftButton);
        });

        await Assert.That(result.effect).IsEqualTo(DragDropEffects.None);
        await Assert.That(string.Join(",", result.Log)).IsEqualTo("enter,leave");
    }

    /// <summary>Verifies holding Ctrl while the pointer is over the target changes the default effect to copy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ControlKeySelectsTheCopyEffect()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var scene = new Scene(DragDropEffects.Move | DragDropEffects.Copy);
            scene.Script(
                () => scene.Source.DispatchPointerMoved(new(OverTargetX, Inside)),
                static () => PressKey(Key.LeftCtrl, ModifierKeys.Control),
                () => scene.Source.DispatchPointerReleased(new(OverTargetX, Inside)));
            var effect = scene.Run();
            ReleaseKey(Key.LeftCtrl);
            scene.Close();
            return (effect, scene.Log);
        });

        await Assert.That(result.effect).IsEqualTo(DragDropEffects.Copy);
        await Assert.That(string.Join(",", result.Log)).IsEqualTo("enter,over,drop");
    }

    /// <summary>Verifies the target decides the effect when it handles the event, and that a handled preview keeps the bubbling event away.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TargetsCanSetTheEffect()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var scene = new Scene(DragDropEffects.All);
            scene.Target.PreviewDragEnter += static (_, e) =>
            {
                e.Effects = DragDropEffects.Link;
                e.Handled = true;
            };
            scene.Script(
                () => scene.Source.DispatchPointerMoved(new(OverTargetX, Inside)),
                () => scene.Source.DispatchPointerReleased(new(OverTargetX, Inside)));
            var effect = scene.Run();
            scene.Close();
            return (effect, scene.Log);
        });

        await Assert.That(result.effect).IsEqualTo(DragDropEffects.Link);
        await Assert.That(string.Join(",", result.Log)).IsEqualTo("drop");
    }

    /// <summary>Verifies the source is asked to continue and to give feedback, preview first, and that the standard cursor shows when nothing can be dropped.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceReceivesQueryContinueAndFeedback()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var scene = new Scene(DragDropEffects.Move);
            var sourceLog = new List<string>();
            var cursors = new List<Cursor?>();
            scene.Source.PreviewQueryContinueDrag += (_, _) => sourceLog.Add("previewQuery");
            scene.Source.QueryContinueDrag += (_, _) => sourceLog.Add("query");
            scene.Source.PreviewGiveFeedback += (_, e) => sourceLog.Add($"previewFeedback{e.Effects}");
            scene.Source.GiveFeedback += (_, e) => sourceLog.Add($"feedback{e.Effects}");
            scene.Script(
                () => cursors.Add(Mouse.OverrideCursor),
                () => scene.Source.DispatchPointerMoved(new(OverTargetX, Inside)),
                () => cursors.Add(Mouse.OverrideCursor),
                () => scene.Source.DispatchPointerReleased(new(OverTargetX, Inside)));
            _ = scene.Run();
            var after = Mouse.OverrideCursor;
            scene.Close();
            return (sourceLog, cursors, after);
        });

        await Assert.That(string.Join(",", result.sourceLog)).IsEqualTo(
            "previewQuery,query,previewFeedbackNone,feedbackNone," +
            "previewQuery,query,previewFeedbackMove,feedbackMove," +
            "previewQuery,query");
        await Assert.That(result.cursors[0]).IsSameReferenceAs(Cursors.No);
        await Assert.That(result.cursors[1]).IsSameReferenceAs(Cursors.Arrow);
        await Assert.That(result.after).IsNull();
    }

    /// <summary>Verifies the source does not see the pointer input of the drag, and that the button state is reset after the drop.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceDoesNotReceiveThePointerInputOfTheDrag()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var scene = new Scene(DragDropEffects.Move);
            var moves = 0;
            var releases = 0;
            scene.Source.MouseMove += (_, _) => moves++;
            scene.Source.MouseLeftButtonUp += (_, _) => releases++;
            scene.Script(
                () => scene.Source.DispatchPointerMoved(new(OverTargetX, Inside)),
                () => scene.Source.DispatchPointerReleased(new(OverTargetX, Inside)));
            _ = scene.Run();
            var state = Mouse.LeftButton;
            scene.Close();
            return (moves, releases, state);
        });

        await Assert.That(result.moves).IsEqualTo(0);
        await Assert.That(result.releases).IsEqualTo(0);
        await Assert.That(result.state).IsEqualTo(MouseButtonState.Released);
    }

    /// <summary>Verifies the position of the pointer is relative to the element that is asked.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReportsThePositionRelativeToAnElement()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var scene = new Scene(DragDropEffects.Move);
            var position = default(Point);
            var inSource = default(Point);
            scene.Target.Drop += (_, e) =>
            {
                position = e.GetPosition(scene.Target);
                inSource = e.GetPosition(scene.Source);
            };
            scene.Script(
                () => scene.Source.DispatchPointerMoved(new(OverTargetX, Inside)),
                () => scene.Source.DispatchPointerReleased(new(OverTargetX, Inside)));
            _ = scene.Run();
            scene.Close();
            return (position, inSource);
        });

        await Assert.That(result.position).IsEqualTo(new(Inside, Inside));
        await Assert.That(result.inSource).IsEqualTo(new(OverTargetX, Inside));
    }

    /// <summary>Verifies a drag goes from one window to another window of the process.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DropsInAnotherWindow()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var scene = new Scene(DragDropEffects.Copy);
            scene.Target.AllowDrop = false;
            var other = new Border { Width = Extent, Height = Extent, Background = Brushes.Red, AllowDrop = true };
            var canvas = new Canvas();
            _ = canvas.Children.Add(other);
            var second = new Window { Width = WindowSize, Height = WindowSize, Content = canvas };
            second.Show();
            factory.Hosts[0].ClientOrigin = default;
            factory.Hosts[1].ClientOrigin = new(SecondWindowX, 0);
            var position = default(Point);
            other.Drop += (_, e) => position = e.GetPosition(other);
            scene.Script(
                () => scene.Source.DispatchPointerMoved(new(SecondWindowX + Inside, Inside)),
                () => scene.Source.DispatchPointerReleased(new(SecondWindowX + Inside, Inside)));
            var effect = scene.Run();
            second.Close();
            scene.Close();
            return (effect, position);
        });

        await Assert.That(result.effect).IsEqualTo(DragDropEffects.Copy);
        await Assert.That(result.position).IsEqualTo(new(Inside, Inside));
    }

    /// <summary>Verifies a drag that starts with the button already released drops at once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EndsAtOnceWhenNoButtonIsHeld()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var scene = new Scene(DragDropEffects.Move);
            scene.Source.DispatchPointerReleased(new(Inside, Inside));
            var effect = DragDrop.DoDragDrop(scene.Source, "text", DragDropEffects.Move);
            scene.Close();
            return effect;
        });

        await Assert.That(result).IsEqualTo(DragDropEffects.None);
    }

    /// <summary>Verifies a second drag cannot start while one runs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RefusesANestedDrag()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var scene = new Scene(DragDropEffects.Move);
            var nested = DragDropEffects.All;
            scene.Script(
                () => nested = DragDrop.DoDragDrop(scene.Source, "other", DragDropEffects.Move),
                () => scene.Source.DispatchPointerReleased(new(Inside, Inside)));
            _ = scene.Run();
            scene.Close();
            return nested;
        });

        await Assert.That(result).IsEqualTo(DragDropEffects.None);
    }

    /// <summary>Sends a key press through the input manager.</summary>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The modifier keys that are held with it.</param>
    private static void PressKey(Key key, ModifierKeys modifiers) =>
        _ = InputManager.Current.ProcessInput(new KeyEventArgs(key, modifiers) { RoutedEvent = Keyboard.PreviewKeyDownEvent });

    /// <summary>Sends a key release through the input manager.</summary>
    /// <param name="key">The key.</param>
    private static void ReleaseKey(Key key) =>
        _ = InputManager.Current.ProcessInput(new KeyEventArgs(key) { RoutedEvent = Keyboard.PreviewKeyUpEvent });

    /// <summary>A window with a drag source and a drop target that records the drag events of the target.</summary>
    private sealed class Scene
    {
        /// <summary>The effects the source allows.</summary>
        private readonly DragDropEffects _allowed;

        /// <summary>The window.</summary>
        private readonly Window _window;

        /// <summary>The steps that run while the drag blocks.</summary>
        private Action[] _steps = [];

        /// <summary>Initializes a new instance of the <see cref="Scene"/> class and presses the left button on the source.</summary>
        /// <param name="allowed">The effects the source allows.</param>
        public Scene(DragDropEffects allowed)
        {
            _allowed = allowed;
            Source = new Border { Width = Extent, Height = Extent, Background = Brushes.Blue };
            Target = new Border { Width = Extent, Height = Extent, Background = Brushes.Green, AllowDrop = true };
            var canvas = new Canvas();
            _ = canvas.Children.Add(Source);
            _ = canvas.Children.Add(Target);
            Canvas.SetLeft(Target, TargetX);
            _window = new Window { Width = WindowSize, Height = WindowSize, Content = canvas };
            _window.Show();
            Target.DragEnter += (_, _) => Log.Add("enter");
            Target.DragOver += (_, _) => Log.Add("over");
            Target.DragLeave += (_, _) => Log.Add("leave");
            Target.Drop += (_, _) => Log.Add("drop");
            Source.DispatchPointerPressed(new(Inside, Inside));
        }

        /// <summary>Gets the drag source.</summary>
        public Border Source { get; }

        /// <summary>Gets the drop target.</summary>
        public Border Target { get; }

        /// <summary>Gets the names of the drag events the target received.</summary>
        public List<string> Log { get; } = [];

        /// <summary>Sets the steps that run, one after the other, once the drag blocks.</summary>
        /// <param name="steps">The steps.</param>
        public void Script(params Action[] steps) => _steps = steps;

        /// <summary>Starts the drag and blocks until it ends.</summary>
        /// <returns>The effect of the drag.</returns>
        public DragDropEffects Run()
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            foreach (var step in _steps)
            {
                _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, step);
            }

            return DragDrop.DoDragDrop(Source, "text", _allowed);
        }

        /// <summary>Closes the window.</summary>
        public void Close() => _window.Close();
    }
}
