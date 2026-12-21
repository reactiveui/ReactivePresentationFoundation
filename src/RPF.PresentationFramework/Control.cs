// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Controls;

/// <summary>Provides control behavior.</summary>
public partial class Control : FrameworkElement
{
    /// <summary>Identifies the position of this control in ordered tab navigation.</summary>
    public static readonly DependencyProperty TabIndexProperty = Input.KeyboardNavigation.TabIndexProperty.AddOwner(typeof(Control));

    /// <summary>Identifies whether this control participates as a tab stop.</summary>
    public static readonly DependencyProperty IsTabStopProperty = Input.KeyboardNavigation.IsTabStopProperty.AddOwner(typeof(Control));

    /// <summary>Identifies the font family.</summary>
    public static readonly DependencyProperty FontFamilyProperty = Documents.TextElement.FontFamilyProperty.AddOwner(
        typeof(Control),
        new FrameworkPropertyMetadata(SystemFonts.MessageFontFamily) { Inherits = true, CoerceValueCallback = FrameworkElement.CoerceSystemFontFamily });

    /// <summary>Identifies the font weight.</summary>
    public static readonly DependencyProperty FontWeightProperty = Documents.TextElement.FontWeightProperty.AddOwner(
        typeof(Control),
        new FrameworkPropertyMetadata { Inherits = true, CoerceValueCallback = FrameworkElement.CoerceSystemFontWeight });

    /// <summary>Identifies the font style.</summary>
    public static readonly DependencyProperty FontStyleProperty = Documents.TextElement.FontStyleProperty.AddOwner(
        typeof(Control),
        new FrameworkPropertyMetadata { Inherits = true, CoerceValueCallback = FrameworkElement.CoerceSystemFontStyle });

    /// <summary>Identifies the font stretch.</summary>
    public static readonly DependencyProperty FontStretchProperty = Documents.TextElement.FontStretchProperty.AddOwner(
        typeof(Control),
        new FrameworkPropertyMetadata { Inherits = true });

    /// <summary>Identifies the font size.</summary>
    public static readonly DependencyProperty FontSizeProperty = Documents.TextElement.FontSizeProperty.AddOwner(
        typeof(Control),
        new FrameworkPropertyMetadata(SystemFonts.MessageFontSize) { Inherits = true, CoerceValueCallback = FrameworkElement.CoerceSystemFontSize });

    /// <summary>Identifies the foreground brush.</summary>
    public static readonly DependencyProperty ForegroundProperty = Documents.TextElement.ForegroundProperty.AddOwner(
        typeof(Control),
        new FrameworkPropertyMetadata { Inherits = true });

