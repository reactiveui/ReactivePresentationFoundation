// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Tracks keyboard focus on the current UI thread.</summary>
public static partial class Keyboard
{
    /// <summary>Identifies the attached keyboard press event.</summary>
#nullable disable annotations
    public static readonly RoutedEvent KeyDownEvent = EventManager.RegisterRoutedEvent("KeyDown", RoutingStrategy.Bubble, typeof(KeyEventHandler), typeof(Keyboard));

    /// <summary>Identifies the attached keyboard release event.</summary>
    public static readonly RoutedEvent KeyUpEvent = EventManager.RegisterRoutedEvent("KeyUp", RoutingStrategy.Bubble, typeof(KeyEventHandler), typeof(Keyboard));

    /// <summary>Identifies the attached keyboard-focus acquisition event.</summary>
    public static readonly RoutedEvent GotKeyboardFocusEvent = EventManager.RegisterRoutedEvent(
        "GotKeyboardFocus",
        RoutingStrategy.Bubble,
        typeof(KeyboardFocusChangedEventHandler),
        typeof(Keyboard));

    /// <summary>Identifies the attached keyboard-focus loss event.</summary>
    public static readonly RoutedEvent LostKeyboardFocusEvent = EventManager.RegisterRoutedEvent(
        "LostKeyboardFocus",
        RoutingStrategy.Bubble,
        typeof(KeyboardFocusChangedEventHandler),
        typeof(Keyboard));

    /// <summary>Identifies the tunneling keyboard press event.</summary>
    public static readonly RoutedEvent PreviewKeyDownEvent = EventManager.RegisterRoutedEvent("PreviewKeyDown", RoutingStrategy.Tunnel, typeof(KeyEventHandler), typeof(Keyboard));

    /// <summary>Identifies the tunneling keyboard release event.</summary>
    public static readonly RoutedEvent PreviewKeyUpEvent = EventManager.RegisterRoutedEvent("PreviewKeyUp", RoutingStrategy.Tunnel, typeof(KeyEventHandler), typeof(Keyboard));

    /// <summary>Identifies the tunneling keyboard-focus acquisition event.</summary>
    public static readonly RoutedEvent PreviewGotKeyboardFocusEvent = EventManager.RegisterRoutedEvent(
        "PreviewGotKeyboardFocus",
        RoutingStrategy.Tunnel,
        typeof(KeyboardFocusChangedEventHandler),
        typeof(Keyboard));

    /// <summary>Identifies the tunneling keyboard-focus loss event.</summary>
    public static readonly RoutedEvent PreviewLostKeyboardFocusEvent = EventManager.RegisterRoutedEvent(
        "PreviewLostKeyboardFocus",
        RoutingStrategy.Tunnel,
        typeof(KeyboardFocusChangedEventHandler),
        typeof(Keyboard));
#nullable restore annotations

    /// <summary>Stores the focused element for each UI thread.</summary>
    [ThreadStatic]
    private static IInputElement? _focusedElement;

    /// <summary>Distinguishes a focus request from requests made by its callbacks.</summary>
    [ThreadStatic]
    private static ulong _focusGeneration;

    /// <summary>Identifies the selected request whose routed acquisition has begun.</summary>
    [ThreadStatic]
    private static ulong _acquiredFocusGeneration;

    /// <summary>Coalesces eligibility changes without retaining the affected element.</summary>
    [ThreadStatic]
    private static Threading.DispatcherOperation? _focusReevaluationOperation;

    /// <summary>Blocks a removed subtree only during its active detach callbacks.</summary>
    [ThreadStatic]
    private static List<ScopeFrame>? _detachedFocusFrames;

    /// <summary>Distinguishes reused stack positions from previously disposed scope copies.</summary>
    [ThreadStatic]
    private static ulong _detachedScopeGeneration;

    /// <summary>Stores the most recent modifiers delivered on each UI thread.</summary>
    [ThreadStatic]
    private static ModifierKeys _modifiers;

