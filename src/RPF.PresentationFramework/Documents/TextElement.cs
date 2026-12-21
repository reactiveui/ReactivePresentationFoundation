// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Documents;

/// <summary>Provides inheritable formatting and ownership for flow content.</summary>
public abstract partial class TextElement : FrameworkContentElement
{
    /// <summary>Identifies the font family.</summary>
    public static readonly DependencyProperty FontFamilyProperty = DependencyProperty.RegisterAttached(
        nameof(FontFamily),
        typeof(FontFamily),
        typeof(TextElement),
        new FrameworkPropertyMetadata(
            new FontFamily("Segoe UI"),
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
        static value => value is FontFamily);

    /// <summary>Identifies the font size.</summary>
    public static readonly DependencyProperty FontSizeProperty = DependencyProperty.RegisterAttached(
        nameof(FontSize),
        typeof(double),
        typeof(TextElement),
        new FrameworkPropertyMetadata(
            DefaultFontSize,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
        static value => value is double size && size >= MinimumFontSize && size <= MaximumFontSize);

    /// <summary>Identifies the font weight.</summary>
    public static readonly DependencyProperty FontWeightProperty = DependencyProperty.RegisterAttached(
        nameof(FontWeight),
        typeof(FontWeight),
        typeof(TextElement),
        new FrameworkPropertyMetadata(
            FontWeights.Normal,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the font style.</summary>
    public static readonly DependencyProperty FontStyleProperty = DependencyProperty.RegisterAttached(
        nameof(FontStyle),
        typeof(FontStyle),
        typeof(TextElement),
        new FrameworkPropertyMetadata(
            FontStyles.Normal,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the font stretch.</summary>
    public static readonly DependencyProperty FontStretchProperty = DependencyProperty.RegisterAttached(
        nameof(FontStretch),
        typeof(FontStretch),
        typeof(TextElement),
        new FrameworkPropertyMetadata(
            FontStretches.Normal,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the foreground brush.</summary>
    public static readonly DependencyProperty ForegroundProperty = DependencyProperty.RegisterAttached(
        nameof(Foreground),
        typeof(Brush),
        typeof(TextElement),
        new FrameworkPropertyMetadata(
            Brushes.Black,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the background brush.</summary>
    public static readonly DependencyProperty BackgroundProperty = DependencyProperty.Register(nameof(Background), typeof(Brush), typeof(TextElement));

    /// <summary>Identifies effects applied to the text.</summary>
    public static readonly DependencyProperty TextEffectsProperty = DependencyProperty.Register(
        nameof(TextEffects),
        typeof(TextEffectCollection),
        typeof(TextElement),
        CreateTextEffectsMetadata());

    /// <summary>Identifies text decoration lines.</summary>
    internal static readonly DependencyProperty TextDecorationsProperty = DependencyProperty.Register(
        nameof(TextDecorations),
        typeof(TextDecorationCollection),
        typeof(Inline),
        CreateInlineDecorationsMetadata());

    /// <summary>Defines the default font size.</summary>
    private const double DefaultFontSize = 12;

    /// <summary>The smallest font size supported by native text units.</summary>
    private const double MinimumFontSize = 1.0 / 300;

    /// <summary>The largest font size accepted by native text formatting.</summary>
    private const double MaximumFontSize = 160_000;

    /// <summary>Stores the supported formatting properties.</summary>
    private static readonly DependencyProperty[] FormattingProperties =
    [
        FontFamilyProperty,
        FontSizeProperty,
        FontWeightProperty,
        FontStyleProperty,
        FontStretchProperty,
        ForegroundProperty,
        BackgroundProperty,
        TextDecorationsProperty,
    ];

    /// <summary>Counts explicit subtree refreshes to avoid repeated descendant publication.</summary>
    private int _inheritanceRefreshDepth;

    /// <summary>Counts committed property publications, including observer-triggered local edits.</summary>
    private int _propertyChangeDepth;

    /// <summary>Identifies the publication depth belonging to a derived formatting refresh.</summary>
    private int _derivedPropertyChangeDepth;

    /// <summary>The lazily created container when this element is a detached root.</summary>
    private TextContainer? _detachedTextContainer;

    /// <summary>Gets or sets effects applied to the text.</summary>
#nullable disable annotations
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2305", Justification = "WPF requires a replaceable TextEffects collection.")]
    public TextEffectCollection TextEffects { get => (TextEffectCollection)GetValue(TextEffectsProperty); set => SetValue(TextEffectsProperty, value); }
#nullable restore annotations

    /// <summary>Gets or sets the font family.</summary>
    public FontFamily FontFamily { get => (FontFamily)GetValue(FontFamilyProperty)!; set => SetValue(FontFamilyProperty, value); }

    /// <summary>Gets or sets the font size.</summary>
    [TypeConverter(typeof(FontSizeConverter))]
    public double FontSize { get => (double)GetValue(FontSizeProperty)!; set => SetValue(FontSizeProperty, value); }

    /// <summary>Gets or sets the font weight.</summary>
    public FontWeight FontWeight { get => (FontWeight)GetValue(FontWeightProperty)!; set => SetValue(FontWeightProperty, value); }

    /// <summary>Gets or sets the font style.</summary>
    public FontStyle FontStyle { get => (FontStyle)GetValue(FontStyleProperty)!; set => SetValue(FontStyleProperty, value); }

    /// <summary>Gets or sets the font stretch.</summary>
    public FontStretch FontStretch { get => (FontStretch)GetValue(FontStretchProperty)!; set => SetValue(FontStretchProperty, value); }

    /// <summary>Gets or sets the foreground.</summary>
    public Brush Foreground { get => (Brush)GetValue(ForegroundProperty)!; set => SetValue(ForegroundProperty, value); }

    /// <summary>Gets or sets the background.</summary>
    public Brush? Background { get => (Brush?)GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }

    /// <summary>Gets the start of this element's content.</summary>
    public TextPointer ContentStart => GetTextContainer().GetElementPointer(this, false, false);

    /// <summary>Gets the end of this element's content.</summary>
    public TextPointer ContentEnd => GetTextContainer().GetElementPointer(this, true, false);

    /// <summary>Gets the start of this element.</summary>
    public TextPointer ElementStart => GetTextContainer().GetElementPointer(this, false, true);

    /// <summary>Gets the end of this element.</summary>
    public TextPointer ElementEnd => GetTextContainer().GetElementPointer(this, true, true);

    /// <summary>Gets text decoration lines.</summary>
    internal TextDecorationCollection? TextDecorations => (TextDecorationCollection?)GetValue(TextDecorationsProperty);

    /// <summary>Gets the logical child elements.</summary>
    internal abstract IEnumerable<TextElement> Children { get; }

    /// <summary>Gets the owning document.</summary>
    internal virtual FlowDocument? RootDocument => (PhysicalParent as TextElement)?.RootDocument;

    /// <summary>Gets the physical text-container owner independently of logical inheritance.</summary>
    internal DependencyObject? PhysicalParent { get; private set; }

    /// <summary>Gets or sets whether an inline is publishing its initial host insertion.</summary>
    internal bool IsPublishingContainerInsertion { get; set; }

    /// <summary>Gets the ancestor whose independent decoration range also affects rendered text.</summary>
    internal TextElement? DecorationParent => Parent as TextElement;

    /// <summary>Gets the nearest character background range affecting rendered text.</summary>
    internal Brush? RenderingBackground => Background ?? DecorationParent?.RenderingBackground;

    /// <summary>Provides IsFormattingProperty.</summary>
    /// <param name = "property">The property value.</param>
    /// <returns>The operation result.</returns>
    internal static bool IsFormattingProperty(DependencyProperty property) => Array.IndexOf(FormattingProperties, property) >= 0;

    /// <summary>Gets whether the editing commands apply a property to a range, which are the formatting properties and the font variants of sub and superscript.</summary>
    /// <param name="property">The property.</param>
    /// <returns>Whether a range can take the property.</returns>
    internal static bool IsEditorFormattingProperty(DependencyProperty property) => IsFormattingProperty(property) || ReferenceEquals(property, Typography.VariantsProperty);

    /// <summary>Copies mutable supported formatting values for editor history and clipboard fragments.</summary>
    /// <param name="value">The formatting value.</param>
    /// <returns>The independent formatting value.</returns>
    internal static object? CloneFormattingValue(object? value) => value switch
        {
            SolidColorBrush brush => brush.CloneCurrentValue(),
            TextDecorationCollection decorations => decorations.CloneCurrentValue(),
            TextEffectCollection effects => effects.CloneCurrentValue(),
            _ => value,
        };

    /// <summary>Finds the actual text block owner without retaining detached elements.</summary>
    /// <param name="element">The changed element or inline collection owner.</param>
    /// <param name="textChanged">Whether content rather than formatting changed.</param>
    internal static void NotifyTextBlockChanged(DependencyObject element, bool textChanged)
    {
        for (DependencyObject? current = element; current is not null; current = current switch
        {
            TextElement { Parent: AccessText, PhysicalParent: TextBlock } textElement => textElement.PhysicalParent,
            TextElement textElement => textElement.Parent ?? textElement.PhysicalParent,
            FrameworkContentElement content => content.Parent,
            _ => null,
        })
        {
            if (current is TextBlock block)
            {
                block.OnInlineContentChanged(textChanged);
                return;
            }
        }
    }

    /// <summary>Commits physical ownership and, when requested, logical ownership for a collection mutation.</summary>
    /// <param name="parent">The containing owner.</param>
    /// <param name="setLogicalParent">Whether to commit the logical parent together with the physical owner.</param>
    /// <returns>The immutable logical ownership transition.</returns>
    internal (DependencyObject? OldParent, DependencyObject? Parent, ulong Version) SetContainerParentWithoutNotification(DependencyObject? parent, bool setLogicalParent = true)
    {
        var previousContainer = FindExistingDetachedTextContainer();
        if (PhysicalParent is null && parent is not null && _detachedTextContainer is { } detached)
        {
            detached.ReleaseRoot();
            _detachedTextContainer = null;
        }

        PhysicalParent = parent;
        var change = setLogicalParent
            ? SetParentWithoutNotification(parent)
            : (Parent, Parent, LogicalParentVersion);
        previousContainer?.Invalidate();
        FindExistingDetachedTextContainer()?.Invalidate();
        return change;
    }

    /// <summary>Gets the connected document or detached physical root's text container.</summary>
    /// <returns>The current text container.</returns>
    internal TextContainer GetTextContainer()
    {
        if (RootDocument is { } document)
        {
            return document.TextContainer;
        }

        var root = GetDetachedTextRoot();
        if (root.PhysicalParent is null && root.IsPublishingContainerInsertion)
        {
            throw new InvalidCastException();
        }

        if (root.PhysicalParent is TextBlock host)
        {
            return host.GetTextContainer();
        }

        if (root.PhysicalParent is not null)
        {
            throw new InvalidOperationException("The element is not attached to a text container.");
        }

        return root._detachedTextContainer ??= new(root);
    }

    /// <summary>Finds a detached container only when pointers already require one.</summary>
    /// <returns>The existing container, or null.</returns>
    internal TextContainer? FindExistingDetachedTextContainer()
    {
        if (RootDocument is not null)
        {
            return null;
        }

        var root = GetDetachedTextRoot();
        return root.PhysicalParent is TextBlock host ? host.ExistingTextContainer : root._detachedTextContainer;
    }

    /// <summary>Finds the top physical text element without creating a logical owner.</summary>
    /// <returns>The highest physical text element.</returns>
    internal TextElement GetDetachedTextRoot()
    {
        var root = this;
        while (root.PhysicalParent is TextElement parent)
        {
            root = parent;
        }

        return root;
    }

    /// <summary>Provides GetDocument.</summary>
    /// <returns>The operation result.</returns>
    internal FlowDocument GetDocument() => RootDocument ?? throw new InvalidOperationException("The element is not attached to a document.");

    /// <summary>Records content changes before document mutation starts.</summary>
    /// <param name="args">The pending property change.</param>
    internal virtual void PrepareContentChange(DependencyPropertyChangedEventArgs args)
    {
    }

    /// <summary>Captures an internal content command before entering a property publication.</summary>
    /// <param name="args">The pending property change.</param>
    /// <returns>The optional content command lifetime.</returns>
    internal virtual object? CaptureContentChange(DependencyPropertyChangedEventArgs args) => null;

    /// <summary>Releases an internal content command after its publication scope finishes or fails.</summary>
    /// <param name="state">The captured command lifetime.</param>
    internal virtual void ReleaseContentChange(object? state)
    {
    }

    /// <summary>Refreshes default style values after the owning editor's state changes.</summary>
    internal void RefreshDocumentPresentation()
    {
        using var inheritedRoute = BeginInheritedParentContextRefresh();
        using var propagation = BeginInheritedPropagationScope();
        _inheritanceRefreshDepth++;
        var previousDepth = _derivedPropertyChangeDepth;
        _derivedPropertyChangeDepth = _propertyChangeDepth + 1;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            RefreshOwnPresentation();
            foreach (var property in FormattingProperties)
            {
                if (CanRefreshInheritedProperty(property) && property.GetMetadata(GetType()) is FrameworkPropertyMetadata { Inherits: true })
                {
                    RefreshContentInheritedValue(property);
                }
            }
        }
        catch (Exception exception)
        {
            propagation.StopUnacceptedValues();
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            _inheritanceRefreshDepth--;
            _derivedPropertyChangeDepth = previousDepth;
        }

        RefreshChildrenPreservingFailure(null, ref failure);
        failure?.Throw();
    }

    /// <summary>Captures inherited formatting before an editing ownership change.</summary>
    internal void CaptureEditingInheritance()
    {
        foreach (var property in FormattingProperties)
        {
            if (property.GetMetadata(GetType()) is FrameworkPropertyMetadata { Inherits: true })
            {
                InitializeInheritedObservationStorage(property);
            }
        }
    }

    /// <summary>Publishes an editing ownership phase and stops at the first failed observer.</summary>
    internal void PublishEditingInheritance()
    {
        using var inheritedRoute = BeginInheritedParentContextRefresh();
        using var propagation = BeginInheritedPropagationScope();
        _inheritanceRefreshDepth++;
        var previousDepth = _derivedPropertyChangeDepth;
        _derivedPropertyChangeDepth = _propertyChangeDepth + 1;
        try
        {
            RefreshOwnPresentation();
            foreach (var property in FormattingProperties)
            {
                if (property.GetMetadata(GetType()) is FrameworkPropertyMetadata { Inherits: true })
                {
                    RefreshContentInheritedValue(property);
                }
            }
        }
        finally
        {
            _inheritanceRefreshDepth--;
            _derivedPropertyChangeDepth = previousDepth;
        }

        foreach (var child in Children)
        {
            using var inheritedRefresh = BeginInheritedChildRefresh(child, null);
            child.PublishEditingInheritance();
        }
    }

    /// <summary>Publishes one inherited property throughout the current subtree.</summary>
    /// <param name="property">The inherited property identity.</param>
    internal override void RefreshInheritedProperty(DependencyProperty property)
    {
        if (!CanRefreshInheritedProperty(property))
        {
            return;
        }

        using var propagation = BeginInheritedPropagationScope();
        SynchronizeInheritedParentRoute();
        _inheritanceRefreshDepth++;
        var previousDepth = _derivedPropertyChangeDepth;
        _derivedPropertyChangeDepth = _propertyChangeDepth + 1;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            if (!IsFormattingProperty(property))
            {
                base.RefreshInheritedProperty(property);
            }
            else
            {
                RefreshContentInheritedValue(property);
            }
        }
        catch (Exception exception)
        {
            propagation.StopUnacceptedValues();
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            _inheritanceRefreshDepth--;
            _derivedPropertyChangeDepth = previousDepth;
        }

        if (IsFormattingProperty(property) && propagation.CanPropagate(property))
        {
            RefreshChildrenPreservingFailure(property, ref failure);
        }

        failure?.Throw();
    }

    /// <inheritdoc/>
    /// <returns>The actual document parent or existing formatting owner fallback.</returns>
    internal override DependencyObject? GetContentContextParent() => Parent ?? (PhysicalParent is null ? RootDocument?.FormattingOwner : null);

    /// <inheritdoc/>
    /// <param name="property">The inherited nonformatting identity.</param>
    internal override void RefreshContentContextChildren(DependencyProperty property) => RefreshChildren(property);

    /// <inheritdoc/>
    internal override void RefreshContentResources()
    {
        RefreshContentStyle();
        RefreshDocumentPresentation();
    }

    /// <summary>Publishes a content edit to the actual document or text block owner.</summary>
    /// <param name="textChanged">Whether the plain text projection changed.</param>
    internal void NotifyChanged(bool textChanged = true)
    {
        if (RootDocument is { } document)
        {
            document.NotifyDocumentChanged();
        }
        else
        {
            FindExistingDetachedTextContainer()?.Invalidate();
            NotifyTextBlockChanged(this, textChanged);
        }
    }

    /// <summary>
    /// Publishes a change of the input state of the element, such as the pointer being over it, which paints the content of a document again but lays it out again only
    /// where a style trigger on the state changes values: those changes are published on their own.
    /// </summary>
    internal void NotifyInputStateChanged()
    {
        if (RootDocument is { } document)
        {
            document.PublishInputStateChange();
            return;
        }

        FindExistingDetachedTextContainer()?.Invalidate();
        NotifyTextBlockChanged(this, false);
    }

    /// <summary>Publishes a change of how the content looks that a style, the theme style or a trigger made, which is no edit of the document.</summary>
    internal void NotifyPresentationChanged()
    {
        if (RootDocument is { } document)
        {
            document.PublishPresentationChange();
            return;
        }

        FindExistingDetachedTextContainer()?.Invalidate();
        NotifyTextBlockChanged(this, false);
    }

    /// <summary>Provides CopyFormattingTo.</summary>
    /// <param name = "target">The target value.</param>
    internal void CopyFormattingTo(TextElement target)
    {
        foreach (var property in FormattingProperties)
        {
            if (ReferenceEquals(property, TextDecorationsProperty))
            {
                target.SetValue(property, CopyRenderingDecorations());
            }
            else
            {
                var value = ReferenceEquals(property, BackgroundProperty) ? RenderingBackground : GetValue(property);
                target.SetValue(property, CloneFormattingValue(value));
            }
        }
    }

    /// <summary>Copies the distinct decoration ranges affecting a flattened text snapshot.</summary>
    /// <returns>The independent effective decoration collection.</returns>
    internal TextDecorationCollection CopyRenderingDecorations()
    {
        var decorations = new TextDecorationCollection();
        var locations = 0;
        for (TextElement? element = this; element is not null; element = element.DecorationParent)
        {
            if (element.TextDecorations is not { } ranges)
            {
                continue;
            }

            foreach (var decoration in ranges)
            {
                var location = 1 << (int)decoration.Location;
                if ((locations & location) == 0)
                {
                    locations |= location;
                    decorations.Add(decoration.CloneCurrentValue());
                }
            }
        }

        return decorations;
    }

    /// <summary>Copies explicit formatting while preserving inherited values.</summary>
    /// <param name="target">The independent formatting owner.</param>
    internal void CopyLocalFormattingTo(TextElement target)
    {
        if (HasLocalValue(StyleProperty))
        {
            target.SetValue(StyleProperty, Style);
        }
        else
        {
            target.ClearValue(StyleProperty);
        }

        foreach (var property in FormattingProperties)
        {
            if (HasLocalValue(property))
            {
                target.SetValue(property, CloneFormattingValue(GetValue(property)));
            }
            else
            {
                target.ClearValue(property);
            }
        }

        CopyTextOption(target, LanguageProperty);
        CopyTextOption(target, TextOptions.TextFormattingModeProperty);
        CopyTextOption(target, NumberSubstitution.CultureSourceProperty);
        CopyTextOption(target, NumberSubstitution.CultureOverrideProperty);
        CopyTextOption(target, NumberSubstitution.SubstitutionProperty);

        // TextEffects is render-only and does not inherit, so keep its local ownership
        // alongside snapshots without treating it as an effective formatting value.
        if (HasLocalValue(TextEffectsProperty))
        {
            target.SetValue(TextEffectsProperty, CloneFormattingValue(GetValue(TextEffectsProperty)));
        }
        else
        {
            target.ClearValue(TextEffectsProperty);
        }
    }

    /// <inheritdoc/>
    /// <param name="property">The local property, or null for an enumeration snapshot.</param>
    internal override void ValidateLocalValueRead(DependencyProperty? property)
    {
        if (this is not Run || (property is not null && !ReferenceEquals(property, Run.TextProperty)))
        {
            return;
        }

        var root = GetDetachedTextRoot();
        if (root.PhysicalParent is not null || !root.IsPublishingContainerInsertion ||
            !HasUnmaskedPhysicalValueProjection(Run.TextProperty))
        {
            return;
        }

        throw new InvalidCastException();
    }

    /// <inheritdoc/>
    /// <param name = "dp">The property identity.</param>
#nullable disable annotations
    protected override object GetValueCore(DependencyProperty dp)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(dp);
        VerifyAccess();
        if (ReferenceEquals(dp, Run.TextProperty))
        {
            ValidateLocalValueRead(dp);
        }

        RefreshContentStyle();
        if (!IsFormattingProperty(dp) || HasValueAboveInheritance(dp) || HasEffectiveValueStorage(dp) || HasPromotedInheritedValue(dp))
        {
            return base.GetValueCore(dp);
        }

        return TryGetDefaultStyleValue(dp, out var value) ? value : ResolveFormattingFallback(dp);
    }

    /// <summary>Refreshes this element's context-dependent default style values.</summary>
    protected virtual void RefreshOwnPresentation()
    {
    }

    /// <inheritdoc/>
    /// <param name="args">The pending effective property change.</param>
    /// <returns>The document owning the element before publication.</returns>
    protected override object? BeginPropertyChange(DependencyPropertyChangedEventArgs args)
    {
        if (args.Property.ReadOnly)
        {
            // A read-only property holds the input state of the element, which edits no content and so opens no mutation that moves the layout generation.
            _propertyChangeDepth++;
            return null;
        }

        var content = CaptureContentChange(args);
        _propertyChangeDepth++;
        try
        {
            PrepareContentChange(args);
            var document = RootDocument;
            document?.BeginMutation();
            return content is null ? document : new ContentChangeState(document, content);
        }
        catch
        {
            _propertyChangeDepth--;
            ReleaseContentChange(content);
            throw;
        }
    }

    /// <inheritdoc/>
    /// <param name="state">The document owning the element before publication.</param>
    protected override void EndPropertyChange(object? state)
    {
        var content = state as ContentChangeState;
        try
        {
            var document = content?.Document ?? state as FlowDocument;
            document?.EndMutation();
        }
        finally
        {
            _propertyChangeDepth--;
            ReleaseContentChange(content?.Content);
        }
    }

    /// <inheritdoc/>
    /// <param name="args">The committed effective property change.</param>
    /// <param name="state">The document captured before publication.</param>
    protected override void EndPropertyChange(DependencyPropertyChangedEventArgs args, object? state)
    {
        try
        {
            if ((_inheritanceRefreshDepth == 0 || _propertyChangeDepth != _derivedPropertyChangeDepth) &&
                CanPropagateCurrentInheritedValue(args.Property) && args.Property.GetMetadata(GetType()) is FrameworkPropertyMetadata { Inherits: true })
            {
                RefreshChildren(args.Property);
            }
        }
        finally
        {
            base.EndPropertyChange(args, state);
        }
    }

    /// <inheritdoc/>
    protected override void OnParentChanged()
    {
        var version = LogicalParentVersion;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            base.OnParentChanged();
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        if (LogicalParentVersion == version)
        {
            try
            {
                RefreshDocumentPresentation();
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <inheritdoc/>
    /// <param name="e">The dependency property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        ValidateEqualLocalFormattingChange(e);
        if (!e.IsValueChange || IsStyleSelectionProperty(e.Property) || _propertyChangeDepth == _derivedPropertyChangeDepth)
        {
            return;
        }

        if (TryPublishStateChange(e.Property))
        {
            return;
        }

        if (TryPublishPendingRunText(e.Property))
        {
            return;
        }

        NotifyChanged(ReferenceEquals(e.Property, Run.TextProperty));
    }

    /// <summary>Checks whether a property only selects the style of the element, which does not edit its content.</summary>
    /// <param name="property">The changed property.</param>
    /// <returns>Whether the property is the style or the property that stops the theme style.</returns>
    private static bool IsStyleSelectionProperty(DependencyProperty property) => ReferenceEquals(property, OverridesDefaultStyleProperty) || ReferenceEquals(property, StyleProperty);

    /// <summary>Checks whether formatting metadata requires text-container bookkeeping.</summary>
    /// <param name="metadata">The effective formatting metadata.</param>
    /// <returns>Whether layout or rendering depends on the property.</returns>
    private static bool AffectsTextLayout(FrameworkPropertyMetadata metadata) =>
        metadata.AffectsMeasure || metadata.AffectsArrange || metadata.AffectsParentMeasure ||
        metadata.AffectsParentArrange || metadata.AffectsRender;

    /// <summary>Creates the render-only metadata with an independent mutable default per owner.</summary>
    /// <returns>The unsealed effects metadata.</returns>
    private static FrameworkPropertyMetadata CreateTextEffectsMetadata()
    {
        var metadata = new FrameworkPropertyMetadata { AffectsRender = true };
        metadata.SetDefaultFrom(PropertyMetadata.CreateFreezableDefault(TextEffectCollection.Empty));
        return metadata;
    }

    /// <summary>Reads the attached block size only if the owner contributes a value.</summary>
    /// <param name="property">The formatting property.</param>
    /// <returns>The inherited value or the ordinary fallback.</returns>
    private object? ResolveFormattingFallback(DependencyProperty property) =>
        ReferenceEquals(property, FontSizeProperty) && Parent is TextBlock block && CanInheritFromParent(property, block) &&
        block.ReadInheritanceContribution(property) == InheritanceContribution.Present
            ? block.GetValue(property)
            : ResolveFallbackValue(property);

    /// <summary>Publishes the text of a run whose edit recorded its own spans, which captures no topology again, or leaves a run of a text block to the owner of the block.</summary>
    /// <param name="property">The changed property.</param>
    /// <returns>Whether the change of the property needs no further notification.</returns>
    private bool TryPublishPendingRunText(DependencyProperty property)
    {
        if (!ReferenceEquals(property, Run.TextProperty) || this is not Run { HasPendingPhysicalTextEdit: true })
        {
            return false;
        }

        if (RootDocument is not { } publishing)
        {
            return GetDetachedTextRoot().PhysicalParent is TextBlock;
        }

        publishing.NotifyRecordedRunChange();
        return true;
    }

    /// <summary>Publishes a change of a style value, the input state or the enabled state of the element, which is no content of the document.</summary>
    /// <param name="property">The changed property.</param>
    /// <returns>Whether the change only changes how the element looks and was published.</returns>
    private bool TryPublishStateChange(DependencyProperty property)
    {
        if (!IsApplyingStyleValue && property.ReadOnly)
        {
            NotifyInputStateChanged();
            return true;
        }

        if (!IsApplyingStyleValue && !ReferenceEquals(property, IsEnabledProperty))
        {
            return false;
        }

        NotifyPresentationChanged();
        return true;
    }

    /// <summary>Copies the local value of a text option to another element, or clears it there when this element has none.</summary>
    /// <param name="target">The element that receives the value.</param>
    /// <param name="property">The text option property.</param>
    private void CopyTextOption(TextElement target, DependencyProperty property)
    {
        if (HasLocalValue(property))
        {
            target.SetValue(property, GetValue(property));
        }
        else
        {
            target.ClearValue(property);
        }
    }

    /// <summary>Validates container bookkeeping after an equal local formatting source commits.</summary>
    /// <param name="change">The committed property publication.</param>
    private void ValidateEqualLocalFormattingChange(DependencyPropertyChangedEventArgs change)
    {
        if (change.IsValueChange || !HasLocalValue(change.Property) ||
            change.Property.GetMetadata(GetType()) is not FrameworkPropertyMetadata metadata ||
            !AffectsTextLayout(metadata))
        {
            return;
        }

        var root = GetDetachedTextRoot();
        if (root.PhysicalParent is not null || !root.IsPublishingContainerInsertion)
        {
            return;
        }

        // Equal local formatting changes still require a live text container.
        _ = GetTextContainer();
    }

    /// <summary>Refreshes an ownership snapshot while allowing observers to move children.</summary>
    /// <param name="property">The inherited property, or null to refresh all presentation.</param>
    /// <param name="failure">The first original failure from the owning element.</param>
    private void RefreshChildrenPreservingFailure(DependencyProperty? property, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            RefreshChildren(property);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Refreshes an ownership snapshot while allowing observers to move children.</summary>
    /// <param name="property">The inherited property, or null to refresh all presentation.</param>
    private void RefreshChildren(DependencyProperty? property)
    {
        var version = LogicalParentVersion;
        List<(TextElement Element, ulong Version)> children = [];
        foreach (var child in Children)
        {
            children.Add((child, child.LogicalParentVersion));
        }

        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        foreach (var entry in children)
        {
            var child = entry.Element;
            if (LogicalParentVersion != version || child.LogicalParentVersion != entry.Version || !ReferenceEquals(child.Parent, this))
            {
                continue;
            }

            try
            {
                if (property is null)
                {
                    using var inheritedRefresh = BeginInheritedChildRefresh(child, null);
                    child.RefreshDocumentPresentation();
                }
                else
                {
                    using var inheritedRefresh = BeginInheritedChildRefresh(child, property);
                    child.RefreshInheritedProperty(property);
                }
            }
            catch (Exception exception)
            {
                failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Composes a document mutation with an optional internal content command.</summary>
    /// <param name="Document">The original physical document.</param>
    /// <param name="Content">The internal content command lifetime.</param>
    private sealed record ContentChangeState(FlowDocument? Document, object Content);
}
