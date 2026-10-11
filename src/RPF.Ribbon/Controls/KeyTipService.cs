// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/KeyTipService.cs.
using System.Globalization;
using System.Windows.Controls.Ribbon;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Threading;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>
/// Enables and manages key tips: the small labels that appear over the controls of a window when the user presses Alt, each with the
/// keys to type to reach its control from the keyboard.
/// </summary>
public partial class KeyTipService
{
    /// <summary>Identifies the attached property for the key tip of an element.</summary>
    public static readonly DependencyProperty KeyTipProperty =
        DependencyProperty.RegisterAttached("KeyTip", typeof(string), typeof(KeyTipService), new FrameworkPropertyMetadata(null, OnKeyTipChanged));

    /// <summary>Identifies the attached property for whether an element is a key tip scope: its key tips are shown when its own key tip was typed.</summary>
    public static readonly DependencyProperty IsKeyTipScopeProperty =
        DependencyProperty.RegisterAttached("IsKeyTipScope", typeof(bool), typeof(KeyTipService), new FrameworkPropertyMetadata(false, OnIsKeyTipScopeChanged));

    /// <summary>Identifies the attached property for the style of the key tip control of an element.</summary>
    public static readonly DependencyProperty KeyTipStyleProperty =
        DependencyProperty.RegisterAttached("KeyTipStyle", typeof(Style), typeof(KeyTipService), new FrameworkPropertyMetadata((object)null));

    /// <summary>Identifies the routed event that is raised on an element when its key tip is about to be shown, to place or hide the key tip.</summary>
    public static readonly RoutedEvent ActivatingKeyTipEvent =
        EventManager.RegisterRoutedEvent("ActivatingKeyTip", RoutingStrategy.Bubble, typeof(ActivatingKeyTipEventHandler), typeof(KeyTipService));

    /// <summary>Identifies the routed event that tunnels to an element when its key tip was typed.</summary>
    public static readonly RoutedEvent PreviewKeyTipAccessedEvent =
        EventManager.RegisterRoutedEvent("PreviewKeyTipAccessed", RoutingStrategy.Tunnel, typeof(KeyTipAccessedEventHandler), typeof(KeyTipService));

    /// <summary>Identifies the routed event that bubbles from an element when its key tip was typed.</summary>
    public static readonly RoutedEvent KeyTipAccessedEvent =
        EventManager.RegisterRoutedEvent("KeyTipAccessed", RoutingStrategy.Bubble, typeof(KeyTipAccessedEventHandler), typeof(KeyTipService));

    /// <summary>Identifies the attached property for the elements that show their key tips together with those of an element, although they are not in its scope.</summary>
    internal static readonly DependencyProperty CustomSiblingKeyTipElementsProperty = DependencyProperty.RegisterAttached(
        "CustomSiblingKeyTipElements",
        typeof(IEnumerable<DependencyObject>),
        typeof(KeyTipService),
        new UIPropertyMetadata(null, OnKeyTipSourceElementsChanged));

    /// <summary>The time in milliseconds key tips wait after the Alt key went down before they appear, in case a shortcut is being typed.</summary>
    private const int ShowKeyTipsWaitTime = 500;

    /// <summary>The number of digits other than zero, which are the first generated key tips.</summary>
    private const int NonZeroDigitCount = 9;

    /// <summary>The key of the attached property for the scope an element with a key tip belongs to.</summary>
    private static readonly DependencyPropertyKey KeyTipScopePropertyKey = DependencyProperty.RegisterAttachedReadOnly(
        "KeyTipScope",
        typeof(DependencyObject),
        typeof(KeyTipService),
        new UIPropertyMetadata(null, OnKeyTipScopeChanged));

    /// <summary>Identifies the attached property for the elements an element generates key tips for.</summary>
    private static readonly DependencyProperty KeyTipAutoGenerationElementsProperty = DependencyProperty.RegisterAttached(
        "KeyTipAutoGenerationElements",
        typeof(IEnumerable<DependencyObject>),
        typeof(KeyTipService),
        new FrameworkPropertyMetadata(null, OnKeyTipSourceElementsChanged));

