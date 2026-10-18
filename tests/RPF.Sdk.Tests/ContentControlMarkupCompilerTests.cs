// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks bounded Content qualifiers, cardinality and proven markup-interface routes.</summary>
public sealed class ContentControlMarkupCompilerTests
{
    /// <summary>Only the two newly proven exact canonical owners receive implicit text through IAddChild.</summary>
    /// <param name="owner">The actual canonical content host.</param>
    /// <returns>The source assertions.</returns>
    [Test]
    [Arguments("ContentControl")]
    [Arguments("UserControl")]
    public async Task ExactCanonicalPlaintextUsesTheActualMarkupInterface(string owner)
    {
        var source = Emit($"<{owner}>plain text</{owner}>");
        await Assert.That(source).Contains("((global::System.Windows.Markup.IAddChild)rpf0).AddText(\"plain text\");");
    }

    /// <summary>The broad type taxonomy is not treated as a markup-interface declaration.</summary>
    /// <param name="owner">A type outside the two admitted contracts.</param>
    /// <returns>The diagnostic assertion.</returns>
    [Test]
    [Arguments("TextBox")]
    [Arguments("Image")]
    [Arguments("ProgressBar")]
    [Arguments("ListBox")]
    public async Task UnprovenCanonicalTypesKeepTheirExistingTextDiagnostic(string owner)
    {
        var failure = Capture($"<{owner}>plain text</{owner}>");
        await Assert.That(failure?.Message).Contains("error RPF1001:");
    }

    /// <summary>Actual namespace qualification selects direct or canonical statically checked properties.</summary>
    /// <param name="owner">The source object QName.</param>
    /// <param name="property">The explicit property QName.</param>
    /// <param name="target">The independently expected target.</param>
    /// <returns>The emitted property assertion.</returns>
    [Test]
    [Arguments("local:PlainView", "local:PlainView", "rpf0")]
    [Arguments("local:PlainContent", "local:PlainContent", "rpf0")]
    [Arguments("local:PlainView", "ContentControl", "((global::System.Windows.Controls.ContentControl)rpf0)")]
    [Arguments("local:PlainView", "UserControl", "((global::System.Windows.Controls.UserControl)rpf0)")]
    [Arguments("local:PlainContent", "ContentControl", "((global::System.Windows.Controls.ContentControl)rpf0)")]
    [Arguments("UserControl", "ContentControl", "((global::System.Windows.Controls.ContentControl)rpf0)")]
    [Arguments("ContentControl", "ContentControl", "rpf0")]
    [Arguments("local:PlainView", "framework:UserControl", "((global::System.Windows.Controls.UserControl)rpf0)")]
    public async Task ExplicitContentUsesItsActualDeclaringOwner(string owner, string property, string target)
    {
        var source = Emit($"<{owner}><{property}.Content><Border/></{property}.Content></{owner}>");
        await Assert.That(source).Contains($"{target}.Content = rpf1;");
    }

    /// <summary>One explicit text value preserves its original text and CDATA sequence.</summary>
    /// <returns>The actual literal assertion.</returns>
    [Test]
    public async Task ExplicitTextAndCdataBecomeOneOrderedContentValue()
    {
        var source = Emit("<local:PlainView><local:PlainView.Content>before<![CDATA[ between ]]>after</local:PlainView.Content></local:PlainView>");
        await Assert.That(source).Contains("rpf0.Content = \"before between after\";");
    }

    /// <summary>Invalid Content cardinality or owner namespaces produce source-located errors.</summary>
    /// <param name="markup">The actual invalid source.</param>
    /// <returns>The diagnostic assertion.</returns>
    [Test]
    [Arguments("<ContentControl><Border/><Border/></ContentControl>")]
    [Arguments("<UserControl><UserControl.Content/></UserControl>")]
    [Arguments("<local:PlainView><local:PlainView.Content><Border/><Border/></local:PlainView.Content></local:PlainView>")]
    [Arguments("<local:PlainView><local:PlainView.Content>text<Border/></local:PlainView.Content></local:PlainView>")]
    [Arguments("<local:PlainView><Border/><local:PlainView.Content><Border/></local:PlainView.Content></local:PlainView>")]
    [Arguments("<local:PlainView><local:PlainView.Content><Border/></local:PlainView.Content><Border/></local:PlainView>")]
    [Arguments("<local:PlainView><local:PlainView.Content>one</local:PlainView.Content><local:PlainView.Content>two</local:PlainView.Content></local:PlainView>")]
    [Arguments("<local:PlainView><foreign:PlainView.Content><Border/></foreign:PlainView.Content></local:PlainView>")]
    [Arguments("<ContentControl Content=\"first\"><ContentControl.Content>second</ContentControl.Content></ContentControl>")]
    [Arguments("<local:PlainView Content=\"first\"><local:PlainView.Content>second</local:PlainView.Content></local:PlainView>")]
    public async Task InvalidContentProducesSourceDiagnostics(string markup)
    {
        var failure = Capture(markup);
        await Assert.That(failure?.Message).Contains("Content.xaml(");
        await Assert.That(failure?.Message).Contains("error RPF1001:");
    }

    /// <summary>Custom implicit policy remains application-owned even when the object also has an ordinary Content attribute.</summary>
    /// <returns>The independently preserved emissions.</returns>
    [Test]
    public async Task CustomImplicitPolicyIsNotInferredFromAContentAttribute()
    {
        var source = Emit("<local:GatheringView Content=\"seed\">next<Border/></local:GatheringView>");
        await Assert.That(source).Contains("static rpfTarget => rpfTarget.Content = default!");
        await Assert.That(source).Contains("static (rpfTarget, rpfValue) => rpfTarget.Content = rpfValue, \"seed\")");
        await Assert.That(source).Contains(".AddText(\"next\")");
        await Assert.That(source).Contains(".AddChild(rpf1)");
    }

    /// <summary>Compiles exactly one actual source element while preserving its line information.</summary>
    /// <param name="markup">The source object.</param>
    /// <returns>The actual construction statements.</returns>
    private static string Emit(string markup)
    {
        const string Namespaces = $"xmlns=\"{XamlTypes.PresentationNamespace}\" xmlns:local=\"clr-namespace:ContentControlMarkupFixture\" " +
            "xmlns:foreign=\"clr-namespace:ForeignContent\" xmlns:framework=\"clr-namespace:System.Windows.Controls;assembly=PresentationFramework\"";
        var document = XElement.Parse($"<Grid {Namespaces}>{markup}</Grid>", LoadOptions.SetLineInfo);
        using var children = document.Elements().GetEnumerator();
        if (!children.MoveNext())
        {
            throw new InvalidOperationException("One actual fixture element is required.");
        }

        var child = children.Current;
        if (children.MoveNext())
        {
            throw new InvalidOperationException("Only one fixture element is supported.");
        }

        var emitter = new XamlEmitter(new("Content.xaml"));
        _ = emitter.Emit(child, null, false);
        return emitter.Statements.ToString();
    }

    /// <summary>Retains the actual source diagnostic without replacing its exception.</summary>
    /// <param name="markup">The invalid source.</param>
    /// <returns>The actual diagnostic or null.</returns>
    private static InvalidDataException? Capture(string markup)
    {
        try
        {
            _ = Emit(markup);
            return null;
        }
        catch (InvalidDataException exception)
        {
            return exception;
        }
    }
}
