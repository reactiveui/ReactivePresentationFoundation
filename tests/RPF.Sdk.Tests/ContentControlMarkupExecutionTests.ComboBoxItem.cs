// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Executes selector item content emitted by the real XAML compiler.</summary>
public sealed partial class ContentControlMarkupExecutionTests
{
    /// <summary>Compiles the canonical selector currency opt-out on each shared selector type.</summary>
    /// <returns>The generated executable assertion.</returns>
    [Test]
    public async Task SelectorSynchronizationOptOutCompilesAndExecutes()
    {
        const string markup = """
            <StackPanel>
              <ListBox x:Name="List" IsSynchronizedWithCurrentItem="False" />
              <ComboBox x:Name="Combo" IsSynchronizedWithCurrentItem="False" />
              <TabControl x:Name="Tabs" IsSynchronizedWithCurrentItem="False" />
            </StackPanel>
            """;
        const string verify = """
            var view = new View(); view.InitializeComponent();
            return view.List.IsSynchronizedWithCurrentItem == false
                && view.Combo.IsSynchronizedWithCurrentItem == false
                && view.Tabs.IsSynchronizedWithCurrentItem == false;
            """;
        await ExecuteAsync(markup, verify);
    }

    /// <summary>Retains nested visual content and a selected explicit container through actual generated construction.</summary>
    /// <param name="explicitContent">Whether markup explicitly qualifies the canonical content owner.</param>
    /// <returns>The generated executable assertion.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ComboBoxItemNestedVisualContentCompilesAndRetainsOwnership(bool explicitContent)
    {
        const string leaf = "<StackPanel x:Name=\"Leaf\"><TextBlock Text=\"nested item\"/></StackPanel>";
        var content = explicitContent ? $"<ComboBoxItem.Content>{leaf}</ComboBoxItem.Content>" : leaf;
        var markup = $"<ComboBox x:Name=\"Host\"><ComboBoxItem x:Name=\"Entry\" IsSelected=\"True\">{content}</ComboBoxItem></ComboBox>";
        const string verify = """
            var view = new View(); view.InitializeComponent();
            view.Host.Measure(new(260, 140)); view.Host.Arrange(new(0, 0, 260, 140));
            return view.Host.Items.Count == 1 && ReferenceEquals(view.Host.Items[0], view.Entry)
                && ReferenceEquals(view.Entry.Content, view.Leaf) && ReferenceEquals(view.Leaf.Parent, view.Entry)
                && view.Leaf.Children.Count == 1 && view.Entry.IsSelected && view.Host.SelectedIndex == 0
                && ReferenceEquals(view.Host.SelectedItem, view.Entry);
            """;
        await ExecuteAsync(markup, verify);
    }
}