    /// <summary>Identifies the attached property for whether a scroll viewer clips the key tips of its content.</summary>
    private static readonly DependencyProperty CanClipKeyTipProperty =
        DependencyProperty.RegisterAttached("CanClipKeyTip", typeof(bool), typeof(KeyTipService), new UIPropertyMetadata(true));

    /// <summary>Identifies the attached property for the adorner that shows the key tip of an element.</summary>
    private static readonly DependencyProperty KeyTipAdornerProperty =
        DependencyProperty.RegisterAttached(nameof(KeyTipAdorner), typeof(KeyTipAdorner), typeof(KeyTipService), new UIPropertyMetadata(null));

    /// <summary>Identifies the attached property for the element the key tip adorner of an element was added for.</summary>
    private static readonly DependencyProperty KeyTipAdornerHolderProperty =
        DependencyProperty.RegisterAttached("KeyTipAdornerHolder", typeof(UIElement), typeof(KeyTipService), new UIPropertyMetadata(null));

    /// <summary>Identifies the attached property for whether the key tip of an element is showing.</summary>
    private static readonly DependencyProperty ShowingKeyTipProperty =
        DependencyProperty.RegisterAttached("ShowingKeyTip", typeof(bool), typeof(KeyTipService), new UIPropertyMetadata(false, OnShowingKeyTipChanged));

    /// <summary>The service of the current thread.</summary>
    [ThreadStatic]
    private static KeyTipService _current;

    /// <summary>The elements that wait to be assigned to their scope.</summary>
    private readonly WeakHashSet<DependencyObject> _toBeScopedElements = [];

    /// <summary>The elements whose scope flag changed and whose surroundings wait to be assigned again, with the new flag.</summary>
    private readonly WeakDictionary<DependencyObject, bool> _unprocessedScopes = new();

    /// <summary>The elements with key tips of each scope.</summary>
    private readonly WeakDictionary<DependencyObject, WeakHashSet<DependencyObject>> _scopeToElementMap = new();

    /// <summary>The adorner layers whose key tips wait to be moved inside the layer.</summary>
    private readonly List<AdornerLayer> _placementProcessingAdornerLayers = [];

    /// <summary>The scopes whose key tips were shown, the current one on top.</summary>
    private readonly Stack<DependencyObject> _scopeStack = new();

    /// <summary>The elements that got a generated key tip in this key tip mode.</summary>
    private readonly WeakHashSet<DependencyObject> _keyTipAutoGeneratedElements = [];

    /// <summary>Guards the lists of focus handlers.</summary>
    private readonly Lock _focusHandlersGate = new();

    /// <summary>The handlers that are asked to take the focus when key tip mode is entered.</summary>
    private List<WeakReference<KeyTipFocusEventHandler>> _keyTipEnterFocusHandlers;

    /// <summary>The handlers that are asked to restore the focus when key tip mode is left.</summary>
    private List<WeakReference<KeyTipFocusEventHandler>> _keyTipExitRestoreFocusHandlers;

    /// <summary>Whether the pass that moves key tips inside their adorner layers is queued.</summary>
    private bool _adornerLayerPlacementProcessingQueued;

    /// <summary>The root of the tree key tip mode was entered for.</summary>
    private DependencyObject _currentGlobalScope;

    /// <summary>The window key tip mode was entered in.</summary>
    private Window _currentWindow;

    /// <summary>The timer that shows the key tips a moment after the Alt key went down.</summary>
    private DispatcherTimer _showKeyTipsTimer;

    /// <summary>Whether the release of the key that entered key tip mode asks for the focus.</summary>
    private bool _focusRibbonOnKeyTipKeyUp;

    /// <summary>The key that entered key tip mode; its next release does not dismiss the key tips.</summary>
    private Key _modeEnterKey;

    /// <summary>The Alt key that went down inside key tip mode and becomes the mode enter key when text is typed while it is held.</summary>
    private Key _probableModeEnterKey;

