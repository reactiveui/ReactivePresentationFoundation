// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks ordered collection-view construction and group presentation grammar.</summary>
public sealed class GroupingElementEmitterTests
{
    /// <summary>The canonical namespace shared with WPF.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>Collection-view initialization brackets ordered source, sort and group writes.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task EmitObjectCollectionViewSourcePreservesInitializationAndDescriptionOrder()
    {
        var element = XElement.Parse($$$"""
            <CollectionViewSource xmlns="{{{PresentationNamespace}}}" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                xmlns:scm="clr-namespace:System.ComponentModel;assembly=WindowsBase" x:Key="View" Source="{StaticResource Rows}">
              <CollectionViewSource.SortDescriptions>
                <scm:SortDescription PropertyName="Owner" Direction="Ascending" />
                <scm:SortDescription PropertyName="Priority" Direction="Descending" />
              </CollectionViewSource.SortDescriptions>
              <CollectionViewSource.GroupDescriptions>
                <PropertyGroupDescription PropertyName="Owner" />
                <PropertyGroupDescription PropertyName="Tags" Converter="{StaticResource Converter}" StringComparison="OrdinalIgnoreCase">
                  <PropertyGroupDescription.GroupNames><x:String>Empty</x:String></PropertyGroupDescription.GroupNames>
                </PropertyGroupDescription>
              </CollectionViewSource.GroupDescriptions>
            </CollectionViewSource>
            """);
        var emitter = new XamlEmitter(new("Grouping.xaml"));
        _ = new ResourceEmitter(new("Grouping.xaml"), emitter).EmitValue(element, "resources");
        var source = emitter.CompleteInitialization();
        var begin = source.IndexOf("Pending?.BeginInit();", StringComparison.Ordinal);
        var sourceWrite = source.IndexOf(".Source = (object)resources[\"Rows\"]", StringComparison.Ordinal);
        var ownerSort = source.IndexOf("SortDescription(\"Owner\"", StringComparison.Ordinal);
        var prioritySort = source.IndexOf("SortDescription(\"Priority\"", StringComparison.Ordinal);
        var ownerGroup = source.IndexOf(".PropertyName = \"Owner\"", StringComparison.Ordinal);
        var tagGroup = source.IndexOf(".PropertyName = \"Tags\"", StringComparison.Ordinal);
        var end = source.IndexOf("rpfInitialization0Ending?.EndInit();", StringComparison.Ordinal);

        var descriptionsAreOrdered = begin >= 0 &&
            begin < sourceWrite &&
            sourceWrite < ownerSort &&
            ownerSort < prioritySort &&
            prioritySort < ownerGroup &&
            ownerGroup < tagGroup &&
            tagGroup < end;
        await Assert.That(descriptionsAreOrdered).IsTrue();
        await Assert.That(source).Contains("global::System.ComponentModel.ListSortDirection.Descending");
        await Assert.That(source).Contains(".Converter = (global::System.Windows.Data.IValueConverter)resources[\"Converter\"]");
        await Assert.That(source).Contains(".GroupNames.Add(\"Empty\")");
        await Assert.That(source).Contains("rpfInitialization0Failure?.EndInit()");
    }

    /// <summary>A declarative source binding targets the dependency property inside initialization.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task EmitObjectCollectionViewSourceBindingUsesDependencyProperty()
    {
        var element = XElement.Parse($$$"""
            <CollectionViewSource xmlns="{{{PresentationNamespace}}}" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                x:Key="View" Source="{Binding Rows}" />
            """);
        var emitter = new XamlEmitter(new("BoundView.xaml"));
        _ = new ResourceEmitter(new("BoundView.xaml"), emitter).EmitValue(element, "resources");
        var source = emitter.CompleteInitialization();
        var begin = source.IndexOf("Pending?.BeginInit();", StringComparison.Ordinal);
        var binding = source.IndexOf("global::System.Windows.Data.BindingOperations.SetBinding(", StringComparison.Ordinal);
        var end = source.IndexOf("rpfInitialization0Ending?.EndInit();", StringComparison.Ordinal);

        await Assert.That(begin >= 0 && begin < binding && binding < end).IsTrue();
        await Assert.That(source).Contains("global::System.Windows.Data.CollectionViewSource.SourceProperty, new global::System.Windows.Data.Binding(\"Rows\")");
        await Assert.That(source).DoesNotContain(".Source = new global::System.Windows.Data.Binding");
    }

