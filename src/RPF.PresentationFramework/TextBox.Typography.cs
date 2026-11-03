// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Provides the typography values of text boxes.</summary>
public partial class TextBox
{
    /// <summary>Gets the typography values of this text box, which its text inherits.</summary>
    public Typography Typography => new(this);
}
