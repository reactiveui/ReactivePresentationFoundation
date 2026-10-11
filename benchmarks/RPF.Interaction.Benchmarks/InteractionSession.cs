// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using RPF.Presentation;

namespace RPF.Interaction.Benchmarks;

/// <summary>Retains live controls and their actual UI dispatcher across calibrated synchronous input workloads.</summary>
internal sealed class InteractionSession : IDisposable
{
    /// <summary>The repeat gesture's initial delay in milliseconds.</summary>
    private const int RepeatDelay = 100;

    /// <summary>The repeat gesture's cadence in milliseconds.</summary>
    private const int RepeatInterval = 20;

    /// <summary>The expected click count in one repeat gesture.</summary>
    private const int ClicksPerGesture = 3;

    /// <summary>The grid's initial outer-column width.</summary>
    private const double ColumnWidth = 100;

    /// <summary>The grid splitter's track width.</summary>
    private const double SplitterWidth = 6;

    /// <summary>The requested displacement in each half of a restoring splitter drag pair.</summary>
    private const double DragDistance = 20;

    /// <summary>The inset of the local pointer within the splitter.</summary>
    private const double PointerInset = 3;

    /// <summary>The known nonsecret synthetic input used only for benchmark setup and validation.</summary>
    private const string SyntheticText = "bench012";

    /// <summary>The expected password-change count for eight typed packets followed by Clear.</summary>
    private const int ChangesPerTypingCycle = 9;

    /// <summary>The number of resizable outer grid tracks.</summary>
    private const int OuterColumnCount = 2;

    /// <summary>The right-hand neighboring track index.</summary>
    private const int RightColumnIndex = 2;

    /// <summary>The number of committed gestures in a restoring drag operation.</summary>
    private const int GesturesPerDragOperation = 2;

    /// <summary>The retained grid's content and splitter child count.</summary>
    private const int GridChildCount = 3;

    /// <summary>The permitted subpixel difference after restoring actual track sizes.</summary>
    private const double LayoutTolerance = 1e-6;

    /// <summary>The cached single-character input packets for the known synthetic text.</summary>
    private static readonly string[] SyntheticCharacters = ["b", "e", "n", "c", "h", "0", "1", "2"];

    /// <summary>Locates the thread-local dispatcher identity once outside measured operations.</summary>
    private static readonly FieldInfo CurrentDispatcherField = typeof(Dispatcher).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("The benchmark requires the portable dispatcher's thread-local identity.");

    /// <summary>The viewport shared by repeat-button and password-box layout.</summary>
    private static readonly Size ControlViewport = new(160, 40);

    /// <summary>The final rectangle shared by repeat-button and password-box layout.</summary>
    private static readonly Rect ControlBounds = new(0, 0, ControlViewport.Width, ControlViewport.Height);

    /// <summary>The grid's fixed viewport.</summary>
    private static readonly Size GridViewport = new((ColumnWidth * OuterColumnCount) + SplitterWidth, 40);

    /// <summary>The grid's final rectangle.</summary>
    private static readonly Rect GridBounds = new(0, 0, GridViewport.Width, GridViewport.Height);

    /// <summary>The local point inside the repeat button.</summary>
    private static readonly Point Inside = new(1, 1);

    /// <summary>The virtual interval for one standalone timer tick.</summary>
    private static readonly long TimerCadenceTicks = TimeSpan.FromMilliseconds(1).Ticks;

    /// <summary>The elapsed ticks before the first repeated click.</summary>
    private static readonly long RepeatDelayTicks = TimeSpan.FromMilliseconds(RepeatDelay).Ticks;

    /// <summary>The elapsed ticks between repeated clicks.</summary>
    private static readonly long RepeatIntervalTicks = TimeSpan.FromMilliseconds(RepeatInterval).Ticks;

    /// <summary>Preserves the original dispatcher for this thread.</summary>
    private readonly Dispatcher _previousDispatcher;

