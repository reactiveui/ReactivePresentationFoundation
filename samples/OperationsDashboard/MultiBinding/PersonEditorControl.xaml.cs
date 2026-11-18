// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls;

namespace MultiBindingParitySample;

/// <summary>Composes single-source editing with a MultiBinding ElementName preview.</summary>
public partial class PersonEditorControl : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="PersonEditorControl"/> class.</summary>
    public PersonEditorControl() => InitializeComponent();

    /// <summary>Gets the rendered ElementName aggregate.</summary>
    public string Preview => ElementPreview.Text;

    /// <summary>Edits the actual controls, exercising their source updates.</summary>
    /// <param name="firstName">The given name.</param>
    /// <param name="lastName">The family name.</param>
    public void EditNames(string firstName, string lastName)
    {
        FirstNameEditor.Text = firstName;
        LastNameEditor.Text = lastName;
    }
}
