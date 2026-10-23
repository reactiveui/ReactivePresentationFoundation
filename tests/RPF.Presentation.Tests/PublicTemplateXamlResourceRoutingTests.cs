// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Checks template resource precedence through real implicit deferred markup.</summary>
[NotInParallel]
public sealed class PublicTemplateXamlResourceRoutingTests
{
    /// <summary>The marker key shared by outer and template resource dictionaries.</summary>
    private const string ResourceKey = "marker";

    /// <summary>The name of the template element receiving a static resource.</summary>
    private const string StaticPartName = "staticPart";

    /// <summary>The name of the template element receiving a dynamic resource.</summary>
    private const string DynamicPartName = "dynamicPart";

    /// <summary>The name of the static-resource target added to the definition.</summary>
    private const string StaticContent = "template resource";

    /// <summary>Static lookup captures template resources while dynamic lookup follows the owner's resources.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StaticTemplateResourcesAndDynamicOwnerResourcesPreserveTheirDistinctPrecedence()
    {
        var host = ParseHost();
        var template = host.Template!;
        object marker = template.Resources[ResourceKey];
        object ownerMarker = host.Resources[ResourceKey];
        await Assert.That(host.ApplyTemplate()).IsTrue();
        var staticPart = (Border)template.FindName(StaticPartName, host);
        var dynamicPart = (Border)template.FindName(DynamicPartName, host);
        await Assert.That(staticPart.Tag).IsSameReferenceAs(marker);
        await Assert.That(dynamicPart.Tag).IsSameReferenceAs(ownerMarker);
        await Assert.That(((Border)marker).Tag).IsEqualTo(StaticContent);
        var replacement = new Border { Tag = "updated owner resource" };
        host.Resources[ResourceKey] = replacement;
        await Assert.That(staticPart.Tag).IsSameReferenceAs(marker);
        await Assert.That(dynamicPart.Tag).IsSameReferenceAs(replacement);
    }

    /// <summary>Dynamic lookup falls back to the actual template dictionary when the owner's resource is removed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DynamicResourceFallsBackToTemplateAfterOwnerResourceRemoval()
    {
        var host = ParseHost();
        var template = host.Template!;
        object marker = template.Resources[ResourceKey];
        object ownerMarker = host.Resources[ResourceKey];
        await Assert.That(host.ApplyTemplate()).IsTrue();
        var staticPart = (Border)template.FindName(StaticPartName, host);
        var dynamicPart = (Border)template.FindName(DynamicPartName, host);
        await Assert.That(dynamicPart.Tag).IsSameReferenceAs(ownerMarker);
        host.Resources.Remove(ResourceKey);
        await Assert.That(staticPart.Tag).IsSameReferenceAs(marker);
        await Assert.That(dynamicPart.Tag).IsSameReferenceAs(marker);
    }

    /// <summary>Parses the enclosing resource scope and template before either resource expression is replayed.</summary>
    /// <returns>The control after its public reader and writer have closed.</returns>
    private static Button ParseHost() => (Button)WpfXamlReader.Parse(
        $$"""
        <Button xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
          <Button.Resources>
            <Border x:Key="{{ResourceKey}}" Tag="outer resource"/>
          </Button.Resources>
          <Button.Template>
            <ControlTemplate TargetType="{x:Type Button}">
              <ControlTemplate.Resources>
                <Border x:Key="{{ResourceKey}}" Tag="{{StaticContent}}"/>
              </ControlTemplate.Resources>
              <Grid>
                <Border Name="{{StaticPartName}}" Tag="{StaticResource {{ResourceKey}}}"/>
                <Border Name="{{DynamicPartName}}" Tag="{DynamicResource {{ResourceKey}}}"/>
              </Grid>
            </ControlTemplate>
          </Button.Template>
        </Button>
        """);
}
