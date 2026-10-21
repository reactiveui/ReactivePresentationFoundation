// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Input;

namespace InputScopeSdkSwitch;

/// <summary>A WPF source view with unchanged presentation markup and code behind.</summary>
public partial class View : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="View"/> class.</summary>
    public View()
    {
        InitializeComponent();
    }

    /// <summary>Reads the generated controls through ordinary WPF APIs.</summary>
    /// <returns>The actual scopes, regular expression and suggested phrase.</returns>
    public string Describe() => string.Join(
        ":",
        ((InputScopeName)Email.InputScope!.Names[0]!).NameValue,
        ((InputScopeName)Inherited.InputScope!.Names[0]!).NameValue,
        ((InputScopeName)Attached.InputScope!.Names[0]!).NameValue,
        Nested.InputScope!.RegularExpression,
        ((InputScopePhrase)Nested.InputScope.PhraseList[0]!).Name);
}