    /// <summary>The actual dispatcher owning every retained benchmark control.</summary>
    private readonly Dispatcher _dispatcher;

    /// <summary>The virtual clock used by the actual dispatcher.</summary>
    private readonly DispatcherClock _clock = new();

    /// <summary>The retained standalone timer.</summary>
    private readonly DispatcherTimer _timer;

    /// <summary>The retained repeat button and generated text content.</summary>
    private readonly RepeatButton _repeat;

    /// <summary>The retained grid and its three track definitions.</summary>
    private readonly Grid _grid;

    /// <summary>The retained splitter receiving real local pointer dispatch.</summary>
    private readonly GridSplitter _splitter;

    /// <summary>The retained password box storing only known synthetic characters.</summary>
    private readonly PasswordBox _password;

    /// <summary>Counts real standalone timer callbacks.</summary>
    private int _timerTicks;

    /// <summary>Counts routed repeat-button click callbacks.</summary>
    private int _repeatClicks;

    /// <summary>Counts routed password mutation notifications.</summary>
    private int _passwordChanges;

    /// <summary>Tracks restoration of the benchmark's thread-local dispatcher.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="InteractionSession"/> class.</summary>
    internal InteractionSession()
    {
        _previousDispatcher = Dispatcher.CurrentDispatcher;
        _dispatcher = new(_clock);
        CurrentDispatcherField.SetValue(null, _dispatcher);
        try
        {
            _timer = new(DispatcherPriority.Normal, _dispatcher) { Interval = TimeSpan.FromTicks(TimerCadenceTicks) };
            _timer.Tick += OnTimerTick;
            _repeat = new() { Delay = RepeatDelay, Interval = RepeatInterval, Content = "Repeat" };
            _repeat.Click += OnRepeatClick;
            _splitter = new() { ResizeDirection = GridResizeDirection.Columns, ResizeBehavior = GridResizeBehavior.PreviousAndNext };
            _grid = CreateGrid(_splitter);
            _password = new();
            _password.PasswordChanged += OnPasswordChanged;
            _ = LayoutControl(_repeat);
            _ = LayoutControl(_password);
            _ = LayoutGrid();
            Workloads =
            [
                new(nameof(DispatcherTimer), "due_tick_pump", TickTimer, PrepareTimer, ValidateTimer),
                new(nameof(RepeatButton), "press_two_repeats_release", RepeatGesture, PrepareInput, ValidateRepeat),
                new(nameof(RepeatButton), "gesture_retained_layout", RepeatGestureLayout, PrepareInput, ValidateRepeatLayout),
                new(nameof(GridSplitter), "forward_reverse_drag_layout", DragSplitterPair, PrepareInput, ValidateSplitter),
                new(nameof(GridSplitter), "retained_grid_layout", LayoutGrid, PrepareInput, ValidateGridLayout),
                new(nameof(PasswordBox), "eight_text_packets_clear", TypeAndClear, PrepareInput, ValidateTyping),
                new(nameof(PasswordBox), "typing_masked_layout_clear_layout", TypeLayoutAndClear, PrepareInput, ValidateTyping),
                new(nameof(PasswordBox), "masked_retained_layout", LayoutPassword, PrepareMasked, ValidateMaskedLayout),
                new(nameof(PasswordBox), "masked_drawing_commands", DrawPassword, PrepareMasked, ValidateMaskedDrawing)
            ];
        }
        catch
        {
            _dispatcher.InvokeShutdown();
            CurrentDispatcherField.SetValue(null, _previousDispatcher);
            throw;
        }
    }

    /// <summary>Gets the independently labeled operations and their unmeasured validation.</summary>
    internal InteractionWorkload[] Workloads { get; }