    /// <summary>The start of a key tip that was typed so far.</summary>
    private string _prefixText = string.Empty;

    /// <summary>The elements whose key tips are showing.</summary>
    private List<DependencyObject> _currentActiveKeyTipElements = [];

    /// <summary>The key tip controls that are not in use and can be used again.</summary>
    private List<KeyTipControl> _cachedKeyTipControls;

    /// <summary>The cultures of the languages that were looked up in this key tip mode.</summary>
    private Dictionary<XmlLanguage, CultureInfo> _cultureCache;

    /// <summary>The position in the sequence of generated key tips.</summary>
    private int _nextAutoGenerationIndex;

    /// <summary>The zeros the generated key tips start with by now.</summary>
    private string _autoGenerationKeyTipPrefix = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="KeyTipService"/> class, which watches the input of the current thread. Each thread
    /// has one, <see cref="Current"/>; nothing else creates the service.
    /// </summary>
    internal KeyTipService()
    {
        InputManager.Current.PostProcessInput += PostProcessInput;
        InputManager.Current.PreProcessInput += PreProcessInput;
        State = KeyTipState.None;
    }

    /// <summary>Asks a listener for the focus, or to restore it.</summary>
    /// <param name="sender">The presentation source of the tree key tip mode belongs to.</param>
    /// <param name="e">The event data.</param>
    /// <returns>True when the listener took care of the focus; no other listener is asked then.</returns>
    internal delegate bool KeyTipFocusEventHandler(object sender, EventArgs e);

    /// <summary>The stages of key tip mode.</summary>
    internal enum KeyTipState
    {
        /// <summary>Key tip mode is off.</summary>
        None,

        /// <summary>Key tip mode was entered and the key tips are about to be shown.</summary>
        Pending,

        /// <summary>The key tips are showing.</summary>
        Enabled,
    }

    /// <summary>Gets the service of the current thread.</summary>
    internal static KeyTipService Current => _current ??= new();

    /// <summary>Gets the stage of key tip mode.</summary>
    internal KeyTipState State { get; private set; }

    /// <summary>Gets a value indicating whether an Alt key is held, by the modifiers of the last input.</summary>
    private static bool IsAltPressed => (Keyboard.Modifiers & ModifierKeys.Alt) == ModifierKeys.Alt;