    /// <summary>Stores the managed keyboard device for each UI thread.</summary>
    [ThreadStatic]
    private static KeyboardDevice? _primaryDevice;

    /// <summary>Tracks whether the most recently observed input was keyboard input.</summary>
    [ThreadStatic]
    private static bool _mostRecentInputWasKeyboard;

    /// <summary>Occurs when pointer input becomes the most recent input modality, on the thread that received it.</summary>
    internal static event EventHandler? PointerInputDetected;

    /// <summary>Gets the element with keyboard focus.</summary>
#nullable disable annotations
    public static IInputElement FocusedElement => _focusedElement;
#nullable restore annotations

    /// <summary>Gets the modifiers held during the latest keyboard input.</summary>
    public static ModifierKeys Modifiers => _modifiers;

    /// <summary>Gets the managed primary keyboard device.</summary>
    public static KeyboardDevice PrimaryDevice => _primaryDevice ??= new PortableKeyboardDevice();

    /// <summary>Gets whether keyboard input most recently established the focus-cue modality.</summary>
    internal static bool MostRecentInputWasKeyboard => _mostRecentInputWasKeyboard;

    /// <summary>Moves keyboard focus to an element, or clears focus.</summary>
    /// <remarks>Callers compiled against the former UIElement-only signature must be rebuilt against this IInputElement contract.</remarks>
    /// <param name="element">The new focused element.</param>
    /// <returns>The focused element after the request.</returns>
#nullable disable annotations
    public static IInputElement Focus(IInputElement element)
#nullable restore annotations
        => Focus(element, out _);

    /// <summary>Requests focus and reports whether the target was initially eligible.</summary>
    /// <param name="element">The requested target, or null to clear focus.</param>
    /// <param name="accepted">Whether the request passed initial target validation.</param>
    /// <returns>The focused element after callbacks complete.</returns>
    internal static IInputElement? Focus(IInputElement? element, out bool accepted)
    {
        if (element is not null)
        {
            element = FocusManager.ResolveFocusTarget(element);
        }

        accepted = ValidateFocusTarget(element);
        if (!accepted || ReferenceEquals(_focusedElement, element))
        {
            return _focusedElement!;
        }

        var previous = _focusedElement;
        var previousAcquired = _acquiredFocusGeneration == _focusGeneration;
        var generation = ++_focusGeneration;
        _focusedElement = element;
        InputLanguageManager.Current.Focus(element as DependencyObject, previous as DependencyObject);
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        if (!TransferFocus(previous, previousAcquired, element, generation, ref failure))
        {
            ClearUnacquiredFocus(element, generation, ref failure);
        }

        if (!ReferenceEquals(previous, _focusedElement))
        {
            CommandManager.InvalidateRequerySuggested();
            NotifyFocusChanged(ref failure);
        }

        failure?.Throw();
        return _focusedElement!;
    }

    /// <summary>Updates the modifiers before delivering input.</summary>
    /// <param name="modifiers">The current input modifiers.</param>
    internal static void UpdateModifiers(ModifierKeys modifiers) => _modifiers = modifiers;

    /// <summary>Marks routed key input as the current input modality.</summary>
    internal static void NotifyKeyboardInput()
    {
        _mostRecentInputWasKeyboard = true;
        InvalidateFocusedVisual();
    }

