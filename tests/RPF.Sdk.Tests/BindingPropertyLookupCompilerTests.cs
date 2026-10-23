// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Checks ordinary binding property lookup sharing, QName ownership, and escaped policies.</summary>
public sealed class BindingPropertyLookupCompilerTests
{
    /// <summary>The ordinary single binding kind.</summary>
    private const string BindingKind = "Binding";

    /// <summary>The local function declaration identifying a shared lookup.</summary>
    private const string LookupDeclaration = "(object resourceKey)";

    /// <summary>The attached property qualified by the tested XML namespace.</summary>
    private const string QualifiedProperty = "p:Grid.Row";

    /// <summary>The number of inner lexical scopes preceding the outer fallback.</summary>
    private const int InnerScopeCount = 2;

    /// <summary>Shares a lexical helper across actual parent policies and child options in nested scopes.</summary>
    /// <param name="kind">The binding object kind.</param>
    /// <returns>The generated lookup assertions.</returns>
    [Test]
    [Arguments("Binding")]
    [Arguments("MultiBinding")]
    [Arguments("PriorityBinding")]
    public async Task SharesActualResourceLookups(string kind)
    {
        var options = kind == BindingKind
            ? "Source=\"{StaticResource Local}\" Converter=\"{StaticResource Outer}\""
            : "FallbackValue=\"{StaticResource Outer}\" TargetNullValue=\"{StaticResource Local}\"";
        var children = kind == BindingKind
            ? string.Empty
            : "<Binding Source=\"{StaticResource Local}\" /><Binding Source=\"{StaticResource Outer}\" />";
        var generated = Compile($"<{kind} {options}>{children}</{kind}>");
        await Assert.That(Count(generated, LookupDeclaration)).IsEqualTo(1);
        await Assert.That(Count(generated, ".Resources.TryGetValue(resourceKey, out var ")).IsEqualTo(InnerScopeCount);
        await Assert.That(generated).Contains(".FindResource(resourceKey)");
        await Assert.That(generated.Contains('\0', StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Literal lookalikes and resource-free options do not declare unused local functions.</summary>
    /// <param name="binding">The resource-free binding object.</param>
    /// <returns>The generated helper assertions.</returns>
    [Test]
    [Arguments("<Binding Path=\"{StaticResource Local}\" StringFormat=\"rpf7(&quot;Local&quot;)\" />")]
    [Arguments("<MultiBinding StringFormat=\"rpf7(&quot;Local&quot;)\"><Binding Path=\"Value\" /></MultiBinding>")]
    [Arguments("<PriorityBinding StringFormat=\"rpf7(&quot;Local&quot;)\"><Binding Path=\"Value\" /></PriorityBinding>")]
    public async Task OmitsUnusedLookupForLiteralLookalikes(string binding)
    {
        var generated = Compile(binding);
        await Assert.That(generated.Contains(LookupDeclaration, StringComparison.Ordinal)).IsFalse();
        await Assert.That(generated.Contains('\0', StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Rejects unrelated XML namespaces before an attached owner can become canonical.</summary>
    /// <param name="kind">The binding object kind.</param>
    /// <returns>The source diagnostic assertions.</returns>
    [Test]
    [Arguments("Binding")]
    [Arguments("MultiBinding")]
    [Arguments("PriorityBinding")]
    public async Task RejectsForeignPropertyNamespace(string kind)
    {
        var failure = await Assert.That(() => Compile($"<{kind} />", QualifiedProperty)).Throws<InvalidDataException>();
        var exception = await Assert.That(failure).IsNotNull();
        await Assert.That(exception.Message).Contains("BindingPropertyLookup.xaml(");
        await Assert.That(exception.Message).Contains("Unsupported binding property namespace 'urn:foreign'");
    }

    /// <summary>Uses actual CLR namespace evidence to distinguish framework aliases from custom owners.</summary>
    /// <param name="kind">The binding object kind.</param>
    /// <param name="ns">The attached owner's declared namespace.</param>
    /// <param name="target">The expected emitted dependency-property identity.</param>
    /// <returns>The owner identity assertions.</returns>
    [Test]
    [Arguments("Binding", "clr-namespace:System.Windows.Controls", "global::System.Windows.Controls.Grid.RowProperty")]
    [Arguments("MultiBinding", "clr-namespace:System.Windows.Controls", "global::System.Windows.Controls.Grid.RowProperty")]
    [Arguments("PriorityBinding", "clr-namespace:System.Windows.Controls", "global::System.Windows.Controls.Grid.RowProperty")]
    [Arguments("Binding", "clr-namespace:Application", "global::Application.Grid.RowProperty")]
    [Arguments("MultiBinding", "clr-namespace:Application", "global::Application.Grid.RowProperty")]
    [Arguments("PriorityBinding", "clr-namespace:Application", "global::Application.Grid.RowProperty")]
    public async Task PreservesQualifiedAttachedOwner(string kind, string ns, string target)
    {
        var generated = Compile($"<{kind} />", QualifiedProperty, ns);
        await Assert.That(generated).Contains($".SetBinding({target},");
    }

    /// <summary>Preserves ordinary property binding on an application-defined owner.</summary>
    /// <param name="kind">The binding object kind.</param>
    /// <returns>The ordinary custom property assertions.</returns>
    [Test]
    [Arguments("Binding")]
    [Arguments("MultiBinding")]
    [Arguments("PriorityBinding")]
    public async Task PreservesCustomInstanceProperty(string kind)
    {
        var generated = Emit($$"""
            <p:Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:p="clr-namespace:Application">
              <p:Grid.Row><{{kind}} /></p:Grid.Row>
            </p:Grid>
            """);
        await Assert.That(generated).Contains(".SetBinding(\"Row\",");
    }

    /// <summary>Rejects malformed CLR owner namespaces with a located diagnostic.</summary>
    /// <returns>The malformed namespace assertions.</returns>
    [Test]
    public async Task RejectsMalformedClrOwnerNamespace()
    {
        var failure = await Assert.That(static () => Compile("<PriorityBinding />", QualifiedProperty, "clr-namespace:Application.Bad-Name"))
            .Throws<InvalidDataException>();
        var exception = await Assert.That(failure).IsNotNull();
        await Assert.That(exception.Message).Contains("requires a valid CLR namespace");
    }

    /// <summary>Removes the XAML escape prefix while preserving resource-looking and null-looking literals.</summary>
    /// <param name="kind">The aggregate binding kind.</param>
    /// <returns>The generated literal assertions.</returns>
    [Test]
    [Arguments("MultiBinding")]
    [Arguments("PriorityBinding")]
    public async Task EscapedPoliciesStayLiteral(string kind)
    {
        var generated = Compile($"<{kind} FallbackValue=\"{{}}{{StaticResource Local}}\" TargetNullValue=\"{{}}{{x:Null}}\" />");
        await Assert.That(generated).Contains("FallbackValue = \"{StaticResource Local}\"");
        await Assert.That(generated).Contains("TargetNullValue = \"{x:Null}\"");
        await Assert.That(generated.Contains(LookupDeclaration, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Leaves keyed resource bindings on their direct dictionary lookup path.</summary>
    /// <param name="kind">The binding object kind.</param>
    /// <returns>The dictionary lookup assertions.</returns>
    [Test]
    [Arguments("Binding")]
    [Arguments("MultiBinding")]
    [Arguments("PriorityBinding")]
    public async Task DictionaryResourcesKeepDirectLookups(string kind)
    {
        var policy = kind == BindingKind ? "Source" : "FallbackValue";
        var generated = Emit($$"""
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <UserControl.Resources><x:String x:Key="Local">local</x:String>
                <{{kind}} x:Key="Choice" {{policy}}="{StaticResource Local}" />
              </UserControl.Resources>
            </UserControl>
            """);
        await Assert.That(generated).Contains($"{policy} = rpf0.Resources[\"Local\"]");
        await Assert.That(generated.Contains("(object resourceKey)", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Compiles an ordinary property inside three unattached lexical resource scopes.</summary>
    /// <param name="binding">The binding object markup.</param>
    /// <param name="property">The target property QName.</param>
    /// <param name="ns">The namespace bound to the test prefix.</param>
    /// <returns>The generated initialization statements.</returns>
    private static string Compile(string binding, string property = "TextBlock.Text", string ns = "urn:foreign") => Emit($$"""
        <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:p="{{ns}}">
          <UserControl.Resources><x:String x:Key="Outer">outer</x:String></UserControl.Resources>
          <StackPanel><StackPanel.Resources><x:String x:Key="Local">local</x:String></StackPanel.Resources>
            <TextBlock><{{property}}>{{binding}}</{{property}}></TextBlock>
          </StackPanel>
        </UserControl>
        """);

    /// <summary>Compiles one source while retaining its diagnostic path.</summary>
    /// <param name="source">The XAML source.</param>
    /// <returns>The generated statements.</returns>
    private static string Emit(string source)
    {
        var emitter = new XamlEmitter(new("BindingPropertyLookup.xaml"));
        _ = emitter.Emit(XamlDocument.Parse(source), null, false);
        return emitter.Statements.ToString();
    }

    /// <summary>Counts exact emitted tokens.</summary>
    /// <param name="source">The generated source.</param>
    /// <param name="value">The token to count.</param>
    /// <returns>The number of occurrences.</returns>
    private static int Count(string source, string value)
    {
        var count = 0;
        for (var index = source.IndexOf(value, StringComparison.Ordinal); index >= 0; index = source.IndexOf(value, index + value.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }
}
