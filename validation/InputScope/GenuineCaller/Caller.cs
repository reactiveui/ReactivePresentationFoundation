// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace InputScopeCompatibility;

/// <summary>Calls the canonical WPF surface using only official WPF reference assemblies.</summary>
public static class Caller
{
    /// <summary>Exercises input hints on visual and nonvisual owners.</summary>
    /// <returns>The observed categories and phrase.</returns>
    public static string Run()
    {
        var scope = new InputScope();
        _ = scope.Names.Add(new InputScopeName(InputScopeNameValue.EmailSmtpAddress));
        _ = scope.PhraseList.Add(new InputScopePhrase("address"));
        var box = new TextBox { InputScope = scope };
        var run = new Run { InputScope = scope };
        InputMethod.SetInputScope(box, run.InputScope);
        var observed = InputMethod.GetInputScope(box);
        return $"{((InputScopeName)observed.Names[0]!).NameValue}:{((InputScopePhrase)observed.PhraseList[0]!).Name}";
    }
}