    /// <summary>Group styles preserve typed resources, header factories and nested style order.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task EmitPropertyGroupStyleCollectionEmitsResourcesAndInlineHeaderTemplates()
    {
        var element = XElement.Parse($$$"""
            <StackPanel xmlns="{{{PresentationNamespace}}}" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <StackPanel.Resources>
                <DataTemplateSelector x:Key="HeaderSelector" />
                <StyleSelector x:Key="ContainerSelector" />
                <Style x:Key="Container" TargetType="GroupItem"><Setter Property="Margin" Value="2" /></Style>
                <GroupStyle x:Key="OwnerStyle" HeaderTemplateSelector="{StaticResource HeaderSelector}"
                    HeaderStringFormat="{}{0}" ContainerStyle="{StaticResource Container}"
                    ContainerStyleSelector="{StaticResource ContainerSelector}" HidesIfEmpty="True" />
              </StackPanel.Resources>
              <ListBox>
                <ItemsControl.GroupStyle>
                  <StaticResource ResourceKey="OwnerStyle" />
                  <GroupStyle HeaderTemplateSelector="{StaticResource HeaderSelector}">
                    <GroupStyle.HeaderTemplate><DataTemplate><TextBlock Text="{Binding Name}" /></DataTemplate></GroupStyle.HeaderTemplate>
                  </GroupStyle>
                </ItemsControl.GroupStyle>
              </ListBox>
            </StackPanel>
            """);
        var emitter = new XamlEmitter(new("GroupHeaders.xaml"));
        _ = emitter.Emit(element, null, false);
        var source = emitter.Statements.ToString();

        await Assert.That(source).Contains(".HeaderStringFormat = \"{0}\"");
        await Assert.That(source).Contains(".HeaderTemplateSelector = (global::System.Windows.Controls.DataTemplateSelector)");
        await Assert.That(source).Contains(".ContainerStyleSelector = (global::System.Windows.Controls.StyleSelector)");
        await Assert.That(source).Contains(".FindResource(\"HeaderSelector\")");
        await Assert.That(source).Contains("global::System.Windows.Controls.GroupItem.MarginProperty");
        await Assert.That(source).Contains(".GroupStyle.Add((global::System.Windows.Controls.GroupStyle)");
        await Assert.That(source).Contains("new global::System.Windows.Data.Binding(\"Name\")");
        var firstStyle = source.IndexOf(".GroupStyle.Add((", StringComparison.Ordinal);
        var lastStyle = source.LastIndexOf(".GroupStyle.Add(", StringComparison.Ordinal);
        await Assert.That(firstStyle < lastStyle).IsTrue();
    }

    /// <summary>Static resource sources retain every declared path for runtime CollectionViewSource normalization.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ParseBindingStaticResourceSourcePreservesDeclaredPaths()
    {
        var element = XElement.Parse($$$"""
            <StackPanel xmlns="{{{PresentationNamespace}}}" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <StackPanel.Resources><CollectionViewSource x:Key="Grouped" /><x:String x:Key="Literal">value</x:String></StackPanel.Resources>
              <ListBox ItemsSource="{Binding Source={StaticResource Grouped}}" />
              <TextBlock Text="{Binding CurrentItem.Title, Source={StaticResource Grouped}}" />
              <TextBlock Text="{Binding Path=View, Source={StaticResource Grouped}}" />
              <TextBlock Text="{Binding Path=View.CurrentItem.Title, Source={StaticResource Grouped}}" />
              <TextBlock Text="{Binding Path=., Source={StaticResource Grouped}}" />
              <TextBlock Text="{Binding Path=/Title, Source={StaticResource Grouped}}" />
              <TextBlock Text="{Binding Source={StaticResource Literal}}" />
              <ListBox><ListBox.ItemsSource><Binding Source="{StaticResource Grouped}" /></ListBox.ItemsSource></ListBox>
            </StackPanel>
            """);
        var emitter = new XamlEmitter(new("BoundGroups.xaml"));
        _ = emitter.Emit(element, null, false);
        var source = emitter.CompleteInitialization();

        await Assert.That(source).Contains("Binding(\"CurrentItem.Title\") { Source =");
        await Assert.That(source).Contains("Binding(\"View\") { Source =");
        await Assert.That(source).Contains("Binding(\"View.CurrentItem.Title\") { Source =");
        await Assert.That(source).Contains("Binding(\".\") { Source =");
        await Assert.That(source).Contains("Binding(\"/Title\") { Source =");
        await Assert.That(source).DoesNotContain("Binding(\"View.View");
        await Assert.That(source).DoesNotContain("Binding(\"View./Title");
        await Assert.That(source).Contains("Binding(\"\") { Source =");
        await Assert.That(source).DoesNotContain("rpfViewSource.View");
    }

