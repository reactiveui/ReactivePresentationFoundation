// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Markup;

/// <summary>Specifies designer serialization options for a member.</summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
public sealed class DesignerSerializationOptionsAttribute : Attribute
{
    /// <summary>The serialization option supplied to the constructor.</summary>
    private readonly DesignerSerializationOptions _designerSerializationOptions;

    /// <summary>Initializes a new instance of the <see cref="DesignerSerializationOptionsAttribute"/> class.</summary>
    /// <param name="designerSerializationOptions">The serialization option to apply.</param>
    /// <exception cref="InvalidEnumArgumentException">The option is not <see cref="DesignerSerializationOptions.SerializeAsAttribute"/>.</exception>
    public DesignerSerializationOptionsAttribute(DesignerSerializationOptions designerSerializationOptions)
    {
        if (designerSerializationOptions != DesignerSerializationOptions.SerializeAsAttribute)
        {
            throw new InvalidEnumArgumentException("'DesignerSerializationOptions' enumeration value is not valid.");
        }

        _designerSerializationOptions = designerSerializationOptions;
    }

    /// <summary>Gets the designer serialization option.</summary>
    public DesignerSerializationOptions DesignerSerializationOptions => _designerSerializationOptions;
}
