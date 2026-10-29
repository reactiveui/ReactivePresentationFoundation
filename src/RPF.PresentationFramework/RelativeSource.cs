// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Describes a binding source relative to its target element.</summary>
[Markup.MarkupExtensionReturnType(typeof(RelativeSource))]
public class RelativeSource : Markup.MarkupExtension, ISupportInitialize
{
    /// <summary>Stores the lazily created previous-data source.</summary>
    private static RelativeSource? _previousData;

    /// <summary>Stores the lazily created self source.</summary>
    private static RelativeSource? _self;

    /// <summary>Stores the lazily created templated-parent source.</summary>
    private static RelativeSource? _templatedParent;

    /// <summary>Stores the immutable mode after initialization.</summary>
    private RelativeSourceMode _mode = RelativeSourceMode.FindAncestor;

    /// <summary>Stores the selected ancestor occurrence.</summary>
    private int _ancestorLevel = -1;

    /// <summary>Stores the requested ancestor type.</summary>
    private Type? _ancestorType;

    /// <summary>Initializes a new instance of the <see cref="RelativeSource"/> class.</summary>
    public RelativeSource() { }

    /// <summary>Initializes a new instance of the <see cref="RelativeSource"/> class in the specified mode.</summary>
    /// <param name="mode">The relative source mode.</param>
    public RelativeSource(RelativeSourceMode mode) => InitializeMode(mode);

#nullable disable annotations
    /// <summary>Initializes a new instance of the <see cref="RelativeSource"/> class with ancestor qualifiers.</summary>
    /// <param name="mode">The ancestor source mode.</param>
    /// <param name="ancestorType">The required ancestor type.</param>
    /// <param name="ancestorLevel">The one-based matching occurrence.</param>
    public RelativeSource(RelativeSourceMode mode, Type ancestorType, int ancestorLevel)
        : this(mode)
    {
#nullable restore annotations
        AncestorType = ancestorType;
        AncestorLevel = ancestorLevel;
    }

#nullable disable annotations
    /// <summary>Gets the shared source selecting the previous displayed data occurrence.</summary>
    public static RelativeSource PreviousData
    {
        get
        {
            _previousData ??= new(RelativeSourceMode.PreviousData);
            return _previousData;
        }
    }

    /// <summary>Gets the shared source selecting the target itself.</summary>
    public static RelativeSource Self
    {
        get
        {
            _self ??= new(RelativeSourceMode.Self);
            return _self;
        }
    }

    /// <summary>Gets the shared source selecting the target's template owner.</summary>
    public static RelativeSource TemplatedParent
    {
        get
        {
            _templatedParent ??= new(RelativeSourceMode.TemplatedParent);
            return _templatedParent;
        }
    }
#nullable restore annotations

    /// <summary>Gets or sets the mode before it is initialized.</summary>
    [Markup.ConstructorArgument("mode")]
    public RelativeSourceMode Mode
    {
        get => _mode;
        set
        {
            if (_ancestorLevel == -1)
            {
                InitializeMode(value);
            }
            else if (value != _mode)
            {
                throw new InvalidOperationException(
                    "RelativeSource.Mode is immutable after initialization; instead of changing the Mode on this instance, " +
                    "create a new RelativeSource or use a different static instance.");
            }
        }
    }

#nullable disable annotations
    /// <summary>Gets or sets the ancestor type required by an ancestor source.</summary>
    public Type AncestorType
    {
#nullable restore annotations
        get => _ancestorType!;
        set => SetAncestorType(value);
    }

    /// <summary>Gets or sets the one-based matching ancestor occurrence.</summary>
    public int AncestorLevel
    {
        get => _ancestorLevel;
        set => SetAncestorLevel(value);
    }

#nullable disable annotations
    /// <inheritdoc/>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
#nullable restore annotations
        return Mode switch
        {
            RelativeSourceMode.Self => Self,
            RelativeSourceMode.TemplatedParent => TemplatedParent,
            RelativeSourceMode.PreviousData => PreviousData,
            _ => this,
        };
    }

    /// <summary>Reports whether the source serializes an ancestor type.</summary>
    /// <returns>Whether this is an ancestor source.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeAncestorType() => Mode == RelativeSourceMode.FindAncestor;

    /// <summary>Reports whether the source serializes an ancestor level.</summary>
    /// <returns>Whether this is an ancestor source.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeAncestorLevel() => ShouldSerializeAncestorType();

    void ISupportInitialize.BeginInit() { }

    void ISupportInitialize.EndInit() => ValidateInitialization();

    /// <summary>Sets the ancestor type and implicitly initializes the ancestor mode.</summary>
    /// <param name="value">The requested ancestor type.</param>
    private void SetAncestorType(Type? value)
    {
        if (_ancestorLevel == -1)
        {
            AncestorLevel = 1;
        }

        if (_mode != RelativeSourceMode.FindAncestor && value is not null)
        {
            throw new InvalidOperationException("RelativeSource is not in FindAncestor mode.");
        }

        if (_mode != RelativeSourceMode.FindAncestor)
        {
            return;
        }

        _ancestorType = value;
    }

    /// <summary>Sets the ancestor occurrence and implicitly initializes the ancestor mode.</summary>
    /// <param name="value">The requested ancestor occurrence.</param>
    private void SetAncestorLevel(int value)
    {
        if (_mode != RelativeSourceMode.FindAncestor && value != 0)
        {
            throw new InvalidOperationException("RelativeSource is not in FindAncestor mode.");
        }

        if (_mode != RelativeSourceMode.FindAncestor)
        {
            return;
        }

        if (value < 1)
        {
            throw new ArgumentOutOfRangeException("AncestorLevel cannot be set to less than 1.");
        }

        _ancestorLevel = value;
    }

    /// <summary>Validates and permanently selects a source mode.</summary>
    /// <param name="mode">The selected source mode.</param>
    private void InitializeMode(RelativeSourceMode mode)
    {
        if (mode is < RelativeSourceMode.PreviousData or > RelativeSourceMode.FindAncestor)
        {
            throw new ArgumentException("Invalid value for RelativeSourceMode enum.", nameof(mode));
        }

        _mode = mode;
        _ancestorLevel = mode == RelativeSourceMode.FindAncestor ? 1 : 0;
    }

    /// <summary>Requires a usable ancestor type when initialization is completed.</summary>
    private void ValidateInitialization()
    {
        if (_ancestorLevel == -1)
        {
            throw new InvalidOperationException("Mode must be specified for RelativeSource.");
        }

        if (_mode != RelativeSourceMode.FindAncestor || AncestorType is not null)
        {
            return;
        }

        throw new InvalidOperationException("AncestorType must be specified for RelativeSource in FindAncestor mode.");
    }
}
