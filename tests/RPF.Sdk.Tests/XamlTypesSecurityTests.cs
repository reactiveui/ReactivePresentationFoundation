// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks that CLR namespace mappings cannot inject generated C#.</summary>
public sealed class XamlTypesSecurityTests
{
    /// <summary>Preserves ordinary local and assembly-qualified CLR namespace mappings.</summary>
    /// <param name="mapping">The source namespace mapping.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("clr-namespace:Widgets.Controls")]
    [Arguments("clr-namespace:Widgets.Controls;assembly=Widgets")]
    [Arguments("clr-namespace:Widgets.Controls;assembly=Widgets, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null")]
    [Arguments("clr-namespace:Widgets.Controls;assembly=")]
    public async Task ResolvePreservesValidClrNamespaces(string mapping)
    {
        await Assert.That(XamlTypes.Resolve(mapping, "FancyButton")).IsEqualTo("global::Widgets.Controls.FancyButton");
    }

    /// <summary>Escapes source keywords while preserving their CLR namespace and type names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResolveEscapesKeywordIdentifiers()
    {
        await Assert.That(XamlTypes.Resolve("clr-namespace:Example.namespace", "event"))
            .IsEqualTo("global::Example.@namespace.@event");
    }

    /// <summary>Rejects namespace and type text that could add tokens to generated source.</summary>
    /// <param name="mapping">The source namespace mapping.</param>
    /// <param name="name">The source type name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("clr-namespace:Widgets.Controls);global::System.Console.WriteLine", "FancyButton")]
    [Arguments("clr-namespace:Widgets.Controls;module=Widgets", "FancyButton")]
    [Arguments("clr-namespace:Widgets.Controls;assembly=Widgets;global::Injected", "FancyButton")]
    [Arguments("clr-namespace:Widgets.Controls", "FancyButton);global::Injected")]
    [Arguments("http://schemas.microsoft.com/winfx/2006/xaml", "String);global::Injected")]
    public async Task ResolveRejectsGeneratedSourceTokens(string mapping, string name)
    {
        _ = await Assert.That(() => XamlTypes.Resolve(mapping, name)).ThrowsExactly<InvalidDataException>();
    }

    /// <summary>Rejects XML-decoded punctuation before the emitter can append a constructor statement.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EmitterRejectsEscapedNamespaceInjection()
    {
        var root = XamlDocument.Parse(
            "<local:Widget xmlns:local=\"clr-namespace:Demo)&#59;global::System.Console.WriteLine(&quot;injected&quot;)//\" />");
        var emitter = new XamlEmitter(new("Injected.xaml"));

        _ = await Assert.That(() => emitter.Emit(root, null, false)).ThrowsExactly<InvalidDataException>();
        await Assert.That(emitter.Statements.Length).IsEqualTo(0);
    }
}
