// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides control behavior.</summary>
public partial class Control : FrameworkElement
{
    /// <summary>Identifies the font family.</summary>
    public static readonly DependencyProperty FontFamilyProperty = Documents.TextElement.FontFamilyProperty.AddOwner(typeof(Control));

    /// <summary>Identifies the font weight.</summary>
    public static readonly DependencyProperty FontWeightProperty = Documents.TextElement.FontWeightProperty.AddOwner(typeof(Control));

    /// <summary>Identifies the font style.</summary>
    public static readonly DependencyProperty FontStyleProperty = Documents.TextElement.FontStyleProperty.AddOwner(typeof(Control));

    /// <summary>Identifies the font stretch.</summary>
    public static readonly DependencyProperty FontStretchProperty = Documents.TextElement.FontStretchProperty.AddOwner(typeof(Control));

    /// <summary>Identifies the font size.</summary>
    public static readonly DependencyProperty FontSizeProperty = Documents.TextElement.FontSizeProperty.AddOwner(typeof(Control));

    /// <summary>Identifies the foreground brush.</summary>
    public static readonly DependencyProperty ForegroundProperty = Documents.TextElement.ForegroundProperty.AddOwner(typeof(Control));

    /// <summary>Identifies the background brush.</summary>
    public static readonly DependencyProperty BackgroundProperty = DependencyProperty.Register(nameof(Background), typeof(Brush), typeof(Control));

    /// <summary>Identifies the default content inset.</summary>
    public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(
        nameof(Padding),
        typeof(Thickness),
        typeof(Control),
        new(default(Thickness)),
        static value => value is Thickness padding && IsValidPadding(padding));

    /// <summary>Identifies the control template.</summary>
    public static readonly DependencyProperty TemplateProperty = DependencyProperty.Register(nameof(Template), typeof(ControlTemplate), typeof(Control));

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
    public double FontSize { get => (double?)GetValue(FontSizeProperty) ?? (double?)FontSizeProperty.DefaultMetadata.DefaultValue ?? double.NaN; set => SetValue(FontSizeProperty, value); }

    /// <summary>Gets or sets the foreground.</summary>
    public Brush Foreground { get => (Brush?)GetValue(ForegroundProperty) ?? Brushes.Black; set => SetValue(ForegroundProperty, value); }

    /// <summary>Gets or sets the background.</summary>
    public Brush? Background { get => (Brush?)GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }

    /// <summary>Gets or sets the space between default content and its control boundary.</summary>
    public Thickness Padding { get => (Thickness?)GetValue(PaddingProperty) ?? default; set => SetValue(PaddingProperty, value); }

    /// <summary>Gets or sets the template.</summary>
    public ControlTemplate? Template { get => (ControlTemplate?)GetValue(TemplateProperty); set => SetValue(TemplateProperty, value); }

    /// <summary>Gets the template root.</summary>
    protected FrameworkElement? TemplateRoot => _templateRoot;

    /// <summary>Performs the apply template operation.</summary>
    /// <returns>The operation result.</returns>
    internal override bool ApplyTemplateCore()
    {
        VerifyAccess();
        var version = _templateChangeVersion;
        var template = Template;
        if (_templateRoot is not null || template is null || template.Factory is not { } factory ||
            version != _templateChangeVersion || _templateFactoryVersion == version)
        {
            return false;
        }

        return ApplyTemplateFactory(template, factory, version);
    }

    /// <summary>Finds an element in the active template.</summary>
    /// <param name="name">The element name.</param>
    /// <returns>The named element or null.</returns>
    internal object? FindTemplateName(string name) => _templateRoot?.FindBindingName(name, this);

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

    /// <summary>Performs the measure core operation.</summary>
    /// <param name = "availableSize">The availableSize value.</param>
    /// <returns>The operation result.</returns>
    [SuppressMessage("Style", "SST1181", Justification = "Retains the legacy RPF protected bridge while dispatching canonical Control overrides through FrameworkElement.")]
    protected override Size MeasureCore(Size availableSize) => base.MeasureCore(availableSize);

    /// <summary>Performs the arrange core operation.</summary>
    /// <param name = "finalSize">The finalSize value.</param>
    [SuppressMessage("Style", "SST1181", Justification = "Retains the legacy RPF protected bridge while dispatching canonical Control overrides through FrameworkElement.")]
    protected override void ArrangeCore(Size finalSize) => base.ArrangeCore(finalSize);

    /// <summary>Measures the active control template.</summary>
    /// <param name="constraint">The available template space.</param>
    /// <returns>The active template's desired size, or zero without a template root.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Control override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Control override parameter name.")]
    protected override Size MeasureOverride(Size constraint) => MeasureControlContent(constraint);

