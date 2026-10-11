// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace System.Windows.Data;

/// <summary>Parity members for multi-bindings.</summary>
public partial class MultiBinding
{
    /// <summary>Gets the custom validation rules applied when sources are updated.</summary>
    public Collection<ValidationRule> ValidationRules { get; } = [];

    /// <summary>Gets or sets whether source-update exceptions become validation errors.</summary>
    [DefaultValue(false)]
    public bool ValidatesOnExceptions
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets whether IDataErrorInfo is queried after a source update.</summary>
    [DefaultValue(false)]
    public bool ValidatesOnDataErrors
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets whether INotifyDataErrorInfo is queried and observed.</summary>
    [DefaultValue(true)]
    public bool ValidatesOnNotifyDataErrors
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    } = true;

    /// <summary>Gets or sets whether validation changes raise Validation.Error.</summary>
    [DefaultValue(false)]
    public bool NotifyOnValidationError
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets whether TargetUpdated is raised when a value reaches the target.</summary>
    [DefaultValue(false)]
    public bool NotifyOnTargetUpdated
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets whether SourceUpdated is raised when a value reaches a source.</summary>
    [DefaultValue(false)]
    public bool NotifyOnSourceUpdated
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets a callback that converts source-update exceptions into error content.</summary>
    [DefaultValue(null)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public UpdateSourceExceptionFilterCallback? UpdateSourceExceptionFilter { get; set; }

    /// <summary>Reports whether the validation rules participate in serialization.</summary>
    /// <returns>Whether at least one rule is present.</returns>
    public bool ShouldSerializeValidationRules() => ValidationRules.Count != 0;
}
