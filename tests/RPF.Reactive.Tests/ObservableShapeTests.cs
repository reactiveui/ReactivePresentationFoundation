// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Printing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Input.Manipulations;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Microsoft.Windows.Themes;

namespace RPF.Reactive.Tests;

/// <summary>Checks the observables of handler shapes, interfaces and assemblies that earlier had none.</summary>
public sealed class ObservableShapeTests
{
    /// <summary>A keyboard message (WM_KEYDOWN).</summary>
    private const int KeyDown = 0x0100;

    /// <summary>A window handle.</summary>
    private const int Window = 0x1234;

    /// <summary>The first message parameter.</summary>
    private const int WordParameter = 7;

    /// <summary>The second message parameter.</summary>
    private const int LongParameter = 9;

    /// <summary>A copy count set on a print ticket.</summary>
    private const int Copies = 2;

    /// <summary>The name of the private method through which a hosted window's messages reach the hooks of an RPF host.</summary>
    private const string RouteMessage = "RouteMessage";

    /// <summary>The changed property of a print ticket.</summary>
    private static readonly string?[] ExpectedProperties = ["CopyCount"];

    /// <summary>The items of a collection view.</summary>
    private static readonly int[] Items = [1, 2, 3];

    /// <summary>A static event whose handler takes its arguments by reference is observed as a tuple of their values, and observing does not handle the message.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ReferenceArgumentsAreObservedAsATuple()
    {
        List<(MSG Msg, bool Handled)> filtered = [];
        List<(MSG Msg, bool Handled)> preprocessed = [];
        var handled = true;
        await OnUiThread(() =>
        {
            using var filter = ComponentDispatcher.ObserveThreadFilterMessage().Subscribe(filtered.Add);
            using var preprocess = ComponentDispatcher.ObserveThreadPreprocessMessage().Subscribe(preprocessed.Add);
            var message = new MSG { message = KeyDown, wParam = WordParameter };
            handled = ComponentDispatcher.RaiseThreadMessage(ref message);
        });

        await Assert.That(handled).IsFalse();
        await Assert.That(filtered.Count).IsEqualTo(1);
        await Assert.That(filtered[0].Msg.message).IsEqualTo(KeyDown);
        await Assert.That(filtered[0].Msg.wParam).IsEqualTo(WordParameter);
        await Assert.That(filtered[0].Handled).IsFalse();
        await Assert.That(preprocessed.Count).IsEqualTo(1);
    }

    /// <summary>An event whose handler returns a value is observed as a tuple of its arguments, and the observer's handler returns the default without handling the message.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ValueReturningHandlerIsObservedAndPassesTheMessageOn()
    {
        if (typeof(HwndHost).GetMethod(RouteMessage, BindingFlags.NonPublic | BindingFlags.Instance) is not { } route)
        {
            Skip.Test("Only the RPF host routes messages through a method a test can call; WPF needs a real window.");
            return;
        }

        List<(IntPtr Hwnd, int Msg, IntPtr WParam, IntPtr LParam, bool Handled)> messages = [];
        object? result = null;
        object?[] arguments = [(IntPtr)Window, KeyDown, (IntPtr)WordParameter, (IntPtr)LongParameter, false];
        await OnUiThread(() =>
        {
            var host = new EmptyHost();
            using var subscription = host.ObserveMessageHook().Subscribe(messages.Add);
            result = route.Invoke(host, arguments);
        });

        await Assert.That(messages.Count).IsEqualTo(1);
        await Assert.That(messages[0]).IsEqualTo(((IntPtr)Window, KeyDown, (IntPtr)WordParameter, (IntPtr)LongParameter, false));
        await Assert.That(result).IsEqualTo(IntPtr.Zero);
        await Assert.That((bool)arguments[4]!).IsFalse();
    }