    /// <summary>Opaque nearer dictionaries do not alter explicitly declared source paths.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ParseBindingOpaqueNearerDictionaryPreservesDeclaredPath()
    {
        var element = XElement.Parse($$$"""
            <StackPanel xmlns="{{{PresentationNamespace}}}" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <StackPanel.Resources><CollectionViewSource x:Key="Grouped" /></StackPanel.Resources>
              <Grid>
                <Grid.Resources>
                  <ResourceDictionary>
                    <ResourceDictionary.MergedDictionaries><ResourceDictionary Source="Theme.xaml" /></ResourceDictionary.MergedDictionaries>
                  </ResourceDictionary>
                </Grid.Resources>
                <ListBox ItemsSource="{Binding Source={StaticResource Grouped}}" />
              </Grid>
            </StackPanel>
            """);
        var emitter = new XamlEmitter(new("OpaqueGroups.xaml"));
        _ = emitter.Emit(element, null, false);
        var source = emitter.CompleteInitialization();

        await Assert.That(source).Contains("Binding(\"\") { Source =");
        await Assert.That(source).DoesNotContain("Binding(\"View\") { Source =");
    }

    /// <summary>Delegates can be supplied by an ordinary statically checked member.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task EmitAttributeGroupStyleSelectorEmitsStaticDelegateMember()
    {
        var element = XElement.Parse($$$"""
            <ListBox xmlns="{{{PresentationNamespace}}}" xmlns:local="clr-namespace:Host"
                GroupStyleSelector="{x:Static local:Selectors.Groups}" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" />
            """);
        var emitter = new XamlEmitter(new("Selector.xaml"));
        _ = emitter.Emit(element, null, false);

        await Assert.That(emitter.Statements.ToString()).Contains(".GroupStyleSelector = global::Host.Selectors.Groups");
    }

    /// <summary>Unsupported grammar fails at the original XAML location rather than producing invented API calls.</summary>
    /// <param name="content">The rejected declaration.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments("<GroupStyle><GroupStyle.Panel><ItemsPanelTemplate /></GroupStyle.Panel></GroupStyle>")]
    [Arguments("<CollectionViewSource><CollectionViewSource.GroupDescriptions><GroupStyle /></CollectionViewSource.GroupDescriptions></CollectionViewSource>")]
    [Arguments("<GroupStyle HidesIfEmpty=\"maybe\" />")]
    [Arguments("<ListBox><ListBox.GroupStyleSelector><GroupStyle /></ListBox.GroupStyleSelector></ListBox>")]
    [Arguments("<ListBox GroupStyleSelector=\"{DynamicResource Selector}\" />")]
    [Arguments("<TextBlock Text=\"{Binding Source={StaticResource View}, RelativeSource={RelativeSource Self}}\" />")]
    [Arguments("<PropertyGroupDescription xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" x:Key=\"Inline\" />")]
    [Arguments(
        "<CollectionViewSource><CollectionViewSource.GroupDescriptions>" +
        "<PropertyGroupDescription xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" x:Key=\"Inline\" />" +
        "</CollectionViewSource.GroupDescriptions></CollectionViewSource>")]
    [Arguments(
        "<PropertyGroupDescription xmlns:scm=\"clr-namespace:System.ComponentModel;assembly=WindowsBase\">" +
        "<PropertyGroupDescription.SortDescriptions><scm:SortDescription PropertyName=\"Name\" />" +
        "</PropertyGroupDescription.SortDescriptions></PropertyGroupDescription>")]
    public async Task EmitUnsupportedGroupingGrammarReportsLocatedDiagnostic(string content)
    {
        var element = XElement.Parse(
            $$$"""
            <StackPanel xmlns="{{{PresentationNamespace}}}">
              {{{content}}}
            </StackPanel>
            """,
            LoadOptions.SetLineInfo);
        var emitter = new XamlEmitter(new("UnsupportedGroups.xaml"));
        var exception = await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(exception);

        await Assert.That(exception.Message).Contains("UnsupportedGroups.xaml(");
        await Assert.That(exception.Message).Contains("error RPF1001:");
    }
}