    /// <summary>Gets the key tip of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The key tip; null when the element has none.</returns>
    public static string GetKeyTip(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string)element.GetValue(KeyTipProperty);
    }

    /// <summary>Sets the key tip of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The key tip.</param>
    public static void SetKeyTip(DependencyObject element, string value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(KeyTipProperty, value);
    }

    /// <summary>Gets whether an element is a key tip scope.</summary>
    /// <param name="element">The element.</param>
    /// <returns>True when the element is a key tip scope.</returns>
    public static bool GetIsKeyTipScope(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsKeyTipScopeProperty);
    }

    /// <summary>Sets whether an element is a key tip scope.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">True to make the element a key tip scope.</param>
    public static void SetIsKeyTipScope(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsKeyTipScopeProperty, value);
    }

    /// <summary>Gets the style of the key tip control of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The style; null for the default style.</returns>
    public static Style GetKeyTipStyle(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Style)element.GetValue(KeyTipStyleProperty);
    }

    /// <summary>Sets the style of the key tip control of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The style.</param>
    public static void SetKeyTipStyle(DependencyObject element, Style value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(KeyTipStyleProperty, value);
    }

    /// <summary>Adds a handler for the event that is raised when the key tip of an element is about to be shown.</summary>
    /// <param name="element">The element.</param>
    /// <param name="handler">The handler.</param>
    public static void AddActivatingKeyTipHandler(DependencyObject element, ActivatingKeyTipEventHandler handler) =>
        RibbonHelper.AddHandler(element, ActivatingKeyTipEvent, handler);

    /// <summary>Removes a handler for the event that is raised when the key tip of an element is about to be shown.</summary>
    /// <param name="element">The element.</param>
    /// <param name="handler">The handler.</param>
    public static void RemoveActivatingKeyTipHandler(DependencyObject element, ActivatingKeyTipEventHandler handler) =>
        RibbonHelper.RemoveHandler(element, ActivatingKeyTipEvent, handler);

    /// <summary>Adds a handler for the event that tunnels to an element when its key tip was typed.</summary>
    /// <param name="element">The element.</param>
    /// <param name="handler">The handler.</param>
    public static void AddPreviewKeyTipAccessedHandler(DependencyObject element, KeyTipAccessedEventHandler handler) =>
        RibbonHelper.AddHandler(element, PreviewKeyTipAccessedEvent, handler);

    /// <summary>Removes a handler for the event that tunnels to an element when its key tip was typed.</summary>
    /// <param name="element">The element.</param>
    /// <param name="handler">The handler.</param>
    public static void RemovePreviewKeyTipAccessedHandler(DependencyObject element, KeyTipAccessedEventHandler handler) =>
        RibbonHelper.RemoveHandler(element, PreviewKeyTipAccessedEvent, handler);

    /// <summary>Adds a handler for the event that bubbles from an element when its key tip was typed.</summary>
    /// <param name="element">The element.</param>
    /// <param name="handler">The handler.</param>
    public static void AddKeyTipAccessedHandler(DependencyObject element, KeyTipAccessedEventHandler handler) =>
        RibbonHelper.AddHandler(element, KeyTipAccessedEvent, handler);

    /// <summary>Removes a handler for the event that bubbles from an element when its key tip was typed.</summary>
    /// <param name="element">The element.</param>
    /// <param name="handler">The handler.</param>
    public static void RemoveKeyTipAccessedHandler(DependencyObject element, KeyTipAccessedEventHandler handler) =>
        RibbonHelper.RemoveHandler(element, KeyTipAccessedEvent, handler);

    /// <summary>Leaves key tip mode and hides every key tip, without restoring the focus.</summary>
    public static void DismissKeyTips() => Current.LeaveKeyTipMode(false);

    /// <summary>Gets the elements that show their key tips together with those of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The elements; null when there are none.</returns>
    internal static IEnumerable<DependencyObject> GetCustomSiblingKeyTipElements(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (IEnumerable<DependencyObject>)element.GetValue(CustomSiblingKeyTipElementsProperty);
    }

    /// <summary>Sets the elements that show their key tips together with those of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The elements.</param>
    internal static void SetCustomSiblingKeyTipElements(DependencyObject element, IEnumerable<DependencyObject> value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(CustomSiblingKeyTipElementsProperty, value);
    }

    /// <summary>Gets the elements an element generates key tips for.</summary>
    /// <param name="obj">The element.</param>
    /// <returns>The elements; null when there are none.</returns>
    internal static IEnumerable<DependencyObject> GetKeyTipAutoGenerationElements(DependencyObject obj) =>
        (IEnumerable<DependencyObject>)obj.GetValue(KeyTipAutoGenerationElementsProperty);

    /// <summary>Sets the elements an element generates key tips for.</summary>
    /// <param name="obj">The element.</param>
    /// <param name="value">The elements.</param>
    internal static void SetKeyTipAutoGenerationElements(DependencyObject obj, IEnumerable<DependencyObject> value) =>
        obj.SetValue(KeyTipAutoGenerationElementsProperty, value);

    /// <summary>Gets whether a scroll viewer clips the key tips of its content.</summary>
    /// <param name="element">The scroll viewer.</param>
    /// <returns>True when the key tips are shown in the adorner layer of the scroll viewer.</returns>
    internal static bool GetCanClipKeyTip(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(CanClipKeyTipProperty);
    }

    /// <summary>Sets whether a scroll viewer clips the key tips of its content.</summary>
    /// <param name="element">The scroll viewer.</param>
    /// <param name="value">False to show the key tips in the adorner layer above the scroll viewer.</param>
    internal static void SetCanClipKeyTip(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(CanClipKeyTipProperty, value);
    }
}