    /// <summary>Identifies the background brush.</summary>
    public static readonly DependencyProperty BackgroundProperty = Panel.BackgroundProperty.AddOwner(
        typeof(Control),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.None));

    /// <summary>Identifies the control border brush.</summary>
    public static readonly DependencyProperty BorderBrushProperty = Border.BorderBrushProperty.AddOwner(
        typeof(Control),
        new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the control border thickness.</summary>
    public static readonly DependencyProperty BorderThicknessProperty = Border.BorderThicknessProperty.AddOwner(
        typeof(Control),
        new FrameworkPropertyMetadata(default(Thickness)));

    /// <summary>Identifies the default content inset.</summary>
    public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(
        nameof(Padding),
        typeof(Thickness),
        typeof(Control),
        new FrameworkPropertyMetadata(default(Thickness), FrameworkPropertyMetadataOptions.AffectsParentMeasure));

    /// <summary>Identifies the control template.</summary>
    public static readonly DependencyProperty TemplateProperty = DependencyProperty.Register(
        nameof(Template),
        typeof(ControlTemplate),
        typeof(Control),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure, OnTemplateChanged));

    /// <summary>Stores the template root.</summary>
    private FrameworkElement? _templateRoot;

    /// <summary>Stores the active template condition subscriptions.</summary>
    private TemplateTriggerEvaluator? _templateTriggers;

    /// <summary>Fences a template request before dependency-property publication callbacks.</summary>
    private ulong _templateChangeVersion;

    /// <summary>Identifies the template request that owns the retained root.</summary>
    private ulong _templateRootVersion;

    /// <summary>Prevents a factory from recursively applying the same template request.</summary>
    private ulong? _templateFactoryVersion;

    /// <summary>Defers visual state updates until the current template is ready.</summary>
    private bool _visualStateChangeSuspended;

    /// <summary>Initializes the default control focus behavior.</summary>
    static Control() => FocusableProperty.OverrideMetadata(typeof(Control), new FrameworkPropertyMetadata(true));

    /// <summary>Gets or sets the font family.</summary>
    public FontFamily FontFamily { get => (FontFamily)GetValue(FontFamilyProperty)!; set => SetValue(FontFamilyProperty, value); }

    /// <summary>Gets or sets the font weight.</summary>
    public FontWeight FontWeight { get => (FontWeight)GetValue(FontWeightProperty)!; set => SetValue(FontWeightProperty, value); }

    /// <summary>Gets or sets the font style.</summary>
    public FontStyle FontStyle { get => (FontStyle)GetValue(FontStyleProperty)!; set => SetValue(FontStyleProperty, value); }

    /// <summary>Gets or sets the font stretch.</summary>
    public FontStretch FontStretch { get => (FontStretch)GetValue(FontStretchProperty)!; set => SetValue(FontStretchProperty, value); }

    /// <summary>Gets or sets the font size.</summary>
    [TypeConverter(typeof(FontSizeConverter))]
    public double FontSize { get => (double?)GetValue(FontSizeProperty) ?? (double?)FontSizeProperty.DefaultMetadata.DefaultValue ?? double.NaN; set => SetValue(FontSizeProperty, value); }

    /// <summary>Gets or sets the foreground.</summary>
    public Brush Foreground { get => (Brush?)GetValue(ForegroundProperty) ?? Brushes.Black; set => SetValue(ForegroundProperty, value); }

    /// <summary>Gets or sets the background.</summary>
    public Brush? Background { get => (Brush?)GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }

    /// <summary>Gets or sets the control border brush.</summary>
    public Brush? BorderBrush { get => (Brush?)GetValue(BorderBrushProperty); set => SetValue(BorderBrushProperty, value); }

    /// <summary>Gets or sets the control border thickness.</summary>
    public Thickness BorderThickness { get => (Thickness?)GetValue(BorderThicknessProperty) ?? default; set => SetValue(BorderThicknessProperty, value); }

    /// <summary>Gets or sets the space between default content and its control boundary.</summary>
    public Thickness Padding { get => (Thickness?)GetValue(PaddingProperty) ?? default; set => SetValue(PaddingProperty, value); }

    /// <summary>Gets or sets the template.</summary>
    public ControlTemplate? Template { get => (ControlTemplate?)GetValue(TemplateProperty); set => SetValue(TemplateProperty, value); }

    /// <summary>Gets or sets the position of this control in ordered tab navigation.</summary>
    public int TabIndex { get => (int)GetValue(TabIndexProperty)!; set => SetValue(TabIndexProperty, value); }

    /// <summary>Gets or sets whether this control participates as a tab stop.</summary>
    public bool IsTabStop { get => (bool)GetValue(IsTabStopProperty)!; set => SetValue(IsTabStopProperty, value); }

    /// <summary>Gets the template root.</summary>
    protected FrameworkElement? TemplateRoot => _templateRoot;

    /// <summary>Moves a control to its current visual state after a property that the state depends on changed; the callback of such a property.</summary>
    /// <param name="d">The element whose property changed, which may be no control because of inherited properties.</param>
    /// <param name="e">The property change.</param>
    internal static void OnVisualStatePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => (d as Control)?.UpdateVisualState();

    /// <summary>Performs the apply template operation.</summary>
    /// <returns>The operation result.</returns>
    internal override bool ApplyTemplateCore()
    {
        VerifyAccess();
        var version = _templateChangeVersion;
        var template = Template;
        if (_templateRoot is not null || template?.HasTemplateContent != true ||
            version != _templateChangeVersion || _templateFactoryVersion == version)
        {
            return false;
        }

        return ApplyTemplateFactory(template, template.ContentVersion, version);
    }

    /// <summary>Finds an element in the active template.</summary>
    /// <param name="name">The element name.</param>
    /// <returns>The named element or null.</returns>
    internal object? FindTemplateName(string name) => _templateRoot is { } root
        ? NameScope.GetNameScope(root)?.FindName(name) ?? root.FindBindingName(name, this)
        : null;

    /// <summary>Refreshes existing template presentation without creating another template root.</summary>
    internal void RefreshCurrentTemplateOwner()
    {
        var root = _templateRoot;
        var version = _templateChangeVersion;
        if (root is null || !IsCurrentTemplateRoot(root, version))
        {
            return;
        }

        _ = AssignOwner(root, version);
    }

    /// <summary>Assigns ownership for a specialized presenter and reports whether generic child traversal should stop.</summary>
    /// <param name="element">The candidate template element.</param>
    /// <returns>Whether the specialized presenter owns a non-template subtree.</returns>
    internal virtual bool PrepareSpecializedTemplateChild(FrameworkElement element) => false;

    /// <summary>Releases ownership retained by a specialized presenter.</summary>
    /// <param name="element">The retiring template element.</param>
    internal virtual void ReleaseSpecializedTemplateChild(FrameworkElement element)
    {
    }

    /// <summary>Measures the default presentation selected by this control's internal content policy.</summary>
    /// <param name="availableSize">The available content space.</param>
    /// <returns>The active template's desired size, or zero without a template root.</returns>
    internal virtual Size MeasureControlContent(Size availableSize)
    {
        _ = ApplyTemplate();
        _templateRoot?.Measure(availableSize);
        return _templateRoot?.DesiredSize ?? new();
    }

    /// <summary>Arranges the default presentation selected by this control's internal content policy.</summary>
    /// <param name="finalSize">The allocated content size.</param>
    /// <returns>The unchanged allocation.</returns>
    internal virtual Size ArrangeControlContent(Size finalSize)
    {
        _templateRoot?.Arrange(new(0, 0, finalSize.Width, finalSize.Height));
        return finalSize;
    }

    /// <summary>Finds an element in the active template.</summary>
    /// <param name="childName">The element name.</param>
    /// <returns>The named dependency object or null.</returns>
    internal override DependencyObject? GetTemplateChildCore(string childName) => FindTemplateName(childName) as DependencyObject;

    /// <inheritdoc/>
    internal override void RefreshTemplateTriggerResources() => _templateTriggers?.RefreshForResources();

    /// <summary>Moves the control to its current visual state, with transitions.</summary>
    internal void UpdateVisualState() => UpdateVisualState(true);

    /// <summary>Moves the control to its current visual state unless visual state changes are suspended, as <c>Control.UpdateVisualState</c> of WPF does.</summary>
    /// <param name="useTransitions">Whether the state change should use transitions.</param>
    internal void UpdateVisualState(bool useTransitions)
    {
        if (_visualStateChangeSuspended)
        {
            return;
        }

        ChangeVisualState(useTransitions);
    }

    /// <summary>Moves the control to the visual states its properties represent. Derived controls add their own groups and call the base method last.</summary>
    /// <param name="useTransitions">Whether the state change should use transitions.</param>
    internal virtual void ChangeVisualState(bool useTransitions) => ChangeValidationVisualState(useTransitions);

    /// <summary>Moves the control to the visual state that its validation result and keyboard focus represent.</summary>
    /// <param name="useTransitions">Whether the state change should use transitions.</param>
    internal void ChangeValidationVisualState(bool useTransitions)
    {
        var stateRoot = VisualChildren.Count > 0 && VisualChildren[0] is FrameworkElement root ? root : this;
        if (stateRoot.GetValue(VisualStateManager.VisualStateGroupsProperty) is null &&
            VisualStateManager.GetCustomVisualStateManager(this) is null)
        {
            return;
        }

        var invalidState = IsKeyboardFocused ? "InvalidFocused" : "InvalidUnfocused";
        var state = Validation.GetHasError(this) ? invalidState : "Valid";
        _ = VisualStateManager.GoToState(this, state, useTransitions);
    }

    /// <inheritdoc/>
    protected override object? BeginPropertyChange(DependencyPropertyChangedEventArgs args)
    {
        if (args.Property == TemplateProperty)
        {
            _templateChangeVersion = unchecked(_templateChangeVersion + 1);
        }

        return base.BeginPropertyChange(args);
    }

    /// <summary>Invalidates the visual tree when appearance or template changes.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (!e.IsValueChange)
        {
            return;
        }

        if (e.Property == IsKeyboardFocusedProperty)
        {
            UpdateVisualState(true);
        }

        if (e.Property == PaddingProperty)
        {
            // WPF invalidates the parent through metadata because its default template forwards Padding.
            // RPF's composition-based default content path also consumes Padding directly.
            InvalidateMeasure();
        }

        if (e.Property == TemplateProperty && _templateRoot is not null && _templateRootVersion != _templateChangeVersion)
        {
            RetireTemplateRoot();
        }

        if (e.Property != ContentControl.ContentProperty || ReferenceEquals(e.OldValue, e.NewValue))
        {
            RefreshCurrentTemplateOwner();
        }

        // Effective visibility is published by ancestor and presentation changes.
        // Those changes invalidate their owning visual; WPF gives IsVisible no render flags.
        if (e.Property == IsVisibleProperty)
        {
            return;
        }

        InvalidateRenderOnly();
    }

    /// <summary>Called when the <see cref="Template"/> property changes.</summary>
    /// <param name="oldTemplate">The previous template.</param>
    /// <param name="newTemplate">The new template.</param>
    protected virtual void OnTemplateChanged(ControlTemplate? oldTemplate, ControlTemplate? newTemplate)
    {
    }

    /// <summary>
    /// Finds the element a part of a template holds outside its own visual children and was given by the template itself: the content of a
    /// content control, also one that presents it through the presenter of its own template, or the child of a popup. Such an element is a
    /// part of the template too. An element that comes from a binding belongs to whoever supplied it, and the content of a presenter is the
    /// content of the control it presents for unless the template set it locally.
    /// </summary>
    /// <param name="element">A part of the template.</param>
    /// <returns>The element the part holds, or null.</returns>
    private static FrameworkElement? FindTemplateDeclaredContent(FrameworkElement element) => element switch
    {
        ContentPresenter presenter => presenter.ReadLocalValue(ContentControl.ContentProperty) as FrameworkElement,
        ContentControl holder => ReadDeclaredElement(holder, ContentControl.ContentProperty),
        Primitives.Popup popup => popup.ReadLocalValue(Primitives.Popup.ChildProperty) as FrameworkElement,
        _ => null,
    };

    /// <summary>
    /// Finds the elements a part of a template holds outside its own visual children and was given by the template itself: the items that the
    /// template added to an items control (not those of its items source), or the single element of <see cref="FindTemplateDeclaredContent"/>.
    /// </summary>
    /// <param name="element">A part of the template.</param>
    /// <returns>The elements the part holds; empty when there are none.</returns>
    private static List<FrameworkElement> FindTemplateDeclaredElements(FrameworkElement element)
    {
        if (element is not ItemsControl { HasItems: true, ItemsSource: null } items)
        {
            return FindTemplateDeclaredContent(element) is { } content ? [content] : [];
        }

        var declared = new List<FrameworkElement>(items.Items.Count);
        foreach (var item in items.Items)
        {
            if (item is FrameworkElement child)
            {
                declared.Add(child);
            }
        }

        return declared;
    }

    /// <summary>
    /// Reads the element a part of a template holds in a property, when the value is local or comes from the template, and is no expression.
    /// </summary>
    /// <param name="element">A part of the template.</param>
    /// <param name="property">The property that holds the element.</param>
    /// <returns>The element, or null.</returns>
    private static FrameworkElement? ReadDeclaredElement(FrameworkElement element, DependencyProperty property)
    {
        var source = element.ReadValueSource(property, out var modifiers);
        return !modifiers.IsExpression && source is BaseValueSourceInternal.Local or BaseValueSourceInternal.ParentTemplate ? element.GetValue(property) as FrameworkElement : null;
    }

    /// <summary>
    /// Tells whether a child of a content presenter is the content of the control the presenter presents for, which belongs to whoever supplied
    /// it to that control and is no part of the template: only the content a template declares itself is.
    /// </summary>
    /// <param name="element">A part of the template.</param>
    /// <param name="child">A visual child of the part.</param>
    /// <returns>Whether the child is the content of the owner of the presenter.</returns>
    private static bool IsSuppliedContent(FrameworkElement element, FrameworkElement child) =>
        element is ContentPresenter { PresentsOwnerContent: true } presenter && presenter.RetainsContentVisual(child);

    /// <summary>Detaches the owner content a retiring presenter presents, so that the next template can present the same element.</summary>
    /// <param name="element">The retiring template element.</param>
    /// <param name="failure">The first retirement failure.</param>
    private static void ReleaseRetiringContent(
        FrameworkElement element,
        ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (element is not ContentPresenter { PresentsOwnerContent: true } presenter)
        {
            return;
        }

        try
        {
            presenter.ReleaseContentVisual();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Seals canonical template definitions when they become a control's effective template.</summary>
    /// <param name="owner">The control receiving the definition.</param>
    /// <param name="args">The effective template change.</param>
    private static void OnTemplateChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        if (owner is Control control)
        {
            control.OnTemplateChanged(args.OldValue as ControlTemplate, args.NewValue as ControlTemplate);
        }

        if (args.NewValue is not ControlTemplate template || (template.Factory is not null && !template.HasCompiledFactory))
        {
            return;
        }

        template.Seal();
    }

    /// <summary>Admits a factory result before binding, ancestry and trigger callbacks can reenter.</summary>
    /// <param name="template">The captured template.</param>
    /// <param name="contentVersion">The captured template definition revision.</param>
    /// <param name="version">The captured owner revision.</param>
    /// <returns>Whether this request still owns the installed root.</returns>
    private bool ApplyTemplateFactory(ControlTemplate template, ulong contentVersion, ulong version)
    {
        var previousFactoryVersion = _templateFactoryVersion;
        var previousStateSuspension = _visualStateChangeSuspended;
        var initializedNodes = new List<FrameworkElement>();
        _templateFactoryVersion = version;
        _visualStateChangeSuspended = true;
        try
        {
            var root = ConstructTemplateRoot(template, contentVersion, version, initializedNodes);
            if (root is null || version != _templateChangeVersion || template.ContentVersion != contentVersion)
            {
                return false;
            }

            if (!AdmitTemplateRoot(root, version))
            {
                return false;
            }

            // The root was admitted and given its owner when it was created, before its descendants existed.
            if (!AssignOwner(root, version))
            {
                return false;
            }

            Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
            InitializeCurrentTemplateRoot(root, version, ref failure);

            failure?.Throw();
            if (!IsCurrentTemplateRoot(root, version))
            {
                return false;
            }

            ApplyTemplateTriggers(template, root, version);
            if (!IsCurrentTemplateRoot(root, version))
            {
                return false;
            }

            return CompleteTemplateApplication(root, version, previousStateSuspension);
        }
        finally
        {
            ReleaseUnattachedTemplateNodes(initializedNodes);
            _templateFactoryVersion = previousFactoryVersion;
            _visualStateChangeSuspended = previousStateSuspension;
        }
    }

    /// <summary>Publishes template application and initializes its visual state.</summary>
    /// <param name="root">The applied root.</param>
    /// <param name="version">The captured owner revision.</param>
    /// <param name="previousStateSuspension">The enclosing visual-state suspension.</param>
    /// <returns>Whether this request retains ownership.</returns>
    private bool CompleteTemplateApplication(FrameworkElement root, ulong version, bool previousStateSuspension)
    {
        OnApplyTemplate();
        _visualStateChangeSuspended = previousStateSuspension;
        if (!IsCurrentTemplateRoot(root, version))
        {
            return false;
        }

        UpdateVisualState(false);
        return IsCurrentTemplateRoot(root, version);
    }

    /// <summary>Assigns the owner before a constructed template node finishes initialization.</summary>
    /// <param name="instance">The newly constructed node.</param>
    /// <param name="template">The captured template.</param>
    /// <param name="contentVersion">The captured definition revision.</param>
    /// <param name="version">The captured owner revision.</param>
    /// <param name="initializedNodes">The nodes assigned by this construction.</param>
    private void InitializeTemplateNode(DependencyObject instance, ControlTemplate template, ulong contentVersion, ulong version, List<FrameworkElement> initializedNodes)
    {
        if (version != _templateChangeVersion || template.ContentVersion != contentVersion || instance is not FrameworkElement element)
        {
            return;
        }

        element.RawTemplatedParent = this;
        initializedNodes.Add(element);
        if (initializedNodes.Count != 1)
        {
            return;
        }

        _ = AdmitTemplateRoot(element, version);
    }

    /// <summary>Releases provisional ownership from nodes not admitted into the current tree.</summary>
    /// <param name="initializedNodes">The nodes assigned by this construction.</param>
    private void ReleaseUnattachedTemplateNodes(List<FrameworkElement> initializedNodes)
    {
        var owned = new HashSet<FrameworkElement>(ReferenceEqualityComparer.Instance);
        if (_templateRoot is { } root)
        {
            CollectCurrentTemplateElements(root, owned);
        }

        foreach (var element in initializedNodes)
        {
            if (!ReferenceEquals(element.RawTemplatedParent, this) || owned.Contains(element))
            {
                continue;
            }

            element.RawTemplatedParent = null;
        }
    }

    /// <summary>Collects current template nodes, including declared content not yet in the visual tree.</summary>
    /// <param name="element">The template element to inspect.</param>
    /// <param name="owned">The set of current template nodes.</param>
    private void CollectCurrentTemplateElements(FrameworkElement element, HashSet<FrameworkElement> owned)
    {
        if (!ReferenceEquals(element.RawTemplatedParent, this) || !owned.Add(element))
        {
            return;
        }

        foreach (var visual in element.VisualChildren)
        {
            if (visual is FrameworkElement child)
            {
                CollectCurrentTemplateElements(child, owned);
            }
        }

        foreach (var content in FindTemplateDeclaredElements(element))
        {
            CollectCurrentTemplateElements(content, owned);
        }
    }

    /// <summary>Commits attachment while preserving the first admission failure.</summary>
    /// <param name="root">The pending template root.</param>
    /// <param name="version">The owning request revision.</param>
    /// <param name="notification">The committed parent change.</param>
    /// <returns>Whether ownership remained current through assignment.</returns>
    private bool TryCommitTemplateRoot(FrameworkElement root, ulong version, out VisualParentChange notification)
    {
        notification = default;
        try
        {
            if (!AssignOwner(root, version))
            {
                return false;
            }

            notification = CommitChildAttachment(root, VisualChildren.Count);
            return true;
        }
        catch (Exception exception)
        {
            Runtime.ExceptionServices.ExceptionDispatchInfo? admissionFailure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            ReleaseFailedTemplateAdmission(root, version, ref admissionFailure);
            admissionFailure?.Throw();
            throw;
        }
    }

    /// <summary>Initializes an attached root only while the request retains ownership.</summary>
    /// <param name="root">The admitted root.</param>
    /// <param name="version">The owning request revision.</param>
    /// <param name="failure">The first initialization failure.</param>
    private void InitializeCurrentTemplateRoot(FrameworkElement root, ulong version, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (!IsCurrentTemplateRoot(root, version) || !ReferenceEquals(root.ParentVisual, this))
        {
            return;
        }

        InitializeSubtreePreservingFailure(root, ref failure);
    }

    /// <summary>Releases a failed pending request while preserving actual attached or newer template ownership.</summary>
    /// <param name="root">The factory result whose admission failed.</param>
    /// <param name="version">The original request revision.</param>
    /// <param name="failure">The first original setup error.</param>
    private void ReleaseFailedTemplateAdmission(FrameworkElement root, ulong version, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (!IsCurrentTemplateRoot(root, version) || _templateRootVersion != version || ReferenceEquals(root.ParentVisual, this))
        {
            return;
        }

        if (root.ParentVisual is not null)
        {
            // An actual callback transferred this root; release only this failed request's fields.
            _templateRoot = null;
            _templateTriggers = null;
            return;
        }

        try
        {
            RetireTemplateRoot();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Retains trigger subscriptions only for the still-current template root.</summary>
    /// <param name="template">The admitted template.</param>
    /// <param name="root">Its actual root.</param>
    /// <param name="version">Its owner revision.</param>
    private void ApplyTemplateTriggers(ControlTemplate template, FrameworkElement root, ulong version)
    {
        if (template.Triggers.Count == 0)
        {
            return;
        }

        var triggers = new TemplateTriggerEvaluator(this, template, () => IsCurrentTemplateRoot(root, version));
        if (!IsCurrentTemplateRoot(root, version))
        {
            triggers.Detach();
            return;
        }

        _templateTriggers = triggers;
    }

    /// <summary>Validates actual owner-thread and visual ancestry before root-field admission.</summary>
    /// <param name="root">The unparented factory result.</param>
    private void ValidateTemplateRoot(FrameworkElement root)
    {
        root.VerifyAccess();
        if (root.ParentVisual is not null)
        {
            throw new InvalidOperationException("A visual already has a parent.");
        }

        for (Visual? ancestor = this; ancestor is not null; ancestor = ancestor.ParentVisual)
        {
            if (ReferenceEquals(ancestor, root))
            {
                throw new InvalidOperationException("A visual cannot contain itself.");
            }
        }
    }

    /// <summary>Checks whether a captured request still owns the active root.</summary>
    /// <param name="root">The admitted root.</param>
    /// <param name="version">The original request revision.</param>
    /// <returns>Whether callbacks have preserved this root's admission.</returns>
    private bool IsCurrentTemplateRoot(FrameworkElement root, ulong version) =>
        version == _templateChangeVersion && ReferenceEquals(_templateRoot, root);

    /// <summary>Clears retired owner fields before callbacks can apply a replacement.</summary>
    private void RetireTemplateRoot()
    {
        var root = _templateRoot;
        var triggers = _templateTriggers;
        var owned = new List<FrameworkElement>();
        if (root is not null)
        {
            CollectOwnedTemplateElements(root, owned);
        }

        _templateRoot = null;
        _templateTriggers = null;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            triggers?.Detach();
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            if (root is not null)
            {
                RemoveChildVisual(root);
            }
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        foreach (var element in owned)
        {
            if (!ReferenceEquals(element.RawTemplatedParent, this) || IsInCurrentTemplate(element))
            {
                continue;
            }

            ReleaseRetiringSpecializedChild(element, ref failure);
            ReleaseRetiringContent(element, ref failure);
            element.RawTemplatedParent = null;
            try
            {
                element.RefreshBindings();
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Releases specialized ownership without preventing the remaining retirement cleanup.</summary>
    /// <param name="element">The retiring template element.</param>
    /// <param name="failure">The first retirement failure.</param>
    private void ReleaseRetiringSpecializedChild(
        FrameworkElement element,
        ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            ReleaseSpecializedTemplateChild(element);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Captures only this template's elements before retirement callbacks can change ancestry.</summary>
    /// <param name="element">The old template subtree.</param>
    /// <param name="owned">The captured owner assignments.</param>
    private void CollectOwnedTemplateElements(FrameworkElement element, List<FrameworkElement> owned)
    {
        if (!ReferenceEquals(element.RawTemplatedParent, this))
        {
            return;
        }

        owned.Add(element);
        foreach (var visual in element.VisualChildren)
        {
            if (visual is FrameworkElement child)
            {
                CollectOwnedTemplateElements(child, owned);
            }
        }

        foreach (var content in FindTemplateDeclaredElements(element))
        {
            if (owned.Contains(content))
            {
                continue;
            }

            CollectOwnedTemplateElements(content, owned);
        }
    }

    /// <summary>Preserves any element that a genuine retirement callback reused in the current template.</summary>
    /// <param name="element">The captured old element.</param>
    /// <returns>Whether the current root still owns this element's ancestry.</returns>
    private bool IsInCurrentTemplate(FrameworkElement element)
    {
        for (Visual? ancestor = element; ancestor is not null; ancestor = ancestor.ParentVisual)
        {
            if (ReferenceEquals(ancestor, _templateRoot))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Assigns template ownership only while the captured request remains current.</summary>
    /// <param name="element">The actual template element.</param>
    /// <param name="version">The original template request revision.</param>
    /// <returns>Whether ownership assignment remains current.</returns>
    private bool AssignOwner(FrameworkElement element, ulong version)
    {
        if (version != _templateChangeVersion)
        {
            return false;
        }

        element.RawTemplatedParent = this;
        element.RefreshBindings();
        if (version != _templateChangeVersion)
        {
            return false;
        }

        var specialized = PrepareTemplateElement(element);
        if (version != _templateChangeVersion)
        {
            return false;
        }

        if (specialized)
        {
            return true;
        }

        return AssignChildOwners(element, version) && AssignTemplateContentOwner(element, version);
    }

    /// <summary>Assigns the owner to the visual children of a template element that belong to the template.</summary>
    /// <param name="element">A part of the template.</param>
    /// <param name="version">The original template request revision.</param>
    /// <returns>Whether ownership assignment remains current.</returns>
    private bool AssignChildOwners(FrameworkElement element, ulong version)
    {
        foreach (var visual in element.VisualChildren)
        {
            if (visual is FrameworkElement child && (child.RawTemplatedParent is null || ReferenceEquals(child.RawTemplatedParent, this)) &&
                !IsSuppliedContent(element, child) && !AssignOwner(child, version))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Assigns the owner to the content a content control of the template was given by the template itself. Such content is part of
    /// the template, but it is no visual child of the content control while that control has a template of its own that has not
    /// presented it yet. Content that comes from a binding belongs to whoever supplied it.
    /// </summary>
    /// <param name="element">An element of the template.</param>
    /// <param name="version">The original template request revision.</param>
    /// <returns>Whether ownership assignment remains current.</returns>
    private bool AssignTemplateContentOwner(FrameworkElement element, ulong version)
    {
        foreach (var content in FindTemplateDeclaredElements(element))
        {
            if ((content.RawTemplatedParent is null || ReferenceEquals(content.RawTemplatedParent, this)) &&
                (!ReferenceEquals(content.ParentVisual, element) || IsSuppliedContent(element, content)) &&
                !AssignOwner(content, version))
            {
                return false;
            }
        }

        return version == _templateChangeVersion;
    }

    /// <summary>Copies ordinary presenter state or delegates a specialized presenter to the derived owner.</summary>
    /// <param name="element">The template element whose owner was assigned.</param>
    /// <returns>Whether generic traversal must stop at this element.</returns>
    private bool PrepareTemplateElement(FrameworkElement element)
    {
        if (element is ContentPresenter presenter)
        {
            presenter.SetTemplateOwner(this);
        }

        return PrepareSpecializedTemplateChild(element);
    }
}