    /// <summary>Arranges the active control template within its allocation.</summary>
    /// <param name="arrangeBounds">The allocated template size.</param>
    /// <returns>The unchanged allocation.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Control override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Control override parameter name.")]
    protected override Size ArrangeOverride(Size arrangeBounds) => ArrangeControlContent(arrangeBounds);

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
        if (e.Property == TemplateProperty && _templateRoot is not null && _templateRootVersion != _templateChangeVersion)
        {
            RetireTemplateRoot();
        }

        if (e.Property != ContentControl.ContentProperty || ReferenceEquals(e.OldValue, e.NewValue))
        {
            RefreshCurrentTemplateOwner();
        }

        InvalidateVisual();
    }

    /// <summary>Validates finite nonnegative content insets.</summary>
    /// <param name="padding">The requested insets.</param>
    /// <returns>Whether every inset is valid.</returns>
    private static bool IsValidPadding(Thickness padding) =>
        double.IsFinite(padding.Left) && padding.Left >= 0
        && double.IsFinite(padding.Top) && padding.Top >= 0
        && double.IsFinite(padding.Right) && padding.Right >= 0
        && double.IsFinite(padding.Bottom) && padding.Bottom >= 0;

    /// <summary>Admits a factory result before binding, ancestry and trigger callbacks can reenter.</summary>
    /// <param name="template">The captured template.</param>
    /// <param name="factory">The captured public factory.</param>
    /// <param name="version">The captured owner revision.</param>
    /// <returns>Whether this request still owns the installed root.</returns>
    private bool ApplyTemplateFactory(ControlTemplate template, Func<Control, FrameworkElement> factory, ulong version)
    {
        var previousFactoryVersion = _templateFactoryVersion;
        _templateFactoryVersion = version;
        try
        {
            var root = factory(this);
            if (version != _templateChangeVersion || !ReferenceEquals(template.Factory, factory))
            {
                return false;
            }

            ValidateTemplateRoot(root);
            _templateRootVersion = version;
            _templateRoot = root;
            VisualParentChange notification;
            try
            {
                if (!AssignOwner(root, version))
                {
                    return false;
                }

                notification = CommitChildAttachment(root, VisualChildren.Count);
            }
            catch (Exception exception)
            {
                Runtime.ExceptionServices.ExceptionDispatchInfo? admissionFailure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
                ReleaseFailedTemplateAdmission(root, version, ref admissionFailure);
                admissionFailure?.Throw();
                throw;
            }

            Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
            CaptureInitializationFailure(notification, ref failure);
            if (IsCurrentTemplateRoot(root, version) && ReferenceEquals(root.VisualParent, this))
            {
                InitializeSubtreePreservingFailure(root, ref failure);
            }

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

            OnApplyTemplate();
            return IsCurrentTemplateRoot(root, version);
        }
        finally
        {
            _templateFactoryVersion = previousFactoryVersion;
        }
    }

    /// <summary>Releases a failed pending request while preserving actual attached or newer template ownership.</summary>
    /// <param name="root">The factory result whose admission failed.</param>
    /// <param name="version">The original request revision.</param>
    /// <param name="failure">The first original setup error.</param>
    private void ReleaseFailedTemplateAdmission(FrameworkElement root, ulong version, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (!IsCurrentTemplateRoot(root, version) || _templateRootVersion != version || ReferenceEquals(root.VisualParent, this))
        {
            return;
        }

        if (root.VisualParent is not null)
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

        var triggers = new TemplateTriggerEvaluator(this, template);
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
        if (root.VisualParent is not null)
        {
            throw new InvalidOperationException("A visual already has a parent.");
        }

        for (Visual? ancestor = this; ancestor is not null; ancestor = ancestor.VisualParent)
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
    }

    /// <summary>Preserves any element that a genuine retirement callback reused in the current template.</summary>
    /// <param name="element">The captured old element.</param>
    /// <returns>Whether the current root still owns this element's ancestry.</returns>
    private bool IsInCurrentTemplate(FrameworkElement element)
    {
        for (Visual? ancestor = element; ancestor is not null; ancestor = ancestor.VisualParent)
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

        if (element is ContentPresenter presenter)
        {
            presenter.SetTemplateOwner(this);
        }

        if (version != _templateChangeVersion)
        {
            return false;
        }

        foreach (var visual in element.VisualChildren)
        {
            if (visual is FrameworkElement child &&
                (child.RawTemplatedParent is null || ReferenceEquals(child.RawTemplatedParent, this)) && !AssignOwner(child, version))
            {
                return false;
            }
        }

        return version == _templateChangeVersion;
    }
}
