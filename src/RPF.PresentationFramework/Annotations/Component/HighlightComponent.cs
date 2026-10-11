// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Component/HighlightComponent.cs.
using System.Windows.Annotations;
using System.Xml;

namespace MS.Internal.Annotations.Component;

/// <summary>
/// The annotation component of highlights. It adds the text of its attached annotation to the highlight layer of the text container, which the text boxes draw,
/// so the component itself has nothing to draw.
/// </summary>
internal sealed class HighlightComponent : FrameworkElement, IAnnotationComponent, IHighlightRange
{
    /// <summary>The name of the cargo resource that holds the colours.</summary>
    public const string HighlightResourceName = "Highlight";

    /// <summary>The name of the element of the cargo that holds the colours.</summary>
    public const string ColorsContentName = "Colors";

    /// <summary>The name of the attribute that holds the colour.</summary>
    public const string BackgroundAttributeName = "Background";

    /// <summary>The name of the attribute that holds the colour while the highlight is active.</summary>
    public const string ActiveBackgroundAttributeName = "ActiveBackground";

    /// <summary>The colour of a highlight that has none in its cargo.</summary>
    private static readonly Color DefaultBackgroundColor = Color.FromArgb(0x33, 0xFF, 0xFF, 0x00);

    /// <summary>The colour of an active highlight that has none in its cargo.</summary>
    private static readonly Color DefaultActiveBackgroundColor = Color.FromArgb(0x33, 0x9A, 0xCD, 0x32);

    /// <summary>The qualified name of the annotation type of highlights.</summary>
    private static readonly XmlQualifiedName HighlightName = new("Highlight", AnnotationXml.BaseNamespace);

    /// <summary>The annotation type that the component accepts.</summary>
    private readonly XmlQualifiedName _type = HighlightName;

    /// <summary>The priority among overlapping highlights, the highest is drawn.</summary>
    private readonly int _priority;

    /// <summary>Whether only the content of tables, figures and floaters is highlighted.</summary>
    private readonly bool _highlightContent = true;

    /// <summary>The colour of the highlight.</summary>
    private Color _background;

    /// <summary>The colour of the highlight while it is active.</summary>
    private Color _selectedBackground;

    /// <summary>The text that is highlighted.</summary>
    private IAnchorRange? _range;

    /// <summary>The layer that draws the highlight: the one that the annotated element gives, or the one of the text container of the range.</summary>
    private AnnotationHighlightLayer? _layer;

    /// <summary>The attached annotation that the component shows.</summary>
    private IAttachedAnnotation? _attachedAnnotation;

    /// <summary>Whether the highlight is active.</summary>
    private bool _active;

    /// <summary>Initializes a new instance of the <see cref="HighlightComponent"/> class.</summary>
    public HighlightComponent()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="HighlightComponent"/> class with a priority and an annotation type.</summary>
    /// <param name="priority">The priority of the highlight.</param>
    /// <param name="highlightContent">True to highlight only the content of tables, figures and floaters.</param>
    /// <param name="type">The annotation type that the component accepts.</param>
    public HighlightComponent(int priority, bool highlightContent, XmlQualifiedName type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _priority = priority;
        _type = type;
        _highlightContent = highlightContent;
    }

    /// <summary>Gets the qualified name of the annotation type of highlights.</summary>
    public static XmlQualifiedName TypeName => HighlightName;

    /// <summary>Gets a copy of the list of attached annotations of the component.</summary>
    public IList<IAttachedAnnotation> AttachedAnnotations => _attachedAnnotation is null ? [] : [_attachedAnnotation];

    /// <summary>Gets or sets the context the component is hosted in.</summary>
    public IPresentationContext? PresentationContext { get; set; }

    /// <summary>Gets or sets the z-order, which highlights do not have.</summary>
    public int ZOrder { get => -1; set => _ = value; }

    /// <summary>Gets or sets the colour of the highlight when the annotation has none.</summary>
    public Color DefaultBackground { get; set; } = DefaultBackgroundColor;

