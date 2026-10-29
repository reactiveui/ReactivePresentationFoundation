// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks WPF delegate validation before routed-event store mutations.</summary>
/// <remarks>
/// Expected behavior follows dotnet/wpf UIElement.AddHandler/RemoveHandler and
/// RoutedEvent.IsLegalHandler: accept exactly the registered delegate type or
/// RoutedEventHandler, after null validation and before store access. The concrete
/// EventHandler overload is an RPF extension; these tests explicitly pass Delegate.
/// Native WPF runtime comparison remains unverified.
/// </remarks>
[NotInParallel]
public sealed class UIElementIsVisibleParityRoutedHandlerTests
{
    /// <summary>The event parameter validated before the handler.</summary>
    private const string RoutedEventParameterName = "routedEvent";

    /// <summary>The handler parameter used for null validation.</summary>
    private const string HandlerParameterName = "handler";

    /// <summary>The ordered calls from exact and fallback handlers.</summary>
    private const string ExactAndFallbackCalls = "typed,fallback";

    /// <summary>Selects a distinct delegate with the same parameter types.</summary>
    private const int SameSignatureHandler = 0;

    /// <summary>Selects the RPF compatibility delegate passed as Delegate.</summary>
    private const int CompatibilityHandler = 1;

    /// <summary>Selects the known key-event delegate.</summary>
    private const int KeyHandler = 2;

    /// <summary>Selects the known wheel-event delegate.</summary>
    private const int WheelHandler = 3;

    /// <summary>Selects the known text-input delegate.</summary>
    private const int TextHandler = 4;

    /// <summary>A direct event with an exact custom handler type.</summary>
    private static readonly RoutedEvent TypedEvent = EventManager.RegisterRoutedEvent(
        "IsVisibleParityExactHandler",
        RoutingStrategy.Direct,
        typeof(ExactEventHandler),
        typeof(UIElementIsVisibleParityRoutedHandlerTests));

    /// <summary>The custom delegate required by the registered event.</summary>
    /// <param name="sender">The route element.</param>
    /// <param name="args">The routed event data.</param>
    private delegate void ExactEventHandler(object sender, RoutedEventArgs args);

    /// <summary>A distinct delegate that shares the registered handler signature.</summary>
    /// <param name="sender">The route element.</param>
    /// <param name="args">The routed event data.</param>
    private delegate void SameSignatureEventHandler(object sender, RoutedEventArgs args);

    /// <summary>Both add overloads reject wrong types before creating a shared store.</summary>
    /// <param name="handlerKind">The invalid delegate type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(SameSignatureHandler)]
    [Arguments(CompatibilityHandler)]
    [Arguments(KeyHandler)]
    [Arguments(WheelHandler)]
    [Arguments(TextHandler)]
    public async Task InvalidAddDoesNotAllocateSharedStore(int handlerKind)
    {
        var element = new UIElement();
        var handler = CreateInvalidHandler(handlerKind);
        await Assert.That(() => element.AddHandler(TypedEvent, handler)).Throws<ArgumentException>();
        element.IsVisibleChanged -= null!;
        await Assert.That(() => element.AddHandler(TypedEvent, handler, false)).Throws<ArgumentException>();
        element.IsVisibleChanged -= null!;
        await Assert.That(() => element.AddHandler(TypedEvent, handler, true)).Throws<ArgumentException>();
        element.IsVisibleChanged -= null!;
    }

    /// <summary>Removal rejects a wrong type even without an allocated event store.</summary>
    /// <param name="handlerKind">The invalid delegate type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(SameSignatureHandler)]
    [Arguments(CompatibilityHandler)]
    [Arguments(KeyHandler)]
    [Arguments(WheelHandler)]
    [Arguments(TextHandler)]
    public async Task InvalidRemovalOnFreshElementStillValidatesHandlerType(int handlerKind)
    {
        var element = new UIElement();
        var handler = CreateInvalidHandler(handlerKind);
        await Assert.That(() => element.RemoveHandler(TypedEvent, handler)).Throws<ArgumentException>();
        element.IsVisibleChanged -= null!;
    }

    /// <summary>Failed routed operations preserve an empty store left by a failed CLR add.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidOperationsDoNotReclaimExistingEmptySharedStore()
    {
        var element = new UIElement();
        Delegate invalid = new SameSignatureEventHandler(RecordTyped);
        await Assert.That(() => element.IsVisibleChanged += null!).Throws<ArgumentNullException>();
        await Assert.That(() => element.AddHandler(TypedEvent, invalid)).Throws<ArgumentException>();
        await Assert.That(() => element.IsVisibleChanged -= null!).Throws<ArgumentNullException>();
        await Assert.That(() => element.AddHandler(TypedEvent, invalid, true)).Throws<ArgumentException>();
        await Assert.That(() => element.IsVisibleChanged -= null!).Throws<ArgumentNullException>();
        await Assert.That(() => element.RemoveHandler(TypedEvent, invalid)).Throws<ArgumentException>();
        await Assert.That(() => element.IsVisibleChanged -= null!).Throws<ArgumentNullException>();
        Delegate absent = new ExactEventHandler(RecordTyped);
        element.RemoveHandler(TypedEvent, absent);
        element.IsVisibleChanged -= null!;
    }

