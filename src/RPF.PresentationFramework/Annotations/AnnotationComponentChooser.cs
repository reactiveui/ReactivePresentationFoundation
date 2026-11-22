// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Annotations/AnnotationComponentChooser.cs.
using MS.Internal.Annotations;
using MS.Internal.Annotations.Component;

namespace System.Windows.Annotations;

/// <summary>Chooses the annotation component that shows an attached annotation: a highlight component, or a sticky note control of the type of the note.</summary>
internal sealed class AnnotationComponentChooser
{
    /// <summary>Whether the chooser creates components.</summary>
    private readonly bool _choosesComponents;

    /// <summary>Initializes a new instance of the <see cref="AnnotationComponentChooser"/> class that creates the components of WPF.</summary>
    internal AnnotationComponentChooser()
        : this(true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AnnotationComponentChooser"/> class.</summary>
    /// <param name="choosesComponents">True to create the components of WPF, false to create none.</param>
    private AnnotationComponentChooser(bool choosesComponents) => _choosesComponents = choosesComponents;

    /// <summary>Gets a chooser that creates no component, which switches the annotation components off for the subtree that it is set on.</summary>
    internal static AnnotationComponentChooser None { get; } = new(false);

    /// <summary>Creates the component for an attached annotation.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    /// <returns>The component, or null when the annotation type has none.</returns>
    internal IAnnotationComponent? ChooseAnnotationComponent(IAttachedAnnotation attachedAnnotation)
    {
        ArgumentNullException.ThrowIfNull(attachedAnnotation);
        if (!_choosesComponents)
        {
            return null;
        }

        var type = attachedAnnotation.Annotation.AnnotationType;
        if (type == StickyNoteControl.TextSchemaName)
        {
            return new StickyNoteControl(StickyNoteType.Text);
        }

        if (type == StickyNoteControl.InkSchemaName)
        {
            return new StickyNoteControl(StickyNoteType.Ink);
        }

        return type == HighlightComponent.TypeName ? new HighlightComponent() : null;
    }
}