    /// <summary>An event of an interface is observed through the interface.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task InterfaceEventsAreObservable()
    {
        var captures = 0;
        var currents = 0;
        await OnUiThread(() =>
        {
            var border = new Border();
            IInputElement element = border;
            var capture = element.ObserveLostMouseCapture().Subscribe(_ => captures++);
            border.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = UIElement.LostMouseCaptureEvent });
            capture.Dispose();
            border.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = UIElement.LostMouseCaptureEvent });

            var view = new CollectionView(Items);
            using var current = ObserveThroughInterface(view).Subscribe(_ => currents++);
            _ = view.MoveCurrentToNext();
        });

        await Assert.That(captures).IsEqualTo(1);
        await Assert.That(currents).IsEqualTo(1);
    }

    /// <summary>The events of ReachFramework are observable.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PrintTicketChangesAreObservable()
    {
        List<string?> names = [];
        await OnUiThread(() =>
        {
            var ticket = new PrintTicket();
            using var subscription = ticket.ObservePropertyChanged().Subscribe(args => names.Add(args.PropertyName));
            ticket.CopyCount = Copies;
        });

        await Assert.That(names).IsEquivalentTo(ExpectedProperties, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>The events of System.Windows.Input.Manipulations are observable.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ManipulationEventsAreObservable()
    {
        var starts = 0;
        await OnUiThread(() =>
        {
            var processor = new ManipulationProcessor2D(Manipulations2D.All);
            using var subscription = processor.ObserveStarted().Subscribe(_ => starts++);
            processor.ProcessManipulators(1, [new Manipulator2D(1, 0, 0)]);
        });

        await Assert.That(starts).IsEqualTo(1);
    }

    /// <summary>The properties of a theme assembly are observable through its companion package.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ThemePropertiesAreObservable()
    {
        List<ClassicBorderStyle> styles = [];
        await OnUiThread(() =>
        {
            var decorator = new ClassicBorderDecorator();
            using var subscription = decorator.ObserveBorderStyle().Subscribe(styles.Add);
            decorator.BorderStyle = ClassicBorderStyle.Sunken;
        });

        await Assert.That(styles).IsEquivalentTo([ClassicBorderStyle.Raised, ClassicBorderStyle.Sunken], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Recently added members, such as the download events of bitmaps and decoders, subscribe and detach.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RecentMembersSubscribeAndDetach()
    {
        var events = 0;
        await OnUiThread(() =>
        {
            var bitmap = new BitmapImage();
            IDisposable[] subscriptions =
            [
                bitmap.ObserveDownloadCompleted().Subscribe(_ => events++),
                bitmap.ObserveDownloadProgress().Subscribe(_ => events++),
                bitmap.ObserveDownloadFailed().Subscribe(_ => events++),
                bitmap.ObserveDecodeFailed().Subscribe(_ => events++),
                TextCompositionManager.ObserveTextInput(new Border()).Subscribe(_ => events++),
                new FlowDocumentReader().ObserveZoom().Subscribe(_ => events++),
            ];
            for (var index = 0; index < subscriptions.Length; index++)
            {
                subscriptions[index].Dispose();
            }
        });

        // Only the zoom observable reports a current value.
        await Assert.That(events).IsEqualTo(1);
    }

    /// <summary>Observes the current item changes of a collection view through its interface.</summary>
    /// <param name="view">The collection view.</param>
    /// <returns>The current item changes.</returns>
    private static IObservable<EventArgs> ObserveThroughInterface(ICollectionView view) => view.ObserveCurrentChanged();

    /// <summary>Runs an action on a new thread, which owns the elements it creates, and shuts its dispatcher down after.</summary>
    /// <param name="action">The action.</param>
    /// <returns>A task that completes when the action has run.</returns>
    private static Task OnUiThread(Action action)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                action();
                completion.SetResult();
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        })
        { IsBackground = true };
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return completion.Task;
    }

    /// <summary>A host without a window.</summary>
    private sealed class EmptyHost : HwndHost
    {
        /// <inheritdoc/>
        protected override HandleRef BuildWindowCore(HandleRef hwndParent) => new(this, IntPtr.Zero);

        /// <inheritdoc/>
        protected override void DestroyWindowCore(HandleRef hwnd) => _ = hwnd;
    }
}