    /// <summary>Gets or sets the colour of the active highlight when the annotation has none.</summary>
    public Color DefaultActiveBackground { get; set; } = DefaultActiveBackgroundColor;

    /// <summary>Gets the element that the component is attached to.</summary>
    public UIElement? AnnotatedElement => _attachedAnnotation?.Parent as UIElement;

    /// <summary>Gets or sets a value indicating whether the content of the annotated element changed.</summary>
    public bool IsDirty { get; set; } = true;

    /// <summary>Gets the colour of the highlight.</summary>
    Color IHighlightRange.Background => _background;

    /// <summary>Gets the colour of the highlight while it is active.</summary>
    Color IHighlightRange.SelectedBackground => _selectedBackground;

    /// <summary>Gets the text that is highlighted.</summary>
    IAnchorRange IHighlightRange.Range => _range!;

    /// <summary>Gets the priority of the highlight.</summary>
    int IHighlightRange.Priority => _priority;

    /// <summary>Gets a value indicating whether only the content of tables, figures and floaters is highlighted.</summary>
    bool IHighlightRange.HighlightContent => _highlightContent;

    /// <summary>The highlight uses the highlight layer of the text, so no transformation is needed.</summary>
    /// <param name="transform">The transform to the annotated element.</param>
    /// <returns>The same transform.</returns>
    public GeneralTransform? GetDesiredTransform(GeneralTransform transform) => transform;

    /// <summary>Adds the text of an attached annotation to the highlight layer of its text container.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    public void AddAttachedAnnotation(IAttachedAnnotation attachedAnnotation)
    {
        if (_attachedAnnotation is not null)
        {
            throw new ArgumentException("A highlight component holds one attached annotation.", nameof(attachedAnnotation));
        }

        var anchor = CheckInputData(attachedAnnotation);
        GetColors(attachedAnnotation.Annotation, out _background, out _selectedBackground);
        _range = anchor;
        _attachedAnnotation = attachedAnnotation;
        var layer = AnnotatedElement?.GetValue(AnnotationService.HighlightLayerProperty) as AnnotationHighlightLayer ?? anchor.GetOrCreateHighlightLayer();
        _layer = layer;
        attachedAnnotation.Annotation.CargoChanged += OnAnnotationUpdated;
        layer.AddRange(this);
        IsHitTestVisible = false;
        InvalidateHighlights();
    }

    /// <summary>Removes the text of an attached annotation from the highlight layer.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    public void RemoveAttachedAnnotation(IAttachedAnnotation attachedAnnotation)
    {
        ArgumentNullException.ThrowIfNull(attachedAnnotation);
        if (!ReferenceEquals(attachedAnnotation, _attachedAnnotation))
        {
            throw new ArgumentException("The attached annotation is not the one of the component.", nameof(attachedAnnotation));
        }

        _ = CheckInputData(attachedAnnotation);
        attachedAnnotation.Annotation.CargoChanged -= OnAnnotationUpdated;
        _layer?.RemoveRange(this);
        InvalidateHighlights();
        _attachedAnnotation = null;
    }

    /// <summary>Is not supported: the component manager replaces the component of an attached annotation whose anchor changed.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    /// <param name="previousAttachedAnchor">The previous anchor.</param>
    /// <param name="previousAttachmentLevel">The previous attachment level.</param>
    public void ModifyAttachedAnnotation(IAttachedAnnotation attachedAnnotation, object? previousAttachedAnchor, AttachmentLevel previousAttachmentLevel) =>
        throw new NotSupportedException("A highlight component does not modify an attached annotation.");

