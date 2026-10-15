// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks source-located single-child rules and static custom-content emission.</summary>
public sealed class DecoratorContentCompilerTests
{
    /// <summary>Resolves canonical child hosts without a substitute application type.</summary>
    /// <param name="owner">The canonical presentation owner.</param>
    /// <returns>The generated-source assertions.</returns>
    [Test]
    [Arguments("Decorator")]
    [Arguments("Border")]
    public async Task CanonicalImplicitContentUsesTheActualChild(string owner)
    {
        var generated = Emit($"<{owner}><TextBlock Text=\"child\" /></{owner}>");
        await Assert.That(generated).Contains($"new global::System.Windows.Controls.{owner}()");
        await Assert.That(generated).Contains(".Child = rpf1;");
    }

    /// <summary>Preserves direct and inherited owner qualification without loading user assemblies.</summary>
    /// <param name="owner">The object QName.</param>
    /// <param name="propertyOwner">The property QName prefix.</param>
    /// <param name="target">The expected direct or declaring-type target.</param>
    /// <returns>The generated-source assertions.</returns>
    [Test]
    [Arguments("Decorator", "Decorator", "rpf0")]
    [Arguments("Border", "Border", "rpf0")]
    [Arguments("Border", "Decorator", "rpf0")]
    [Arguments("local:VirtualCard", "local:VirtualCard", "rpf0")]
    [Arguments("local:VirtualCard", "Decorator", "((global::System.Windows.Controls.Decorator)rpf0)")]
    [Arguments("local:VirtualBorder", "Border", "((global::System.Windows.Controls.Border)rpf0)")]
    public async Task ExplicitChildUsesTheDeclaredOwner(string owner, string propertyOwner, string target)
    {
        var generated = Emit($"<{owner}><{propertyOwner}.Child><TextBlock /></{propertyOwner}.Child></{owner}>");
        await Assert.That(generated).Contains($"{target}.Child = rpf1;");
    }

    /// <summary>Rejects invalid visual cardinality, text and unrelated source owners before source publication.</summary>
    /// <param name="markup">The invalid source body.</param>
    /// <returns>The diagnostic assertion.</returns>
    [Test]
    [Arguments("<Decorator><TextBlock/><TextBlock/></Decorator>")]
    [Arguments("<Border><Border.Child><TextBlock/><TextBlock/></Border.Child></Border>")]
    [Arguments("<Decorator><Decorator.Child/></Decorator>")]
    [Arguments("<Decorator><TextBlock/><Decorator.Child><TextBlock/></Decorator.Child></Decorator>")]
    [Arguments("<Decorator><Decorator.Child><TextBlock/></Decorator.Child><TextBlock/></Decorator>")]
    [Arguments("<Decorator>significant<TextBlock/></Decorator>")]
    [Arguments("<Border><Border.Child>significant<TextBlock/></Border.Child></Border>")]
    [Arguments("<Decorator><Decorator.Child><![CDATA[significant]]><TextBlock/></Decorator.Child></Decorator>")]
    [Arguments("<Button><Button.Child><TextBlock/></Button.Child></Button>")]
    [Arguments("<Decorator><Border.Child><TextBlock/></Border.Child></Decorator>")]
    [Arguments("<local:VirtualCard><local:Foreign.Child><TextBlock/></local:Foreign.Child></local:VirtualCard>")]
    public async Task InvalidChildContentProducesSourceDiagnostics(string markup)
    {
        InvalidDataException? failure = null;
        try
        {
            _ = Emit(markup);
        }
        catch (InvalidDataException exception)
        {
            failure = exception;
        }

        await Assert.That(failure).IsNotNull();
        await Assert.That(failure?.Message).Contains("Decorator.xaml(");
        await Assert.That(failure?.Message).Contains("error RPF1001:");
    }

    /// <summary>Calls the custom interface even when its CLR name collides with a known panel.</summary>
    /// <returns>The source-order and namespace assertions.</returns>
    [Test]
    public async Task CustomMixedContentPreservesNodeAndCdataOrder()
    {
        var generated = Emit("<local:Grid>before<TextBlock/>between<![CDATA[  ]]><TextBlock/>after</local:Grid>");
        var before = generated.IndexOf(".AddText(\"before\")", StringComparison.Ordinal);
        var first = generated.IndexOf(".AddChild(rpf1)", StringComparison.Ordinal);
        var between = generated.IndexOf(".AddText(\"between\")", StringComparison.Ordinal);
        var cdata = generated.IndexOf(".AddText(\"  \")", StringComparison.Ordinal);
        var second = generated.IndexOf(".AddChild(rpf2)", StringComparison.Ordinal);
        var after = generated.IndexOf(".AddText(\"after\")", StringComparison.Ordinal);
        await Assert.That(before >= 0 && before < first && first < between && between < cdata && cdata < second && second < after).IsTrue();
        await Assert.That(generated).DoesNotContain(".Children.Add");
    }

    /// <summary>Retains an existing framework CLR alias's collection route.</summary>
    /// <returns>The generated collection assertion.</returns>
    [Test]
    public async Task FrameworkClrAliasKeepsItsEstablishedContentRoute()
    {
        var generated = Emit("<framework:StackPanel xmlns:framework=\"clr-namespace:System.Windows.Controls;assembly=PresentationFramework\"><TextBlock/></framework:StackPanel>");
        await Assert.That(generated).Contains(".Children.Add(rpf1)");
        await Assert.That(generated).DoesNotContain("Markup.IAddChild");
    }

    /// <summary>Retains the independent existing literal Content attribute.</summary>
    /// <returns>The generated literal assertion.</returns>
    [Test]
    public async Task OrdinaryContentLiteralRemainsAPropertyAssignment()
    {
        await Assert.That(Emit("<Button Content=\"Save\" />")).Contains(".Content = \"Save\";");
    }

    /// <summary>Compiles one source-located element with canonical and application namespaces.</summary>
    /// <param name="markup">The element body.</param>
    /// <returns>The real emitted construction statements.</returns>
    private static string Emit(string markup)
    {
        var document = XElement.Parse($"<Grid xmlns=\"{XamlTypes.PresentationNamespace}\" xmlns:local=\"clr-namespace:DecoratorContentFixture\">{markup}</Grid>", LoadOptions.SetLineInfo);
        using var children = document.Elements().GetEnumerator();
        if (!children.MoveNext())
        {
            throw new InvalidOperationException("One fixture element is required.");
        }

        var child = children.Current;
        if (children.MoveNext())
        {
            throw new InvalidOperationException("Only one fixture element is supported.");
        }

        var emitter = new XamlEmitter(new("Decorator.xaml"));
        _ = emitter.Emit(child, null, false);
        return emitter.Statements.ToString();
    }
}
