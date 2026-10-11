// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Verifies that trigger bindings declare lexical lookup functions only for emitted resource calls.</summary>
public sealed class TriggerBindingLookupCompilerTests
{
    /// <summary>A rule whose text resembles a generated resource call.</summary>
    private const string LiteralRuleBinding = "<Binding Path=\"{StaticResource Key}\" StringFormat=\"rpf4(&quot;Key&quot;)\">" +
        "<Binding.ValidationRules><local:ReadyRule Text=\"rpf4(&quot;Key&quot;)\" /></Binding.ValidationRules></Binding>";

    /// <summary>A rule containing a resource independently of its binding options.</summary>
    private const string ResourceRuleBinding = "<Binding Path=\"{StaticResource Key}\" StringFormat=\"rpf4(&quot;Key&quot;)\">" +
        "<Binding.ValidationRules><local:ReadyRule Text=\"{StaticResource Key}\" /></Binding.ValidationRules></Binding>";

    /// <summary>An aggregate and child sharing several actual resource lookups.</summary>
    private const string ResourceAggregateBinding = "<MultiBinding Converter=\"{StaticResource Key}\" FallbackValue=\"{StaticResource Key}\">" +
        "<Binding Source=\"{StaticResource Key}\" Converter=\"{StaticResource Key}\" /></MultiBinding>";

    /// <summary>Omits unused lookup functions for attribute, object, aggregate, and validation-rule declarations.</summary>
    /// <param name="condition">Whether the binding belongs to a multi-data condition.</param>
    /// <param name="binding">The binding attribute or object declaration.</param>
    /// <returns>The generated lookup assertions.</returns>
    [Test]
    [Arguments(false, "{Binding Ready}")]
    [Arguments(true, "{Binding Ready}")]
    [Arguments(false, "<Binding Path=\"Ready\" />")]
    [Arguments(true, "<Binding Path=\"Ready\" />")]
    [Arguments(false, "<MultiBinding><Binding Path=\"Ready\" /><Binding Path=\"Other\" /></MultiBinding>")]
    [Arguments(true, "<MultiBinding><Binding Path=\"Ready\" /><Binding Path=\"Other\" /></MultiBinding>")]
    [Arguments(false, LiteralRuleBinding)]
    [Arguments(true, ResourceRuleBinding)]
    public async Task OmitsUnusedSceneLookup(bool condition, string binding)
    {
        var generated = CompileScene(condition, binding);
        await Assert.That(generated.Contains("(object resourceKey)", StringComparison.Ordinal)).IsFalse();
        await Assert.That(generated.Contains('\0', StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Shares one exact lexical lookup across every resource option and aggregate child binding.</summary>
    /// <param name="condition">Whether the binding belongs to a multi-data condition.</param>
    /// <param name="binding">The binding attribute or object declaration.</param>
    /// <param name="calls">The number of resource references requiring the lookup.</param>
    /// <returns>The generated lookup assertions.</returns>
    [Test]
    [Arguments(false, "{Binding Ready, Source={StaticResource Key}, Converter={StaticResource Key}}", 2)]
    [Arguments(true, "{Binding Ready, Source={StaticResource Key}, Converter={StaticResource Key}}", 2)]
    [Arguments(false, "<Binding Path=\"Ready\" Source=\"{StaticResource Key}\" Converter=\"{StaticResource Key}\" />", 2)]
    [Arguments(true, "<Binding Path=\"Ready\" Source=\"{StaticResource Key}\" Converter=\"{StaticResource Key}\" />", 2)]
    [Arguments(false, ResourceAggregateBinding, 4)]
    [Arguments(true, ResourceAggregateBinding, 4)]
    public async Task DeclaresUsedSceneLookupOnce(bool condition, string binding, int calls)
    {
        var generated = CompileScene(condition, binding);
        await Assert.That(CountOccurrences(generated, "(object resourceKey)")).IsEqualTo(1);
        var start = generated.IndexOf("object ", StringComparison.Ordinal);
        var end = generated.IndexOf('\n', start);
        var declaration = generated[start..end];
        var function = declaration["object ".Length..declaration.IndexOf('(', StringComparison.Ordinal)];
        await Assert.That(CountOccurrences(generated, $"{function}(\"Key\")")).IsEqualTo(calls);
        await Assert.That(declaration).Contains(".Resources.TryGetValue(resourceKey, out var ");
        await Assert.That(declaration).Contains(".FindResource(resourceKey)");
        await Assert.That(generated.Contains('\0', StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Counts exact generated tokens without allocating split arrays.</summary>
    /// <param name="source">The generated statements.</param>
    /// <param name="value">The generated token.</param>
    /// <returns>The number of non-overlapping occurrences.</returns>
    private static int CountOccurrences(string source, string value)
    {
        var count = 0;
        for (var index = source.IndexOf(value, StringComparison.Ordinal); index >= 0; index = source.IndexOf(value, index + value.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }

    /// <summary>Compiles bindings in nested framework scopes before their generated ancestors are attached.</summary>
    /// <param name="condition">Whether to generate a multi-data condition.</param>
    /// <param name="binding">The binding attribute or object declaration.</param>
    /// <returns>The generated scene statements.</returns>
    private static string CompileScene(bool condition, string binding)
    {
        var kind = condition ? "Condition" : "DataTrigger";
        var comparison = binding.StartsWith('{')
            ? $"<{kind} Binding=\"{binding}\" Value=\"True\" />"
            : $"<{kind} Value=\"True\"><{kind}.Binding>{binding}</{kind}.Binding></{kind}>";
        var trigger = condition ? $"<MultiDataTrigger><MultiDataTrigger.Conditions>{comparison}</MultiDataTrigger.Conditions></MultiDataTrigger>" : comparison;
        var root = XamlDocument.Parse($"""
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:local="clr-namespace:TriggerBindingLookupFixture">
              <StackPanel><StackPanel.Resources><Style TargetType="Button"><Style.Triggers>
                {trigger}
              </Style.Triggers></Style></StackPanel.Resources></StackPanel>
            </UserControl>
            """);
        var emitter = new XamlEmitter(new("TriggerBindingLookup.xaml"));
        _ = emitter.Emit(root, null, false);
        return emitter.Statements.ToString();
    }
}