    /// <summary>Marks pointer input as the current input modality.</summary>
    internal static void NotifyPointerInput()
    {
        _mostRecentInputWasKeyboard = false;
        InvalidateFocusedVisual();
        PointerInputDetected?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>Checks focus eligibility through enabled visual ancestors.</summary>
    /// <param name="element">The candidate element.</param>
    /// <returns>Whether it can receive keyboard focus.</returns>
    internal static bool CanFocus(IInputElement element)
    {
        if (!element.Focusable)
        {
            return false;
        }

        Media.Visual? visual = element as UIElement;
        if (element is ContentElement content && !TryGetContentVisual(content, true, out visual))
        {
            return false;
        }

        if (element is UIElement3D element3D && !TryGetVisual3DHost(element3D, true, out visual))
        {
            return false;
        }

        for (var current = visual; current is not null; current = current.ParentVisual)
        {
            current.VerifyAccess();
            if (current is UIElement { IsEnabled: false } or UIElement { Visibility: not Visibility.Visible } || IsDetachedFocusSuppressed(current))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Resolves the visual host of visual or nonvisual input without following logical parents.</summary>
    /// <param name="element">The input element whose visual host is requested.</param>
    /// <returns>The element itself when visual, or its first visual content parent.</returns>
    internal static Media.Visual? GetContainingVisual(IInputElement? element)
    {
        if (element is ContentElement content)
        {
            _ = TryGetContentVisual(content, false, out var visual);
            return visual;
        }

        if (element is UIElement3D element3D)
        {
            _ = TryGetVisual3DHost(element3D, false, out var host);
            return host;
        }

        var result = element as UIElement;
        result?.VerifyAccess();
        return result;
    }

    /// <summary>Queues one input-priority check of the current focus after eligibility changes.</summary>
    internal static void ScheduleFocusReevaluation()
    {
        if (_focusedElement is not DependencyObject current || _focusReevaluationOperation?.Status == Threading.DispatcherOperationStatus.Pending)
        {
            return;
        }

        var dispatcher = current.Dispatcher;
        _focusReevaluationOperation = dispatcher.Schedule(ReevaluateFocusEligibility, Threading.DispatcherPriority.Input, dispatcher.Timestamp, observeFailure: true);
    }

    /// <summary>Immediately releases focus invalidated by a committed parent change.</summary>
    internal static void ReevaluateFocus()
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        ClearIneligibleFocus(ref failure);
        failure?.Throw();
    }

    /// <summary>Prevents detach callbacks from restoring focus to a still-removed subtree.</summary>
    /// <param name="root">The visual or content root whose parent association is changing.</param>
    /// <returns>The scope that restores the previous detach context on disposal.</returns>
    internal static DetachedFocusScope BeginDetachedFocusCancellation(DependencyObject root)
    {
        root.VerifyAccess();
        var frames = _detachedFocusFrames ??= [];
        var depth = frames.Count;
        var generation = ++_detachedScopeGeneration;
        frames.Add(new(root, generation));
        return new(depth, generation, Environment.CurrentManagedThreadId);
    }

    /// <summary>Repairs the current focus using eligibility and ancestry at dispatcher execution time.</summary>
    private static void ReevaluateFocusEligibility()
    {
        _focusReevaluationOperation = null;
        var focused = _focusedElement;
        var generation = _focusGeneration;
        if (focused is null || CanFocus(focused))
        {
            return;
        }

        var ancestor = FindFocusableAncestor(focused);
        if (_focusGeneration != generation || !ReferenceEquals(_focusedElement, focused))
        {
            return;
        }

        _ = Focus(ancestor!);
    }

    /// <summary>Finds the nearest eligible content or visual ancestor of an invalid focus target.</summary>
    /// <param name="element">The current focus target.</param>
    /// <returns>The nearest ancestor that can receive focus, or null.</returns>
    private static IInputElement? FindFocusableAncestor(IInputElement element)
    {
        DependencyObject? current = (DependencyObject)element;
        var visited = new HashSet<DependencyObject>(ReferenceEqualityComparer.Instance);
        while (current is not null && visited.Add(current))
        {
            current = current switch
            {
                ContentElement content => ContentOperations.GetParent(content),
                Media.Media3D.Visual3D visual3D => visual3D.Parent3D,
                _ => (current as Media.Visual)?.ParentVisual,
            };
            if (current is IInputElement candidate && CanFocus(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Validates the supported target and dispatcher before checking focus eligibility.</summary>
    /// <param name="element">The requested target, or null to clear focus.</param>
    /// <returns>Whether the target can enter a focus transition.</returns>
    private static bool ValidateFocusTarget(IInputElement? element)
    {
        if (element is not null and not UIElement and not ContentElement and not UIElement3D)
        {
            throw new ArgumentException("Keyboard focus requires a UIElement or ContentElement.", nameof(element));
        }

        ((DependencyObject?)element)?.VerifyAccess();
        ((DependencyObject?)_focusedElement)?.VerifyAccess();
        return element is null || CanFocus(element);
    }

    /// <summary>Completes a focus transfer or restores a previous state whose loss publication was denied.</summary>
    /// <param name="previous">The previously selected element.</param>
    /// <param name="previousAcquired">Whether its routed acquisition began before this request.</param>
    /// <param name="element">The pending focus target.</param>
    /// <param name="generation">The request that owns the transition.</param>
    /// <param name="failure">The first callback failure.</param>
    /// <returns>Whether persistent loss denial aborted this transfer.</returns>
    private static bool TransferFocus(IInputElement? previous, bool previousAcquired, IInputElement? element, ulong generation, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            PublishFocus(previous, false, generation, ref failure);
            if (previous is not null && GetPublishedKeyboardFocus(previous) && _focusGeneration == generation && ReferenceEquals(_focusedElement, element))
            {
                // A persistently denied property write cannot transfer focus without
                // leaving two elements focused. Retain the previous selection even
                // if its eligibility changed, and report the original failure.
                _focusedElement = previous;
                _focusGeneration++;
                if (previousAcquired)
                {
                    _acquiredFocusGeneration = _focusGeneration;
                }
                else
                {
                    // A nested request can fail while the previous element is
                    // still publishing its acquisition. Its original request
                    // is now obsolete, so finish that acquisition here.
                    CompleteFocusRequest(null, previous, _focusGeneration, ref failure);
                }

                return true;
            }

            // WPF publishes both IsKeyboardFocused values before routed Lost/Got.
            // The generation checks still let callbacks supersede a pending request.
            if (element is not null && IsCurrentNotification(element, true, generation) && CanFocus(element))
            {
                PublishFocus(element, true, generation, ref failure);
            }

            if (previousAcquired)
            {
                NotifyFocus(previous, false, previous, element, generation, ref failure);
            }

            CompleteFocusRequest(previous, element, generation, ref failure);
        }
        catch (Exception exception)
        {
            PreserveFailure(exception, ref failure);
        }

        return false;
    }

    /// <summary>Clears a pending target when its focus state could not be published.</summary>
    /// <param name="element">The originally requested target.</param>
    /// <param name="generation">The request that owns the pending target.</param>
    /// <param name="failure">The first callback failure.</param>
    private static void ClearUnacquiredFocus(IInputElement? element, ulong generation, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            // Once acquisition starts, eligibility changes from its routed callbacks
            // belong to the queued input-priority reevaluation, like later mutations.
            if (element is not null && IsCurrentNotification(element, true, generation) &&
                (!GetPublishedKeyboardFocus(element) || (_acquiredFocusGeneration != generation && !CanFocus(element))) && IsCurrentNotification(element, true, generation))
            {
                _ = Focus(null);
            }
        }
        catch (Exception exception)
        {
            PreserveFailure(exception, ref failure);
        }
    }

    /// <summary>Checks a content prefix for cycles, dispatcher ownership and optional eligibility.</summary>
    /// <param name="element">The first content element.</param>
    /// <param name="checkEligibility">Whether disabled and detached content excludes focus.</param>
    /// <param name="visual">The first visual input parent, when present.</param>
    /// <returns>Whether the prefix terminates at a supported parent or has no parent.</returns>
    private static bool TryGetContentVisual(ContentElement element, bool checkEligibility, out Media.Visual? visual)
    {
        visual = null;
        var visited = new HashSet<DependencyObject>(ReferenceEqualityComparer.Instance);
        DependencyObject? current = element;
        while (current is ContentElement content)
        {
            current.VerifyAccess();
            if (!visited.Add(current) || (checkEligibility && (!content.IsEnabled || IsDetachedFocusSuppressed(content))))
            {
                return false;
            }

            current = ContentOperations.GetParent(content);
        }

        current?.VerifyAccess();
        visual = current as UIElement;
        return current is null or UIElement;
    }

    /// <summary>Walks a three-dimensional prefix to the two-dimensional host visual.</summary>
    /// <param name="element">The three-dimensional element.</param>
    /// <param name="checkEligibility">Whether disabled and hidden ancestors exclude focus.</param>
    /// <param name="visual">The first two-dimensional visual parent, when present.</param>
    /// <returns>Whether the prefix is eligible.</returns>
    private static bool TryGetVisual3DHost(UIElement3D element, bool checkEligibility, out Media.Visual? visual)
    {
        visual = null;
        DependencyObject? current = element;
        while (current is Media.Media3D.Visual3D visual3D)
        {
            current.VerifyAccess();
            if (checkEligibility && visual3D is UIElement3D { IsEnabled: false } or UIElement3D { Visibility: not Visibility.Visible })
            {
                return false;
            }

            current = visual3D.Parent3D;
        }

        visual = current as Media.Visual;
        return true;
    }

    /// <summary>Checks whether an ancestor remains removed within an active cleanup scope.</summary>
    /// <param name="element">The candidate ancestor.</param>
    /// <returns>Whether detach cleanup currently excludes this ancestor.</returns>
    private static bool IsDetachedFocusSuppressed(DependencyObject element)
    {
        var frames = _detachedFocusFrames;
        if (frames is null)
        {
            return false;
        }

        for (var index = frames.Count - 1; index >= 0; index--)
        {
            var root = frames[index].Root;
            if (ReferenceEquals(root, element) && (root is ContentElement content ? ContentOperations.GetParent(content) is null : ((Media.Visual)root).ParentVisual is null))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Publishes a property change while the request still owns the affected state.</summary>
    /// <param name="element">The affected element.</param>
    /// <param name="focused">The new focus state.</param>
    /// <param name="generation">The request that owns the publication.</param>
    /// <param name="failure">The first callback failure, preserved through cleanup.</param>
    private static void PublishFocus(IInputElement? element, bool focused, ulong generation, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (element is null || GetPublishedKeyboardFocus(element) == focused || !IsCurrentNotification(element, focused, generation))
        {
            return;
        }

        PublishFocusWithRecovery(element, focused, generation, ref failure);
    }

    /// <summary>Delivers a routed notification after both focus properties were published.</summary>
    /// <param name="element">The affected element.</param>
    /// <param name="focused">The new focus state.</param>
    /// <param name="oldFocus">The previous keyboard focus target.</param>
    /// <param name="newFocus">The requested keyboard focus target.</param>
    /// <param name="generation">The request that owns the notification.</param>
    /// <param name="failure">The first callback failure, preserved through cleanup.</param>
    private static void NotifyFocus(
        IInputElement? element,
        bool focused,
        IInputElement? oldFocus,
        IInputElement? newFocus,
        ulong generation,
        ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (element is null || !CanContinueNotification(element, focused, generation))
        {
            return;
        }

        try
        {
            element.RaiseEvent(new KeyboardFocusChangedEventArgs(PrimaryDevice, Environment.TickCount, oldFocus, newFocus)
            {
                RoutedEvent = focused ? PreviewGotKeyboardFocusEvent : PreviewLostKeyboardFocusEvent,
            });
            if (CanContinueNotification(element, focused, generation))
            {
                if (focused)
                {
                    // A redirect inside Got must publish Lost; a redirect or
                    // eligibility change during PreviewGot has not acquired focus.
                    _acquiredFocusGeneration = generation;
                }

                element.RaiseEvent(new KeyboardFocusChangedEventArgs(PrimaryDevice, Environment.TickCount, oldFocus, newFocus)
                {
                    RoutedEvent = focused ? UIElement.GotKeyboardFocusEvent : UIElement.LostKeyboardFocusEvent,
                });
            }
        }
        catch (Exception exception)
        {
            PreserveFailure(exception, ref failure);
        }

        if (!CanContinueNotification(element, focused, generation))
        {
            return;
        }

        try
        {
            if (element is UIElement visual)
            {
                visual.InvalidateRenderOnly();
            }
        }
        catch (Exception exception)
        {
            PreserveFailure(exception, ref failure);
        }
    }

    /// <summary>Retries a failed loss publication once while its request still owns the state.</summary>
    /// <param name="element">The supported input element.</param>
    /// <param name="focused">Whether the element is acquiring focus.</param>
    /// <param name="generation">The request that owns the publication.</param>
    /// <param name="failure">The first callback failure.</param>
    private static void PublishFocusWithRecovery(IInputElement element, bool focused, ulong generation, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (PublishFocusState(element, ref failure) || focused ||
            !IsCurrentNotification(element, false, generation) || !GetPublishedKeyboardFocus(element) || !IsCurrentNotification(element, false, generation))
        {
            return;
        }

        // A single retry reconciles a one-shot prepublication failure. Persistent
        // denial is handled by aborting this transfer, never by unbounded retry.
        _ = PublishFocusState(element, ref failure);
    }

    /// <summary>Attempts one focus-property publication while retaining the original failure.</summary>
    /// <param name="element">The supported input element.</param>
    /// <param name="failure">The first callback failure.</param>
    /// <returns>Whether the publication completed without throwing.</returns>
    private static bool PublishFocusState(IInputElement element, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            if (element is ContentElement content)
            {
                content.UpdateKeyboardFocused();
            }
            else if (element is UIElement3D element3D)
            {
                element3D.UpdateKeyboardFocused();
            }
            else
            {
                ((UIElement)element).UpdateKeyboardFocused();
            }

            return true;
        }
        catch (Exception exception)
        {
            PreserveFailure(exception, ref failure);
            return false;
        }
    }

    /// <summary>Acquires the requested focus only when loss callbacks preserved the request.</summary>
    /// <param name="oldFocus">The previous keyboard focus target.</param>
    /// <param name="element">The requested focus target.</param>
    /// <param name="generation">The request that owns the transition.</param>
    /// <param name="failure">The first callback failure.</param>
    private static void CompleteFocusRequest(
        IInputElement? oldFocus,
        IInputElement? element,
        ulong generation,
        ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (_focusGeneration != generation || !ReferenceEquals(_focusedElement, element))
        {
            return;
        }

        if (element is not null && !CanFocus(element))
        {
            return;
        }

        NotifyFocus(element, true, oldFocus, element, generation, ref failure);
        if (element is null && oldFocus is not null && !CanFocus(oldFocus))
        {
            FocusManager.ClearInvalidatedFocus(oldFocus);
            return;
        }

        SynchronizeLogicalFocus(element, generation);
    }

    /// <summary>Synchronizes logical focus only after the request survives its callbacks.</summary>
    /// <param name="element">The requested target.</param>
    /// <param name="generation">The owning focus generation.</param>
    private static void SynchronizeLogicalFocus(IInputElement? element, ulong generation)
    {
        if (_focusGeneration != generation || !ReferenceEquals(_focusedElement, element) || element is null || !GetPublishedKeyboardFocus(element) ||
            _focusGeneration != generation || !ReferenceEquals(_focusedElement, element))
        {
            return;
        }

        FocusManager.SynchronizeKeyboardFocus(element);
    }

    /// <summary>Invalidates the current visual cue after the input modality changes.</summary>
    private static void InvalidateFocusedVisual()
    {
        if (GetContainingVisual(_focusedElement) is not UIElement visual)
        {
            return;
        }

        visual.InvalidateRenderOnly();
    }

    /// <summary>Clears a still-current target invalidated by any focus callback.</summary>
    /// <param name="failure">The first callback failure, retained through cleanup.</param>
    private static void ClearIneligibleFocus(ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        var current = _focusedElement;
        if (current is null)
        {
            return;
        }

        var generation = _focusGeneration;
        var eligible = false;
        try
        {
            eligible = CanFocus(current);
        }
        catch (Exception exception)
        {
            PreserveFailure(exception, ref failure);
        }

        if (eligible || _focusGeneration != generation || !ReferenceEquals(_focusedElement, current))
        {
            return;
        }

        try
        {
            _ = Focus(null);
        }
        catch (Exception exception)
        {
            PreserveFailure(exception, ref failure);
        }
    }

    /// <summary>Rechecks both the selected target and its committed property after callbacks.</summary>
    /// <param name="element">The element receiving focus notification.</param>
    /// <param name="focused">Whether it is acquiring focus.</param>
    /// <param name="generation">The request that owns the notification.</param>
    /// <returns>Whether another notification phase is still valid.</returns>
    private static bool CanContinueNotification(IInputElement element, bool focused, ulong generation) =>
        IsCurrentNotification(element, focused, generation) && GetPublishedKeyboardFocus(element) == focused && (!focused || CanFocus(element)) && IsCurrentNotification(element, focused, generation);

    /// <summary>Reads the published focus seed independently of the current keyboard identity.</summary>
    /// <param name="element">The supported input element.</param>
    /// <returns>Whether its focus dependency property has been published as true.</returns>
    private static bool GetPublishedKeyboardFocus(IInputElement element) =>
        (bool)((DependencyObject)element).GetValue(UIElement.IsKeyboardFocusedProperty)!;

    /// <summary>Keeps the first exception while allowing later state cleanup to finish.</summary>
    /// <param name="exception">The most recent callback failure.</param>
    /// <param name="failure">The first captured callback failure.</param>
    private static void PreserveFailure(Exception exception, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure) =>
        failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);

    /// <summary>Checks that callbacks have not replaced or reversed this transition.</summary>
    /// <param name="element">The element receiving the notification.</param>
    /// <param name="focused">Whether the element is acquiring focus.</param>
    /// <param name="generation">The request that owns the notification.</param>
    /// <returns>Whether this request still owns the element's focus change.</returns>
    private static bool IsCurrentNotification(IInputElement element, bool focused, ulong generation) =>
        _focusGeneration == generation && ReferenceEquals(_focusedElement, element) == focused;

    /// <summary>Identifies one cleanup frame without allocating or retaining its root.</summary>
    internal readonly record struct DetachedFocusScope : IDisposable
    {
        /// <summary>The insertion stamp distinguishing reused stack positions.</summary>
        private readonly ulong _generation;

        /// <summary>The position of this scope's frame.</summary>
        private readonly int _depth;

        /// <summary>The managed thread that owns this scope's frame stack.</summary>
        private readonly int _ownerThread;

        /// <summary>Initializes a new instance of the <see cref="DetachedFocusScope"/> struct.</summary>
        /// <param name="depth">The position of this scope's frame.</param>
        /// <param name="generation">The unique stamp assigned to this stack insertion.</param>
        /// <param name="ownerThread">The thread whose frame stack owns this token.</param>
        internal DetachedFocusScope(int depth, ulong generation, int ownerThread)
        {
            _generation = generation;
            _depth = depth;
            _ownerThread = ownerThread;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_ownerThread != Environment.CurrentManagedThreadId)
            {
                return;
            }

            var frames = _detachedFocusFrames;
            if (frames is null || frames.Count != _depth + 1)
            {
                return;
            }

            if (frames[_depth].Generation != _generation)
            {
                return;
            }

            // List clears the removed slot because ScopeFrame contains a root
            // reference. Keeping capacity warm cannot retain a removed subtree.
            frames.RemoveAt(_depth);
        }
    }

    /// <summary>Retains a removed subtree only while its cleanup frame is active.</summary>
    /// <param name="Root">The root whose focus is temporarily excluded while removed.</param>
    /// <param name="Generation">The insertion stamp distinguishing reused stack positions.</param>
    private readonly record struct ScopeFrame(DependencyObject Root, ulong Generation);
}
