// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks text in compiled items-control content.</summary>
public sealed class ItemsControlTextCompilerTests
{
    /// <summary>The diagnostic source name.</summary>
    private const string SourceName = "ItemsText.xaml";

    /// <summary>Direct text and element items retain their WPF-normalized order.</summary>
    /// <param name="template">Whether emission belongs to a template.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmitsMixedTextAndElementsInOrder(bool template)
    {
        var root = XamlDocument.Parse("<ItemsControl xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>  before   <Button/> after  </ItemsControl>");
        var emitter = new XamlEmitter(new(SourceName));
        _ = emitter.Emit(root, null, template);
        var source = emitter.Statements.ToString();
        var before = source.IndexOf("\"before \"", StringComparison.Ordinal);
        var child = source.IndexOf("new global::System.Windows.Controls.Button()", StringComparison.Ordinal);
        var after = source.IndexOf("\" after\"", StringComparison.Ordinal);
        await Assert.That(before >= 0 && before < child && child < after).IsTrue();
    }

    /// <summary>Explicit Items content also admits text in source order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmitsExplicitItemsText()
    {
        var root = XamlDocument.Parse("<ItemsControl xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><ItemsControl.Items>first<Button/>last</ItemsControl.Items></ItemsControl>");
        var emitter = new XamlEmitter(new(SourceName));
        _ = emitter.Emit(root, null, false);
        var source = emitter.Statements.ToString();
        var first = source.IndexOf(".Items.Add(\"first\")", StringComparison.Ordinal);
        var child = source.IndexOf("new global::System.Windows.Controls.Button()", StringComparison.Ordinal);
        var last = source.IndexOf(".Items.Add(\"last\")", StringComparison.Ordinal);
        await Assert.That(first >= 0 && first < child && child < last).IsTrue();
    }

    /// <summary>Repeated or interrupted Items assignments are rejected like WPF.</summary>
    /// <param name="body">The source children.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("before<ItemsControl.Items><Button/></ItemsControl.Items>")]
    [Arguments("<ItemsControl.Items><Button/></ItemsControl.Items>after")]
    [Arguments("<ItemsControl.Items/><ItemsControl.Items/>")]
    [Arguments("before<ItemsControl.ItemTemplate><DataTemplate/></ItemsControl.ItemTemplate>after")]
    public async Task RejectsDuplicateItemsAssignments(string body)
    {
        var root = XamlDocument.Parse($"<ItemsControl xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>{body}</ItemsControl>");
        var emitter = new XamlEmitter(new(SourceName));
        var failure = await Assert.That(() => emitter.Emit(root, null, false)).ThrowsExactly<InvalidDataException>();
        await Assert.That(failure!.Message).Contains("Items property is assigned more than once");
    }
}
