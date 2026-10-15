// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Describes framework property defaults and binding behavior.</summary>
public sealed class FrameworkPropertyMetadata : UIPropertyMetadata
{
    /// <summary>Initializes a new instance of the <see cref="FrameworkPropertyMetadata"/> class.</summary>
    public FrameworkPropertyMetadata()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FrameworkPropertyMetadata"/> class.</summary>
    /// <param name="defaultValue">The property's default value.</param>
    public FrameworkPropertyMetadata(object? defaultValue)
        : this(defaultValue, FrameworkPropertyMetadataOptions.None)
    {
        HasExplicitLayoutFlags = false;
    }

    /// <summary>Initializes a new instance of the <see cref="FrameworkPropertyMetadata"/> class.</summary>
    /// <param name="defaultValue">The property's default value.</param>
    /// <param name="flags">The framework behavior.</param>
    public FrameworkPropertyMetadata(object? defaultValue, FrameworkPropertyMetadataOptions flags)
        : base(defaultValue)
    {
        HasExplicitLayoutFlags = true;
        BindsTwoWayByDefault = (flags & FrameworkPropertyMetadataOptions.BindsTwoWayByDefault) != 0;
        Inherits = (flags & FrameworkPropertyMetadataOptions.Inherits) != 0;
        AffectsMeasure = (flags & FrameworkPropertyMetadataOptions.AffectsMeasure) != 0;
        AffectsArrange = (flags & FrameworkPropertyMetadataOptions.AffectsArrange) != 0;
        AffectsParentMeasure = (flags & FrameworkPropertyMetadataOptions.AffectsParentMeasure) != 0;
        AffectsParentArrange = (flags & FrameworkPropertyMetadataOptions.AffectsParentArrange) != 0;
        AffectsRender = (flags & FrameworkPropertyMetadataOptions.AffectsRender) != 0;
    }

    /// <summary>Initializes a new instance of the <see cref="FrameworkPropertyMetadata"/> class.</summary>
    /// <param name="defaultValue">The property's default value.</param>
    /// <param name="flags">The framework behavior.</param>
    /// <param name="propertyChangedCallback">The callback for effective value changes.</param>
    public FrameworkPropertyMetadata(object? defaultValue, FrameworkPropertyMetadataOptions flags, PropertyChangedCallback? propertyChangedCallback)
        : this(defaultValue, flags)
    {
        PropertyChangedCallback = propertyChangedCallback;
    }

    /// <summary>Gets or sets whether changes invalidate desired size.</summary>
    public bool AffectsMeasure
    {
        get;
        set
        {
            VerifyMutable();
            field = value;
        }
    }

    /// <summary>Gets or sets whether changes invalidate arrangement.</summary>
    public bool AffectsArrange
    {
        get;
        set
        {
            VerifyMutable();
            field = value;
        }
    }

    /// <summary>Gets or sets whether changes invalidate the parent's desired size.</summary>
    public bool AffectsParentMeasure
    {
        get;
        set
        {
            VerifyMutable();
            field = value;
        }
    }

    /// <summary>Gets or sets whether changes invalidate the parent's arrangement.</summary>
    public bool AffectsParentArrange
    {
        get;
        set
        {
            VerifyMutable();
            field = value;
        }
    }

    /// <summary>Gets or sets whether changes invalidate rendering.</summary>
    public bool AffectsRender
    {
        get;
        set
        {
            VerifyMutable();
            field = value;
        }
    }

    /// <summary>Gets or sets whether bindings update the source by default.</summary>
    public bool BindsTwoWayByDefault
    {
        get;
        set
        {
            VerifyMutable();
            field = value;
        }
    }

    /// <summary>Gets or sets whether effective values pass to descendant elements.</summary>
    public bool Inherits
    {
        get;
        set
        {
            VerifyMutable();
            field = value;
        }
    }

    /// <summary>Gets or sets the default source update timing.</summary>
    public Data.UpdateSourceTrigger DefaultUpdateSourceTrigger
    {
        get;
        set
        {
            VerifyMutable();
            field = value;
        }
    } = Data.UpdateSourceTrigger.PropertyChanged;

    /// <summary>Gets whether layout effects were explicitly supplied.</summary>
    internal bool HasExplicitLayoutFlags { get; }

    /// <summary>Rejects framework flag changes after property registration.</summary>
    private void VerifyMutable()
    {
        if (!IsSealed)
        {
            return;
        }

        throw new InvalidOperationException("The property metadata is already sealed.");
    }
}
