// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace System.Windows.Controls;

/// <summary>Exposes binding validation state, feedback templates, and routed notifications.</summary>
public static class Validation
{
    /// <summary>Identifies the bubbling validation-error event.</summary>
    public static readonly RoutedEvent ErrorEvent;

    /// <summary>Identifies the read-only attached validation-error collection.</summary>
    public static readonly DependencyProperty ErrorsProperty;

    /// <summary>Identifies the read-only attached error-state property.</summary>
    public static readonly DependencyProperty HasErrorProperty;

    /// <summary>Identifies the attached validation feedback template.</summary>
    public static readonly DependencyProperty ErrorTemplateProperty;

    /// <summary>Identifies an alternate element on which validation feedback should appear.</summary>
    public static readonly DependencyProperty ValidationAdornerSiteProperty;

    /// <summary>Identifies the element whose feedback is represented by an alternate site.</summary>
    public static readonly DependencyProperty ValidationAdornerSiteForProperty;

    /// <summary>The immutable empty error collection used by elements without failures.</summary>
    private static readonly ReadOnlyObservableCollection<ValidationError> EmptyErrors =
        new(new ObservableCollection<ValidationError>());

    /// <summary>The default WPF-compatible validation feedback template identity.</summary>
    private static readonly ControlTemplate DefaultErrorTemplate = CreateDefaultErrorTemplate();

    /// <summary>Stores mutable collections without making them public dependency-property values.</summary>
    private static readonly ConditionalWeakTable<DependencyObject, ErrorStore> ErrorStores = new();

    /// <summary>Tracks the feedback attached to each visual site.</summary>
    private static readonly ConditionalWeakTable<UIElement, AdornerStore> AdornerStores = new();

    /// <summary>Authorizes internal updates to <see cref="ErrorsProperty"/>.</summary>
    private static readonly DependencyPropertyKey ErrorsPropertyKey;

    /// <summary>Authorizes internal updates to <see cref="HasErrorProperty"/>.</summary>
    private static readonly DependencyPropertyKey HasErrorPropertyKey;

