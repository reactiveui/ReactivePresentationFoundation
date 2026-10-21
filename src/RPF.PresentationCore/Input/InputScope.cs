// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes suggested input names, phrases, and patterns for an input method.</summary>
[TypeConverter("System.Windows.Input.InputScopeConverter, PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35, Custom=null")]
public class InputScope
{
    /// <summary>Gets the mutable collection of input names.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public IList Names { get; } = new List<InputScopeName>();

    /// <summary>Gets the mutable collection of input phrases.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public IList PhraseList { get; } = new List<InputScopePhrase>();

    /// <summary>Gets or sets the speech recognition grammar.</summary>
    [DefaultValue(null)]
    public string SrgsMarkup
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
        }
    }

    /// <summary>Gets or sets the suggested regular expression.</summary>
    [DefaultValue(null)]
    public string RegularExpression
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
        }
    }
}
