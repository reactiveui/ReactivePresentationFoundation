// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable disable annotations

/// <summary>Identifies a template resource by its template category and data type.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "WPF declares this extensible template-key base abstract without abstract members.")]
[System.ComponentModel.TypeConverter(typeof(Markup.TemplateKeyConverter))]
public abstract class TemplateKey : ResourceKey, ISupportInitialize
{
    /// <summary>The template category included in equality and hashing.</summary>
    private readonly TemplateType _templateType;

    /// <summary>The data type, assigned at construction or initialization.</summary>
    private object _dataType;

    /// <summary>Whether the initialization setter is available.</summary>
    private bool _initializing;

    /// <summary>Initializes a new instance of the <see cref="TemplateKey"/> class.</summary>
    /// <param name="templateType">The category of template identified by the key.</param>
    protected TemplateKey(TemplateType templateType) => _templateType = templateType;

    /// <summary>Initializes a new instance of the <see cref="TemplateKey"/> class for a data type.</summary>
    /// <param name="templateType">The category of template identified by the key.</param>
    /// <param name="dataType">A type or an XML element name.</param>
    protected TemplateKey(TemplateType templateType, object dataType)
    {
        ValidateDataType(dataType, nameof(dataType));
        _templateType = templateType;
        _dataType = dataType;
    }

    /// <summary>Identifies the category of template resource.</summary>
    protected enum TemplateType
    {
        /// <summary>A template for displaying data.</summary>
        DataTemplate = 0,

        /// <summary>A template for displaying tabular data.</summary>
        TableTemplate = 1,
    }

    /// <inheritdoc/>
    public override System.Reflection.Assembly Assembly => (_dataType as Type)?.Assembly;

    /// <summary>Gets or sets the type or XML element name associated with the template.</summary>
    public object DataType
    {
        get => _dataType;
        set
        {
            if (!_initializing)
            {
                throw new InvalidOperationException($"The 'DataType' property of the '{GetType().Name}' type can be set only during initialization.");
            }

            if (_dataType is not null && !ReferenceEquals(_dataType, value))
            {
                throw new InvalidOperationException($"The 'DataType' property of the '{GetType().Name}' type cannot be changed after it has been set.");
            }

            ValidateDataType(value, nameof(value));
            _dataType = value;
        }
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "The canonical WPF parameter name is o.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "The canonical WPF parameter name is o.")]
    public override bool Equals(object o) => o is TemplateKey key && _templateType == key._templateType && Equals(_dataType, key._dataType);

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1482", Justification = "WPF hashes DataType, which can be assigned during ISupportInitialize initialization.")]
    public override int GetHashCode() => (int)_templateType + (_dataType?.GetHashCode() ?? 0);

    /// <inheritdoc/>
    public override string ToString() => $"{GetType().Name}({_dataType ?? "null"})";

    void ISupportInitialize.BeginInit() => _initializing = true;

    void ISupportInitialize.EndInit()
    {
        if (_dataType is null)
        {
            throw new InvalidOperationException($"The 'DataType' property of the '{GetType().Name}' type must be set during initialization.");
        }

        _initializing = false;
    }

    /// <summary>Validates the type or XML name accepted by a template key.</summary>
    /// <param name="dataType">The candidate data type.</param>
    /// <param name="parameterName">The caller parameter used by validation exceptions.</param>
    internal static void ValidateDataType(object dataType, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(dataType, parameterName);
        if (dataType is not Type && dataType is not string)
        {
            throw new ArgumentException($"'{dataType.GetType().Name}' is not a valid type for DataTemplate.DataType; it must be String or Type.", parameterName);
        }

        if (dataType is not Type type || type != typeof(object))
        {
            return;
        }

        throw new ArgumentException("DataTemplate.DataType cannot be type Object.", parameterName);
    }
}
