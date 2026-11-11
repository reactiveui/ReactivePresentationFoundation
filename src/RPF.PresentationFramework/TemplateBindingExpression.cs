// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows;

/// <summary>Represents a <see cref="TemplateBindingExtension"/> while a template is being edited or assigned.</summary>
[TypeConverter(typeof(TemplateBindingExpressionConverter))]
public class TemplateBindingExpression : Expression
{
    /// <summary>Initializes a new instance of the <see cref="TemplateBindingExpression"/> class.</summary>
    /// <param name="templateBindingExtension">The originating markup extension.</param>
    internal TemplateBindingExpression(TemplateBindingExtension templateBindingExtension) => TemplateBindingExtension = templateBindingExtension;

    /// <summary>Gets the markup extension that produced this expression.</summary>
    public TemplateBindingExtension TemplateBindingExtension { get; }
}