    /// <summary>Initializes static validation contracts.</summary>
    static Validation()
    {
        ErrorEvent = EventManager.RegisterRoutedEvent(
            nameof(ValidationError),
            RoutingStrategy.Bubble,
            typeof(EventHandler<ValidationErrorEventArgs>),
            typeof(Validation));
        ErrorsPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
            "Errors",
            typeof(ReadOnlyObservableCollection<ValidationError>),
            typeof(Validation),
            new FrameworkPropertyMetadata(EmptyErrors, FrameworkPropertyMetadataOptions.NotDataBindable));
        ErrorsProperty = ErrorsPropertyKey.DependencyProperty;
        HasErrorPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
            "HasError",
            typeof(bool),
            typeof(Validation),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.NotDataBindable, OnHasErrorChanged));
        HasErrorProperty = HasErrorPropertyKey.DependencyProperty;
        ErrorTemplateProperty = DependencyProperty.RegisterAttached(
            "ErrorTemplate",
            typeof(ControlTemplate),
            typeof(Validation),
            new FrameworkPropertyMetadata(DefaultErrorTemplate, FrameworkPropertyMetadataOptions.NotDataBindable, OnErrorTemplateChanged));
        ValidationAdornerSiteProperty = DependencyProperty.RegisterAttached(
            "ValidationAdornerSite",
            typeof(DependencyObject),
            typeof(Validation),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.None, OnValidationAdornerSiteChanged));
        ValidationAdornerSiteForProperty = DependencyProperty.RegisterAttached(
            "ValidationAdornerSiteFor",
            typeof(DependencyObject),
            typeof(Validation),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.None, OnValidationAdornerSiteForChanged));
    }

    /// <summary>Adds a handler for bubbling validation-error changes.</summary>
    /// <param name="element">The visual or content element listening for changes.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddErrorHandler(DependencyObject element, EventHandler<ValidationErrorEventArgs> handler) =>
        AddHandler(element, handler);

    /// <summary>Removes a handler for bubbling validation-error changes.</summary>
    /// <param name="element">The visual or content element listening for changes.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveErrorHandler(DependencyObject element, EventHandler<ValidationErrorEventArgs> handler) =>
        RemoveHandler(element, handler);

    /// <summary>Gets the validation errors currently attached to an element.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>A stable read-only observable collection.</returns>
    public static ReadOnlyObservableCollection<ValidationError> GetErrors(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ReadOnlyObservableCollection<ValidationError>)element.GetValue(ErrorsProperty)!;
    }

    /// <summary>Gets whether an element has one or more validation errors.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>Whether at least one validation error is attached.</returns>
    public static bool GetHasError(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool?)element.GetValue(HasErrorProperty) ?? false;
    }

    /// <summary>Gets the validation feedback template.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>The configured template.</returns>
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static ControlTemplate GetErrorTemplate(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ControlTemplate)element.GetValue(ErrorTemplateProperty)!;
    }

    /// <summary>Sets the validation feedback template.</summary>
    /// <param name="element">The element to update.</param>
    /// <param name="value">The feedback template.</param>
    public static void SetErrorTemplate(DependencyObject element, ControlTemplate value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ErrorTemplateProperty, value);
    }

    /// <summary>Gets the alternate validation feedback site.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>The alternate site, if configured.</returns>
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static DependencyObject? GetValidationAdornerSite(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (DependencyObject?)element.GetValue(ValidationAdornerSiteProperty);
    }

    /// <summary>Sets the alternate validation feedback site.</summary>
    /// <param name="element">The validated element.</param>
    /// <param name="value">The alternate site.</param>
    public static void SetValidationAdornerSite(DependencyObject element, DependencyObject? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ValidationAdornerSiteProperty, value);
    }

    /// <summary>Gets the validated element represented by this feedback site.</summary>
    /// <param name="element">The feedback site.</param>
    /// <returns>The represented element, if configured.</returns>
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static DependencyObject? GetValidationAdornerSiteFor(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (DependencyObject?)element.GetValue(ValidationAdornerSiteForProperty);
    }

    /// <summary>Sets the validated element represented by this feedback site.</summary>
    /// <param name="element">The feedback site.</param>
    /// <param name="value">The represented element.</param>
    public static void SetValidationAdornerSiteFor(DependencyObject element, DependencyObject? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ValidationAdornerSiteForProperty, value);
    }

    /// <summary>Explicitly marks a binding expression invalid.</summary>
    /// <param name="bindingExpression">The expression to mark.</param>
    /// <param name="validationError">The error to attach.</param>
    public static void MarkInvalid(Data.BindingExpressionBase bindingExpression, ValidationError validationError)
    {
        ArgumentNullException.ThrowIfNull(bindingExpression);
        ArgumentNullException.ThrowIfNull(validationError);
        bindingExpression.UpdateValidationError(validationError);
    }

    /// <summary>Clears the current error from a binding expression.</summary>
    /// <param name="bindingExpression">The expression to clear.</param>
    public static void ClearInvalid(Data.BindingExpressionBase bindingExpression)
    {
        ArgumentNullException.ThrowIfNull(bindingExpression);
        bindingExpression.UpdateValidationError(null);
    }

    /// <summary>Adds an error to an element and optionally raises the bubbling event.</summary>
    /// <param name="error">The validation error to add.</param>
    /// <param name="target">The binding target that owns the error.</param>
    /// <param name="shouldRaiseEvent">Whether to raise the attached routed event.</param>
    internal static void AddValidationError(ValidationError error, DependencyObject target, bool shouldRaiseEvent)
    {
        var store = ErrorStores.GetValue(target, static _ => new());
        var wasValid = store.Mutable.Count == 0;
        store.Mutable.Add(error);
        if (wasValid)
        {
            target.SetValue(ErrorsPropertyKey, store.Errors);
            if (!OwnsErrorStore(target, store, error))
            {
                return;
            }

            target.SetValue(HasErrorPropertyKey, true);
            if (!OwnsErrorStore(target, store, error))
            {
                return;
            }
        }

        if (shouldRaiseEvent)
        {
            RaiseErrorEvent(target, new(error, ValidationErrorEventAction.Added));
        }

        if (!wasValid)
        {
            return;
        }

        ShowValidationAdorner(target, true);
    }

    /// <summary>Removes an error from an element and optionally raises the bubbling event.</summary>
    /// <param name="error">The validation error to remove.</param>
    /// <param name="target">The binding target that owns the error.</param>
    /// <param name="shouldRaiseEvent">Whether to raise the attached routed event.</param>
    internal static void RemoveValidationError(ValidationError error, DependencyObject target, bool shouldRaiseEvent)
    {
        if (!ErrorStores.TryGetValue(target, out var store) || !store.Mutable.Contains(error))
        {
            return;
        }

        var wasLast = store.Mutable.Count == 1;
        if (wasLast)
        {
            _ = ErrorStores.Remove(target);
            target.ClearValue(HasErrorPropertyKey);
            if (!ErrorStores.TryGetValue(target, out _))
            {
                target.ClearValue(ErrorsPropertyKey);
            }
        }
        else
        {
            _ = store.Mutable.Remove(error);
        }

        if (shouldRaiseEvent)
        {
            RaiseErrorEvent(target, new(error, ValidationErrorEventAction.Removed));
        }

        if (!wasLast)
        {
            return;
        }

        ShowValidationAdorner(target, false);
    }

    /// <summary>Updates validation feedback at its configured visual site.</summary>
    /// <param name="target">The validated element.</param>
    /// <param name="show">Whether feedback should be displayed.</param>
    internal static void ShowValidationAdorner(DependencyObject target, bool show)
    {
        if (target is FrameworkElement element &&
            (HasValidationGroup(element) ||
            (element.VisualChildren.Count > 0 && element.VisualChildren[0] is FrameworkElement root &&
            ReferenceEquals(root.TemplatedParent, element) && HasValidationGroup(root))))
        {
            return;
        }

        ShowValidationAdornerAtSite(target, GetValidationAdornerSite(target) ?? target, show, true);
    }

    /// <summary>Creates an immutable, dispatcher-independent shared metadata default.</summary>
    /// <returns>The sealed validation feedback template.</returns>
    private static ControlTemplate CreateDefaultErrorTemplate()
    {
        var template = new ControlTemplate(typeof(Control));
        var border = new FrameworkElementFactory(typeof(Border), nameof(Border));
        border.SetValue(Border.BorderBrushProperty, Brushes.Red);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        FrameworkElementFactory placeholder = new(typeof(AdornedElementPlaceholder), "Placeholder");
        border.AppendChild(placeholder);
        template.VisualTree = border;
        template.Seal();
        return template;
    }

    /// <summary>Replaces visible feedback when its template changes.</summary>
    /// <param name="element">The validated element.</param>
    /// <param name="args">The template change.</param>
    private static void OnErrorTemplateChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
    {
        if (!GetHasError(element))
        {
            return;
        }

        ShowValidationAdorner(element, false);
        ShowValidationAdorner(element, true);
    }

    /// <summary>Updates a control's validation visual state after its error flag changes.</summary>
    /// <param name="element">The validation target.</param>
    /// <param name="args">The error-state change.</param>
    private static void OnHasErrorChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
    {
        if (element is not Control control)
        {
            return;
        }

        control.UpdateValidationVisualState(true);
    }

    /// <summary>Checks for feedback handled by visual states.</summary>
    /// <param name="element">The element hosting state groups.</param>
    /// <returns>Whether the element handles validation states.</returns>
    private static bool HasValidationGroup(FrameworkElement element)
    {
        if (element.GetValue(VisualStateManager.VisualStateGroupsProperty) is not IList groups)
        {
            return false;
        }

        foreach (var item in groups)
        {
            if (item is VisualStateGroup { Name: "ValidationStates" })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Creates or removes feedback, retrying once after layout when necessary.</summary>
    /// <param name="target">The validated element.</param>
    /// <param name="site">The visual feedback site.</param>
    /// <param name="show">Whether feedback should be displayed.</param>
    /// <param name="retry">Whether to defer one attempt until layout.</param>
    private static void ShowValidationAdornerAtSite(DependencyObject target, DependencyObject site, bool show, bool retry)
    {
        if (site is not UIElement visual)
        {
            return;
        }

        var layer = AdornerLayer.GetAdornerLayer(visual);
        if (layer is null)
        {
            if (retry)
            {
                _ = visual.Dispatcher.BeginInvoke(
                    () =>
                    {
                        if (!visual.IsVisible)
                        {
                            visual.IsVisibleChanged -= OnAdornerSiteVisible;
                            visual.IsVisibleChanged += OnAdornerSiteVisible;
                        }
                        else
                        {
                            ShowValidationAdornerAtSite(target, site, show, false);
                        }
                    },
                    DispatcherPriority.Loaded);
            }

            return;
        }

        if (!show)
        {
            if (AdornerStores.TryGetValue(visual, out var previous))
            {
                previous.Adorner.ClearChild();
                layer.Remove(previous.Adorner);
                _ = AdornerStores.Remove(visual);
            }

            return;
        }

        if (AdornerStores.TryGetValue(visual, out _))
        {
            return;
        }

        var template = GetErrorTemplate(visual) ?? GetErrorTemplate(target);
        if (template is null)
        {
            return;
        }

        var adorner = new TemplatedAdorner(visual, template);
        AdornerStores.Add(visual, new(adorner));
        layer.Add(adorner);
    }

    /// <summary>Retries feedback for a site that becomes visible after deferred layout.</summary>
    /// <param name="sender">The feedback site.</param>
    /// <param name="args">The visibility change.</param>
    private static void OnAdornerSiteVisible(object sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is not UIElement site)
        {
            return;
        }

        site.IsVisibleChanged -= OnAdornerSiteVisible;
        var target = GetValidationAdornerSiteFor(site) ?? site;
        ShowValidationAdornerAtSite(target, site, site.IsVisible && GetHasError(target), false);
    }

    /// <summary>Checks that reentrant callbacks have not retired or replaced an error store.</summary>
    /// <param name="target">The validation target.</param>
    /// <param name="store">The expected store.</param>
    /// <param name="error">The expected error.</param>
    /// <returns>Whether the publication still owns its target state.</returns>
    private static bool OwnsErrorStore(DependencyObject target, ErrorStore store, ValidationError error) =>
        ErrorStores.TryGetValue(target, out var current) && ReferenceEquals(current, store) && store.Mutable.Contains(error);

    /// <summary>Maintains the reciprocal validated-element relationship for an alternate feedback site.</summary>
    /// <param name="element">The validated element.</param>
    /// <param name="args">The site change.</param>
    private static void OnValidationAdornerSiteChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
    {
        if (args.OldValue is DependencyObject oldSite && ReferenceEquals(element, GetValidationAdornerSiteFor(oldSite)))
        {
            oldSite.ClearValue(ValidationAdornerSiteForProperty);
        }

        if (args.NewValue is DependencyObject newSite && !ReferenceEquals(element, GetValidationAdornerSiteFor(newSite)))
        {
            SetValidationAdornerSiteFor(newSite, element);
        }

        if (!GetHasError(element))
        {
            return;
        }

        ShowValidationAdornerAtSite(element, args.OldValue as DependencyObject ?? element, false, false);
        ShowValidationAdorner(element, true);
    }

    /// <summary>Maintains the reciprocal alternate-feedback-site relationship for a validated element.</summary>
    /// <param name="element">The feedback site.</param>
    /// <param name="args">The represented-element change.</param>
    private static void OnValidationAdornerSiteForChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
    {
        if (args.OldValue is DependencyObject oldSiteFor && ReferenceEquals(element, GetValidationAdornerSite(oldSiteFor)))
        {
            oldSiteFor.ClearValue(ValidationAdornerSiteProperty);
        }

        if (args.NewValue is not DependencyObject newSiteFor || ReferenceEquals(element, GetValidationAdornerSite(newSiteFor)))
        {
            return;
        }

        SetValidationAdornerSite(newSiteFor, element);
    }

    /// <summary>Adds a typed handler to a supported routed input element.</summary>
    /// <param name="element">The routed element.</param>
    /// <param name="handler">The typed handler.</param>
    private static void AddHandler(DependencyObject element, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(handler);
        if (element is UIElement visual)
        {
            visual.AddHandler(ErrorEvent, handler);
            return;
        }

        if (element is ContentElement content)
        {
            content.AddHandler(ErrorEvent, handler);
            return;
        }

        throw new ArgumentException($"The type '{element.GetType()}' is not an input element.", nameof(element));
    }

    /// <summary>Removes a typed handler from a supported routed input element.</summary>
    /// <param name="element">The routed element.</param>
    /// <param name="handler">The typed handler.</param>
    private static void RemoveHandler(DependencyObject element, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(handler);
        if (element is UIElement visual)
        {
            visual.RemoveHandler(ErrorEvent, handler);
            return;
        }

        if (element is ContentElement content)
        {
            content.RemoveHandler(ErrorEvent, handler);
            return;
        }

        throw new ArgumentException($"The type '{element.GetType()}' is not an input element.", nameof(element));
    }

    /// <summary>Raises one validation notification from its original target.</summary>
    /// <param name="target">The original binding target.</param>
    /// <param name="args">The validation change.</param>
    private static void RaiseErrorEvent(DependencyObject target, ValidationErrorEventArgs args)
    {
        if (target is UIElement visual)
        {
            visual.RaiseEvent(args);
        }
        else if (target is ContentElement content)
        {
            content.RaiseEvent(args);
        }
    }

    /// <summary>Owns one element's mutable and read-only views.</summary>
    private sealed class ErrorStore
    {
        /// <summary>Initializes a new instance of the <see cref="ErrorStore"/> class.</summary>
        internal ErrorStore() => Errors = new(Mutable);

        /// <summary>Gets the mutable error collection.</summary>
        internal ObservableCollection<ValidationError> Mutable { get; } = [];

        /// <summary>Gets the public read-only error view.</summary>
        internal ReadOnlyObservableCollection<ValidationError> Errors { get; }
    }

    /// <summary>Retains the feedback associated with a visual site.</summary>
    /// <param name="Adorner">The validation feedback.</param>
    private sealed record AdornerStore(TemplatedAdorner Adorner);
}