    /// <summary>Exact and fallback handlers remain ordered, with duplicates intact after rejection.</summary>
    /// <param name="handlerKind">The rejected delegate type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(SameSignatureHandler)]
    [Arguments(CompatibilityHandler)]
    [Arguments(KeyHandler)]
    [Arguments(WheelHandler)]
    [Arguments(TextHandler)]
    public async Task InvalidOperationsPreserveExistingRegistrationsAndDuplicates(int handlerKind)
    {
        var element = new UIElement();
        Delegate exact = new ExactEventHandler(RecordTyped);
        Delegate fallback = new RoutedEventHandler(RecordFallback);
        var invalid = CreateInvalidHandler(handlerKind);
        element.AddHandler(TypedEvent, exact);
        element.AddHandler(TypedEvent, fallback, false);
        element.AddHandler(TypedEvent, exact, true);
        await Assert.That(() => element.AddHandler(TypedEvent, invalid)).Throws<ArgumentException>();
        await Assert.That(() => element.AddHandler(TypedEvent, invalid, true)).Throws<ArgumentException>();
        await Assert.That(() => element.RemoveHandler(TypedEvent, invalid)).Throws<ArgumentException>();
        var beforeRemoval = new RecordingEventArgs();
        element.RaiseEvent(beforeRemoval);
        await Assert.That(string.Join(",", beforeRemoval.Calls)).IsEqualTo("typed,fallback,typed");
        element.RemoveHandler(TypedEvent, exact);
        var afterRemoval = new RecordingEventArgs();
        element.RaiseEvent(afterRemoval);
        await Assert.That(string.Join(",", afterRemoval.Calls)).IsEqualTo(ExactAndFallbackCalls);
        element.RemoveHandler(TypedEvent, exact);
        await Assert.That(() => element.IsVisibleChanged -= null!).Throws<ArgumentNullException>();
        element.RemoveHandler(TypedEvent, fallback);
        element.IsVisibleChanged -= null!;
    }

    /// <summary>The default add overload accepts both exact and fallback delegates.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultAddAcceptsExactAndFallbackDelegates()
    {
        var element = new UIElement();
        Delegate exact = new ExactEventHandler(RecordTyped);
        Delegate fallback = new RoutedEventHandler(RecordFallback);
        element.AddHandler(TypedEvent, exact);
        element.AddHandler(TypedEvent, fallback);
        var args = new RecordingEventArgs();
        element.RaiseEvent(args);
        await Assert.That(string.Join(",", args.Calls)).IsEqualTo(ExactAndFallbackCalls);
        element.RemoveHandler(TypedEvent, exact);
        element.RemoveHandler(TypedEvent, fallback);
        element.IsVisibleChanged -= null!;
    }

    /// <summary>Both legal delegate types obey the handled-events option.</summary>
    /// <param name="handledEventsToo">Whether handled events should reach the handlers.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExactAndFallbackHandlersHonorHandledEventsToo(bool handledEventsToo)
    {
        var element = new UIElement();
        Delegate exact = new ExactEventHandler(RecordTyped);
        Delegate fallback = new RoutedEventHandler(RecordFallback);
        element.AddHandler(TypedEvent, exact, handledEventsToo);
        element.AddHandler(TypedEvent, fallback, handledEventsToo);
        var args = new RecordingEventArgs { Handled = true };
        element.RaiseEvent(args);
        await Assert.That(string.Join(",", args.Calls)).IsEqualTo(handledEventsToo ? ExactAndFallbackCalls : string.Empty);
        element.RemoveHandler(TypedEvent, exact);
        element.RemoveHandler(TypedEvent, fallback);
        element.IsVisibleChanged -= null!;
    }