    /// <summary>Clears synthetic input, stops timers, and restores the original dispatcher.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        PrepareInput();
        _dispatcher.InvokeShutdown();
        CurrentDispatcherField.SetValue(null, _previousDispatcher);
    }

    /// <summary>Checks real callback counts, gesture cleanup, track restoration, layout validity, and concealed drawing text.</summary>
    internal void Preflight()
    {
        var sameDispatcher = ReferenceEquals(_repeat.Dispatcher, _dispatcher) &&
            ReferenceEquals(_password.Dispatcher, _dispatcher) && ReferenceEquals(_splitter.Dispatcher, _dispatcher);
        Require(sameDispatcher, "All controls use the virtual-time UI dispatcher");
        foreach (var workload in Workloads)
        {
            workload.Prepare();
            workload.Validate(workload.Invoke());
        }

        PrepareInput();
    }

    /// <summary>Checks a benchmark invariant outside the measured loop.</summary>
    /// <param name="condition">The expected condition.</param>
    /// <param name="invariant">The invariant label, which never contains input contents.</param>
    private static void Require(bool condition, string invariant)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException($"Interaction benchmark preflight failed: {invariant}.");
    }

    /// <summary>Constructs a grid with two equal star tracks, a pixel splitter track, and retained content visuals.</summary>
    /// <param name="splitter">The retained splitter for the center track.</param>
    /// <returns>The splitter's parent grid.</returns>
    private static Grid CreateGrid(GridSplitter splitter)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new() { Width = new(SplitterWidth) });
        grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        var first = new TextBlock { Text = "Left content" };
        var last = new TextBlock { Text = "Right content" };
        Grid.SetColumn(splitter, 1);
        Grid.SetColumn(last, RightColumnIndex);
        _ = grid.Children.Add(first);
        _ = grid.Children.Add(splitter);
        _ = grid.Children.Add(last);
        return grid;
    }

    /// <summary>Completes layout with the fixed retained control viewport.</summary>
    /// <param name="control">The retained input control.</param>
    /// <returns>The observed render height.</returns>
    private static long LayoutControl(UIElement control)
    {
        control.Measure(ControlViewport);
        control.Arrange(ControlBounds);
        return (long)control.RenderSize.Height;
    }

    /// <summary>Stops unrelated timers and resets all retained input state outside measured batches.</summary>
    private void PrepareInput()
    {
        _timer.Stop();
        _repeat.DispatchPointerCanceled();
        _splitter.CancelDrag();
        _password.Clear();
        _ = Keyboard.Focus(null);
        _grid.ColumnDefinitions[0].Width = new(1, GridUnitType.Star);
        _grid.ColumnDefinitions[RightColumnIndex].Width = new(1, GridUnitType.Star);
        _ = LayoutGrid();
        _ = LayoutControl(_repeat);
        _ = LayoutControl(_password);
        _dispatcher.Pump();
    }

    /// <summary>Starts only the standalone timer.</summary>
    private void PrepareTimer()
    {
        PrepareInput();
        _timer.Start();
    }

    /// <summary>Prepares a retained known synthetic input whose layout and drawing use only its mask.</summary>
    private void PrepareMasked()
    {
        PrepareInput();
        _password.Password = SyntheticText;
        _ = LayoutControl(_password);
    }

    /// <summary>Advances exactly one virtual due interval and pumps the actual dispatcher.</summary>
    /// <returns>The number of delivered typed callbacks.</returns>
    private long TickTimer()
    {
        var before = _timerTicks;
        _clock.Advance(TimerCadenceTicks);
        _dispatcher.Pump();
        return _timerTicks - before;
    }

    /// <summary>Dispatches an immediate press, two actual timer repeats, and a canceling release.</summary>
    /// <returns>The number of routed clicks.</returns>
    private long RepeatGesture()
    {
        var before = _repeatClicks;
        _repeat.DispatchPointerPressed(Inside);
        _clock.Advance(RepeatDelayTicks);
        _dispatcher.Pump();
        _clock.Advance(RepeatIntervalTicks);
        _dispatcher.Pump();
        _repeat.DispatchPointerReleased(Inside);
        return _repeatClicks - before;
    }

    /// <summary>Completes one repeat gesture and a retained control layout.</summary>
    /// <returns>The number of routed clicks.</returns>
    private long RepeatGestureLayout()
    {
        var clicks = RepeatGesture();
        _ = LayoutControl(_repeat);
        return clicks;
    }

    /// <summary>Commits opposing drag gestures and lays out each result, restoring the original track widths.</summary>
    /// <returns>The number of complete committed gestures.</returns>
    private long DragSplitterPair()
    {
        DragSplitter(DragDistance);
        DragSplitter(-DragDistance);
        return GesturesPerDragOperation;
    }

    /// <summary>Dispatches one committed pointer resize and completes its retained grid layout.</summary>
    /// <param name="distance">The requested signed displacement.</param>
    private void DragSplitter(double distance)
    {
        _splitter.DispatchPointerPressed(new(PointerInset, PointerInset));
        _splitter.DispatchPointerMoved(new(PointerInset + distance, PointerInset));
        _splitter.DispatchPointerReleased(new(PointerInset + distance, PointerInset));
        _ = LayoutGrid();
    }

    /// <summary>Measures and arranges the retained grid and its content visuals.</summary>
    /// <returns>The observed grid width.</returns>
    private long LayoutGrid()
    {
        _grid.Measure(GridViewport);
        _grid.Arrange(GridBounds);
        return (long)_grid.RenderSize.Width;
    }

    /// <summary>Routes eight typed text events and clears the resulting mutable buffer.</summary>
    /// <returns>The number of password mutation notifications.</returns>
    private long TypeAndClear()
    {
        var before = _passwordChanges;
        TypeSyntheticInput();
        _password.Clear();
        return _passwordChanges - before;
    }

    /// <summary>Routes typed text, lays out only its mask, clears, and lays out the restored empty input.</summary>
    /// <returns>The number of password mutation notifications.</returns>
    private long TypeLayoutAndClear()
    {
        var before = _passwordChanges;
        TypeSyntheticInput();
        _ = LayoutControl(_password);
        _password.Clear();
        _ = LayoutControl(_password);
        return _passwordChanges - before;
    }

    /// <summary>Allocates and routes the same eight real text-event packets as a native typing sequence.</summary>
    private void TypeSyntheticInput()
    {
        foreach (var character in SyntheticCharacters)
        {
            _password.RaiseEvent(new TextCompositionEventArgs(character) { RoutedEvent = UIElement.TextInputEvent });
        }
    }

    /// <summary>Completes valid retained layout without reading or materializing the synthetic input.</summary>
    /// <returns>The observed control height.</returns>
    private long LayoutPassword() => LayoutControl(_password);

    /// <summary>Collects production masked drawing commands, including font measurement, without rasterizing.</summary>
    /// <returns>The number of generated commands.</returns>
    private long DrawPassword()
    {
        using var drawing = new DrawingRecorder();
        _password.RenderDrawing(drawing);
        return drawing.Commands.Count;
    }

    /// <summary>Validates delivery of exactly one due timer callback on the owning dispatcher.</summary>
    /// <param name="result">The measured operation result.</param>
    private void ValidateTimer(long result) => Require(result == 1 && _timer.IsEnabled && _dispatcher.CheckAccess(), "One real owner-thread timer tick per operation");

    /// <summary>Validates three clicks and complete gesture cleanup.</summary>
    /// <param name="result">The measured operation result.</param>
    private void ValidateRepeat(long result) => Require(result == ClicksPerGesture && !_repeat.IsPressed, "Repeat click count and release cleanup");

    /// <summary>Validates released repeat input and its completed retained layout.</summary>
    /// <param name="result">The measured operation result.</param>
    private void ValidateRepeatLayout(long result)
    {
        ValidateRepeat(result);
        Require(_repeat.IsMeasureValid && _repeat.IsArrangeValid, "Repeat retained layout");
    }

    /// <summary>Validates committed drag count and restoration of neighboring grid tracks within a subpixel tolerance.</summary>
    /// <param name="result">The measured operation result.</param>
    private void ValidateSplitter(long result)
    {
        Require(result == GesturesPerDragOperation && !_splitter.IsDragging, "Two complete opposing drag gestures");
        ValidateGridLayout((long)GridViewport.Width);
        var firstRestored = Math.Abs(_grid.ColumnDefinitions[0].ActualWidth - ColumnWidth) <= LayoutTolerance;
        var lastRestored = Math.Abs(_grid.ColumnDefinitions[RightColumnIndex].ActualWidth - ColumnWidth) <= LayoutTolerance;
        Require(firstRestored && lastRestored, "Neighbor track widths restored");
    }

    /// <summary>Validates the retained grid tree and fixed viewport.</summary>
    /// <param name="result">The measured operation result.</param>
    private void ValidateGridLayout(long result)
    {
        var retained = result == (long)GridViewport.Width && _grid.IsMeasureValid && _grid.IsArrangeValid && _grid.Children.Count == GridChildCount;
        Require(retained, "Retained grid tree and layout");
    }

    /// <summary>Validates typed mutation count and restored empty mutable storage outside the hot loop.</summary>
    /// <param name="result">The measured operation result.</param>
    private void ValidateTyping(long result)
    {
        using var secure = _password.SecurePassword;
        Require(result == ChangesPerTypingCycle && secure.Length == 0, "Typed packet changes and empty cleared state");
        using var drawing = new DrawingRecorder();
        _password.RenderDrawing(drawing);
        ValidateConcealedText(drawing.Commands, 0);
    }

    /// <summary>Validates retained masked layout while avoiding the plaintext Password getter.</summary>
    /// <param name="result">The measured operation result.</param>
    private void ValidateMaskedLayout(long result)
    {
        using var secure = _password.SecurePassword;
        var retained = result == (long)ControlViewport.Height && secure.Length == SyntheticText.Length && _password.IsMeasureValid && _password.IsArrangeValid;
        Require(retained, "Known-length concealed input and retained layout");
    }

    /// <summary>Checks that every retained formatted text command contains only mask characters.</summary>
    /// <param name="result">The measured drawing command count.</param>
    private void ValidateMaskedDrawing(long result)
    {
        using var drawing = new DrawingRecorder();
        _password.RenderDrawing(drawing);
        Require(result == drawing.Commands.Count, "Stable masked drawing command count");
        ValidateConcealedText(drawing.Commands, SyntheticText.Length);
    }

    /// <summary>Checks that masked drawing is present and every emitted character is the configured mask.</summary>
    /// <param name="commands">The collected production drawing commands.</param>
    /// <param name="expectedLength">The known mask length or zero after Clear.</param>
    private void ValidateConcealedText(IReadOnlyList<DrawCommand> commands, int expectedLength)
    {
        var textPresent = false;
        foreach (var command in commands)
        {
            if (command is not FormattedTextDrawCommand formatted)
            {
                continue;
            }

            textPresent = true;
            Require(formatted.Text.Text.Length == expectedLength, "Expected concealed run length");
            foreach (var character in formatted.Text.Text)
            {
                Require(character == _password.PasswordChar, "Retained text commands contain only masks");
            }
        }

        Require(textPresent, "Concealed drawing commands are present");
    }

    /// <summary>Counts a typed standalone timer event without allocating work inside the handler.</summary>
    /// <param name="sender">The timer.</param>
    /// <param name="args">The tick arguments.</param>
    private void OnTimerTick(object? sender, EventArgs args) => _timerTicks++;

    /// <summary>Counts the real routed click event.</summary>
    /// <param name="sender">The repeat button.</param>
    /// <param name="args">The routed click arguments.</param>
    private void OnRepeatClick(object? sender, RoutedEventArgs args) => _repeatClicks++;

    /// <summary>Counts mutations without accessing input contents.</summary>
    /// <param name="sender">The password box.</param>
    /// <param name="args">The routed mutation arguments.</param>
    private void OnPasswordChanged(object? sender, RoutedEventArgs args) => _passwordChanges++;
}
