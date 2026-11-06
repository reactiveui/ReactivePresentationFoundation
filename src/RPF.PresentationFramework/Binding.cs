// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Controls;

namespace System.Windows.Data;

/// <summary>Describes a property binding.</summary>
public class Binding : BindingBase
{
    /// <summary>Identifies property-change notifications for an indexer.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2311", Justification = "WPF exposes IndexerName as a public constant.")]
    public const string IndexerName = "Item[]";

    /// <summary>Marks a transfer that leaves the receiving property unchanged.</summary>
    public static readonly object DoNothing = new();

    /// <summary>Initializes a new instance of the <see cref="Binding"/> class.</summary>
    public Binding()
        : this(string.Empty)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Binding"/> class.</summary>
    /// <param name="path">The source property path, or an empty string or dot to bind the source object itself.</param>
    public Binding(string path) => Path = new(path);

    /// <summary>Gets or sets the source property path. An empty path or dot selects the source object itself.</summary>
    public PropertyPath Path
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets the relative source.</summary>
    public RelativeSource? RelativeSource
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets the source.</summary>
    public object? Source
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets whether a CollectionViewSource is used directly instead of its view.</summary>
    [DefaultValue(false)]
    public bool BindsDirectlyToSource
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets the source name resolved in the target's nearest name scope.</summary>
    public string? ElementName
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets the synchronization direction.</summary>
    public BindingMode Mode
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    } = BindingMode.Default;

    /// <summary>Gets or sets when edits update the source.</summary>
    public UpdateSourceTrigger UpdateSourceTrigger
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets the value converter.</summary>
    public IValueConverter? Converter
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets the converter parameter.</summary>
    public object? ConverterParameter
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets the converter culture.</summary>
    public Globalization.CultureInfo? ConverterCulture
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets the ordered custom validation rules for source transfers.</summary>
    public Collection<ValidationRule> ValidationRules { get; } = new NonNullValidationRuleCollection();

    /// <summary>Gets or sets whether source-update exceptions become validation errors.</summary>
    public bool ValidatesOnExceptions
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets whether <see cref="IDataErrorInfo"/> is queried after a source update.</summary>
    public bool ValidatesOnDataErrors
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets whether <see cref="INotifyDataErrorInfo"/> is queried and observed.</summary>
    public bool ValidatesOnNotifyDataErrors
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            CheckSealed();
            field = value;
        }
    } = true;

    /// <summary>Gets or sets whether validation changes raise the bubbling Validation.Error event.</summary>
    public bool NotifyOnValidationError
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets an application callback that converts source-update exceptions into error content.</summary>
    public UpdateSourceExceptionFilterCallback? UpdateSourceExceptionFilter { get; set; }

    /// <summary>Reports whether one or more validation rules participate in serialization.</summary>
    /// <returns>Whether the rule collection is nonempty.</returns>
    public bool ShouldSerializeValidationRules() => ValidationRules.Count != 0;

    /// <inheritdoc/>
    internal override BindingExpression CreateExpression(FrameworkElement target, DependencyProperty property, bool template)
    {
        SealDefinition();
        return new(target, property, this, template);
    }

    /// <summary>Preserves WPF's eager null rejection while exposing the public collection contract.</summary>
    private sealed class NonNullValidationRuleCollection : Collection<ValidationRule>
    {
        /// <inheritdoc/>
        protected override void InsertItem(int index, ValidationRule item)
        {
            ArgumentNullException.ThrowIfNull(item);
            base.InsertItem(index, item);
        }

        /// <inheritdoc/>
        protected override void SetItem(int index, ValidationRule item)
        {
            ArgumentNullException.ThrowIfNull(item);
            base.SetItem(index, item);
        }
    }
}