    /// <summary>Event null validation precedes handler null and type validation for every overload.</summary>
    /// <param name="existingStore">Whether a visibility subscription already owns the shared store.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NullValidationPrecedesHandlerTypeValidationAndStoreAllocation(bool existingStore)
    {
        var element = new UIElement();
        DependencyPropertyChangedEventHandler visibility = static (_, _) => { };
        if (existingStore)
        {
            element.IsVisibleChanged += visibility;
        }

        Delegate invalid = new SameSignatureEventHandler(RecordTyped);
        Delegate missing = null!;
        await AssertNullEventValidationPrecedesHandlerValidation(element, invalid, missing);
        var addHandler = await Assert.That(() => element.AddHandler(TypedEvent, missing)).Throws<ArgumentNullException>();
        var addHandledHandler = await Assert.That(() => element.AddHandler(TypedEvent, missing, true)).Throws<ArgumentNullException>();
        var removeHandler = await Assert.That(() => element.RemoveHandler(TypedEvent, missing)).Throws<ArgumentNullException>();
        await Assert.That(addHandler?.ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That(addHandledHandler?.ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That(removeHandler?.ParamName).IsEqualTo(HandlerParameterName);
        if (existingStore)
        {
            await Assert.That(() => element.IsVisibleChanged -= null!).Throws<ArgumentNullException>();
            element.IsVisibleChanged -= visibility;
        }

        element.IsVisibleChanged -= null!;
    }

    /// <summary>Checks event null validation before missing or invalid handlers for every overload.</summary>
    /// <param name="element">The element whose event store must remain unchanged.</param>
    /// <param name="invalid">The handler with an incompatible delegate type.</param>
    /// <param name="missing">The null handler.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertNullEventValidationPrecedesHandlerValidation(UIElement element, Delegate invalid, Delegate missing)
    {
        var addBoth = await Assert.That(() => element.AddHandler(null!, missing)).Throws<ArgumentNullException>();
        var addInvalid = await Assert.That(() => element.AddHandler(null!, invalid)).Throws<ArgumentNullException>();
        var addHandledBoth = await Assert.That(() => element.AddHandler(null!, missing, true)).Throws<ArgumentNullException>();
        var addHandledInvalid = await Assert.That(() => element.AddHandler(null!, invalid, true)).Throws<ArgumentNullException>();
        var removeBoth = await Assert.That(() => element.RemoveHandler(null!, missing)).Throws<ArgumentNullException>();
        var removeInvalid = await Assert.That(() => element.RemoveHandler(null!, invalid)).Throws<ArgumentNullException>();
        await Assert.That(addBoth?.ParamName).IsEqualTo(RoutedEventParameterName);
        await Assert.That(addInvalid?.ParamName).IsEqualTo(RoutedEventParameterName);
        await Assert.That(addHandledBoth?.ParamName).IsEqualTo(RoutedEventParameterName);
        await Assert.That(addHandledInvalid?.ParamName).IsEqualTo(RoutedEventParameterName);
        await Assert.That(removeBoth?.ParamName).IsEqualTo(RoutedEventParameterName);
        await Assert.That(removeInvalid?.ParamName).IsEqualTo(RoutedEventParameterName);
    }

    /// <summary>Creates a delegate that is not legal for the custom typed event.</summary>
    /// <param name="handlerKind">The delegate type selector.</param>
    /// <returns>The invalid delegate.</returns>
    private static Delegate CreateInvalidHandler(int handlerKind) => handlerKind switch
    {
        SameSignatureHandler => new SameSignatureEventHandler(RecordTyped),
        CompatibilityHandler => new EventHandler<RoutedEventArgs>(RecordTyped),
        KeyHandler => new System.Windows.Input.KeyEventHandler(static (_, _) => { }),
        WheelHandler => new System.Windows.Input.MouseWheelEventHandler(static (_, _) => { }),
        TextHandler => new System.Windows.Input.TextCompositionEventHandler(static (_, _) => { }),
        _ => throw new ArgumentOutOfRangeException(nameof(handlerKind)),
    };

    /// <summary>Records invocation of the registered custom delegate.</summary>
    /// <param name="sender">The route element.</param>
    /// <param name="args">The recording event data.</param>
    private static void RecordTyped(object? sender, RoutedEventArgs args) => ((RecordingEventArgs)args).Calls.Add("typed");

    /// <summary>Records invocation of the universal routed-event delegate.</summary>
    /// <param name="sender">The route element.</param>
    /// <param name="args">The recording event data.</param>
    private static void RecordFallback(object? sender, RoutedEventArgs args) => ((RecordingEventArgs)args).Calls.Add("fallback");

    /// <summary>Collects route invocations without mutable static handler state.</summary>
    private sealed class RecordingEventArgs : RoutedEventArgs
    {
        /// <summary>Initializes a new instance of the <see cref="RecordingEventArgs"/> class.</summary>
        public RecordingEventArgs()
            : base(TypedEvent)
        {
        }

        /// <summary>Gets the ordered callbacks observed during this route.</summary>
        public List<string> Calls { get; } = [];
    }
}
