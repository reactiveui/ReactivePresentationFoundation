// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Describes a binding source relative to its target element.</summary>
[Markup.MarkupExtensionReturnType(typeof(RelativeSource))]
public class RelativeSource : Markup.MarkupExtension, ISupportInitialize
{
    /// <summary>Distinguishes an uninitialized default source without an extra instance flag.</summary>
    private const RelativeSourceMode UninitializedMode = (RelativeSourceMode)(-1);

    /// <summary>Stores the immutable mode after initialization.</summary>
    private RelativeSourceMode _mode = UninitializedMode;

    /// <summary>Stores the selected ancestor occurrence.</summary>
    private int _ancestorLevel = 1;

    /// <summary>Initializes a new instance of the <see cref="RelativeSource"/> class.</summary>
    public RelativeSource() { }

    /// <summary>Initializes a new instance of the <see cref="RelativeSource"/> class in the specified mode.</summary>
    /// <param name="mode">The relative source mode.</param>
    public RelativeSource(RelativeSourceMode mode) => Mode = mode;

#nullable disable annotations
    /// <summary>Initializes a new instance of the <see cref="RelativeSource"/> class with ancestor qualifiers.</summary>
    /// <param name="mode">The ancestor source mode.</param>
    /// <param name="ancestorType">The required ancestor type.</param>
    /// <param name="ancestorLevel">The one-based matching occurrence.</param>
    public RelativeSource(RelativeSourceMode mode, Type ancestorType, int ancestorLevel)
        : this(mode)
    {
#nullable restore annotations
        if (mode != RelativeSourceMode.FindAncestor)
        {
            return;
        }

        AncestorType = ancestorType;
        AncestorLevel = ancestorLevel;
    }

#nullable disable annotations
    /// <summary>Gets the shared source selecting the previous displayed data occurrence.</summary>
    public static RelativeSource PreviousData { get; } = new(RelativeSourceMode.PreviousData);

    /// <summary>Gets the shared source selecting the target itself.</summary>
    public static RelativeSource Self { get; } = new(RelativeSourceMode.Self);

    /// <summary>Gets the shared source selecting the target's template owner.</summary>
    public static RelativeSource TemplatedParent { get; } = new(RelativeSourceMode.TemplatedParent);
#nullable restore annotations

    /// <summary>Gets or sets the mode before it is initialized.</summary>
    [Markup.ConstructorArgument("mode")]
    public RelativeSourceMode Mode
    {
        get => _mode == UninitializedMode ? RelativeSourceMode.FindAncestor : _mode;
        set => InitializeMode(value);
    }

#nullable disable annotations
    /// <summary>Gets or sets the ancestor type required by an ancestor source.</summary>
    public Type AncestorType
    {
#nullable restore annotations
        get;
        set
        {
            InitializeAncestorMode();
            field = value;
        }
    }

    /// <summary>Gets or sets the one-based matching ancestor occurrence.</summary>
    public int AncestorLevel
    {
        get => _ancestorLevel;
        set
        {
            InitializeAncestorMode();
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            _ancestorLevel = value;
        }
    }

#nullable disable annotations
    /// <inheritdoc/>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
#nullable restore annotations
        ValidateInitialization();
        return Mode switch
        {
            RelativeSourceMode.Self => Self,
            RelativeSourceMode.TemplatedParent => TemplatedParent,
            RelativeSourceMode.PreviousData => PreviousData,
            _ => this,
        };
    }

    /// <summary>Reports whether the source serializes an ancestor type.</summary>
    /// <returns>Whether this is an ancestor source with a specified type.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeAncestorType() => Mode == RelativeSourceMode.FindAncestor && AncestorType is not null;

    /// <summary>Reports whether the source serializes a nondefault ancestor level.</summary>
    /// <returns>Whether an ancestor source selects a level other than one.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeAncestorLevel() => Mode == RelativeSourceMode.FindAncestor && AncestorLevel != 1;

    void ISupportInitialize.BeginInit() { }

    void ISupportInitialize.EndInit() => ValidateInitialization();

    /// <summary>Validates and permanently selects a source mode.</summary>
    /// <param name="value">The selected source mode.</param>
    private void InitializeMode(RelativeSourceMode value)
    {
        if (value is < RelativeSourceMode.PreviousData or > RelativeSourceMode.FindAncestor)
        {
            throw new ArgumentException("The relative source mode is invalid.", nameof(value));
        }

        if (_mode != UninitializedMode && value != _mode)
        {
            throw new InvalidOperationException("The relative source mode has already been initialized.");
        }

        _mode = value;
        _ancestorLevel = value == RelativeSourceMode.FindAncestor ? _ancestorLevel : 0;
    }

    /// <summary>Initializes the default ancestor mode before assigning its qualifiers.</summary>
    private void InitializeAncestorMode()
    {
        if (Mode != RelativeSourceMode.FindAncestor)
        {
            throw new InvalidOperationException("Ancestor qualifiers require FindAncestor mode.");
        }

        _mode = RelativeSourceMode.FindAncestor;
    }

    /// <summary>Requires a usable ancestor type when initialization is completed.</summary>
    private void ValidateInitialization()
    {
        if (Mode != RelativeSourceMode.FindAncestor || AncestorType is not null)
        {
            return;
        }

        throw new InvalidOperationException("FindAncestor requires an ancestor type.");
    }
}
