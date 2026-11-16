// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Media.Media3D;

/// <summary>Associates shareable model content with an owned tree of three-dimensional visuals.</summary>
[ContentProperty("Children")]
public class ModelVisual3D : Visual3D, IAddChild
{
    /// <summary>Identifies the model content dependency property.</summary>
    public static readonly DependencyProperty ContentProperty = DependencyProperty.Register(
        nameof(Content),
        typeof(Model3D),
        typeof(ModelVisual3D),
        new(null));

    /// <summary>Identifies the inherited transform dependency property.</summary>
    public static new readonly DependencyProperty TransformProperty = Visual3D.TransformProperty;

    /// <summary>Stores the children value.</summary>
    private Visual3DCollection? _children;

    /// <summary>Gets the owned child visual collection.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public Visual3DCollection Children
    {
        get
        {
            VerifyAccess();
            return _children ??= new(this);
        }
    }

    /// <summary>Gets or sets the shareable model content.</summary>
    public Model3D? Content
    {
        get => GetValue(ContentProperty) as Model3D;
        set => SetValue(ContentProperty, value);
    }

    /// <summary>Gets or sets the local transform.</summary>
    public new Transform3D Transform
    {
        get => base.Transform;
        set => base.Transform = value;
    }

    /// <summary>Adds a child visual supplied by markup.</summary>
    /// <param name="value">The child visual to add.</param>
    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value is not Visual3D visual)
        {
            throw new ArgumentException($"Parameter is unexpected type '{value.GetType()}'. Expected type is '{typeof(Visual3D)}'.", nameof(value));
        }

        Children.Add(visual);
    }

    /// <summary>Accepts only white space supplied by markup.</summary>
    /// <param name="text">The text to add.</param>
    void IAddChild.AddText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        foreach (var character in text)
        {
            if (!char.IsWhiteSpace(character))
            {
                throw new InvalidOperationException($"'{GetType().Name}' object cannot have text content.");
            }
        }
    }

    /// <inheritdoc/>
    protected sealed override int Visual3DChildrenCount => _children?.Count ?? 0;

    /// <inheritdoc/>
    protected sealed override Visual3D GetVisual3DChild(int index) => Children[index];

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (!ReferenceEquals(e.Property, ContentProperty))
        {
            return;
        }

        Visual3DModel = e.NewValue as Model3D;
    }
}