    /// <summary>Reads the colours of a highlight from the cargo of its annotation, and leaves a colour that the cargo has not as it is.</summary>
    /// <param name="annotation">The annotation.</param>
    /// <param name="backgroundColor">The colour of the highlight.</param>
    /// <param name="activeBackgroundColor">The colour of the active highlight.</param>
    internal static void GetCargoColors(Annotation annotation, ref Color? backgroundColor, ref Color? activeBackgroundColor)
    {
        ArgumentNullException.ThrowIfNull(annotation);
        foreach (var cargo in annotation.Cargos)
        {
            if (cargo.Name != HighlightResourceName)
            {
                continue;
            }

            foreach (var content in cargo.Contents)
            {
                if (content.LocalName != ColorsContentName || content.NamespaceURI != AnnotationXml.BaseNamespace)
                {
                    continue;
                }

                if (content.Attributes[BackgroundAttributeName] is { } background)
                {
                    backgroundColor = Color.Parse(background.Value);
                }

                if (content.Attributes[ActiveBackgroundAttributeName] is { } activeBackground)
                {
                    activeBackgroundColor = Color.Parse(activeBackground.Value);
                }
            }
        }
    }

    /// <summary>Activates or deactivates the highlight, which draws it in its active colour.</summary>
    /// <param name="active">True to activate it.</param>
    internal void Activate(bool active)
    {
        if (_active == active)
        {
            return;
        }

        if (_attachedAnnotation is null || _range is null)
        {
            throw new InvalidOperationException("The highlight has no attached annotation to activate.");
        }

        _layer?.ActivateRange(this, active);
        _active = active;
        InvalidateHighlights();
    }

    /// <summary>Tests whether a text range overlaps the whole anchor of the highlight, including the part that is not visible.</summary>
    /// <param name="selection">The text range.</param>
    /// <returns>True when they overlap.</returns>
    internal bool IsSelected(IAnchorSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        return _attachedAnnotation?.FullyAttachedAnchor is IAnchorRange fullAnchor && selection.IsOverlapping(fullAnchor);
    }

    /// <summary>Gets the colours of a highlight from its annotation, with the default colours for those that it has not.</summary>
    /// <param name="annotation">The annotation.</param>
    /// <param name="backgroundColor">The colour of the highlight.</param>
    /// <param name="activeBackgroundColor">The colour of the active highlight.</param>
    private void GetColors(Annotation annotation, out Color backgroundColor, out Color activeBackgroundColor)
    {
        Color? background = DefaultBackground;
        Color? activeBackground = DefaultActiveBackground;
        GetCargoColors(annotation, ref background, ref activeBackground);
        backgroundColor = background ?? DefaultBackground;
        activeBackgroundColor = activeBackground ?? DefaultActiveBackground;
    }

    /// <summary>Checks the attached annotation of the component and gets the anchor.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    /// <returns>The anchor, which is a text anchor.</returns>
    private IAnchorRange CheckInputData(IAttachedAnnotation attachedAnnotation)
    {
        ArgumentNullException.ThrowIfNull(attachedAnnotation);
        if (attachedAnnotation.AttachedAnchor is not IAnchorRange anchor || anchor is TextAnchor { Start: null })
        {
            throw new ArgumentException("The attached anchor is not a text anchor.", nameof(attachedAnnotation));
        }

        if (!_type.Equals(attachedAnnotation.Annotation.AnnotationType))
        {
            throw new ArgumentException("The annotation type is not the type of the highlight component.", nameof(attachedAnnotation));
        }

        return anchor;
    }

    /// <summary>Draws the highlights of the annotated element again.</summary>
    private void InvalidateHighlights() => HighlightSurfaces.Invalidate(AnnotatedElement);

    /// <summary>Applies the colours that the cargo of the annotation has now.</summary>
    /// <param name="sender">The annotation.</param>
    /// <param name="args">The change of the cargo.</param>
    private void OnAnnotationUpdated(object? sender, AnnotationResourceChangedEventArgs args)
    {
        if (_attachedAnnotation is null || _range is null)
        {
            return;
        }

        GetColors(args.Annotation, out var background, out var activeBackground);
        if (_background.Equals(background) && _selectedBackground.Equals(activeBackground))
        {
            return;
        }

        _background = background;
        _selectedBackground = activeBackground;
        _layer?.ModifiedRange(this);
        InvalidateHighlights();
    }
}
