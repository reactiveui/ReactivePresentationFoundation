// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Executes standard Binding target-value policies against generated controls.</summary>
public sealed partial class ProgressBarCompilerExecutionTests
{
    /// <summary>Applies typed target policies and retains them through source replacement.</summary>
    /// <param name="objectElement">Whether Binding uses object syntax.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BindingValuePoliciesExecuteTypedTargets(bool objectElement)
    {
        var binding = objectElement
            ? "<ProgressBar.Value><Binding Path=\"Amount\" Mode=\"OneWay\" FallbackValue=\"25\" TargetNullValue=\"75\" /></ProgressBar.Value>"
            : string.Empty;
        var attribute = objectElement ? string.Empty : "Value=\"{Binding Amount, Mode=OneWay, FallbackValue=25, TargetNullValue=75}\"";
        var markup = $"<UserControl Width=\"100\"><ProgressBar x:Name=\"Track\" {attribute}>{binding}</ProgressBar></UserControl>";
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            view.DataContext = new { Other = 1 };
            if (view.Track.Value != 25) return false;
            view.DataContext = new { Amount = (double?)null };
            if (view.Track.Value != 75) return false;
            view.DataContext = new { Amount = (double?)50 };
            if (view.Track.Value != 50) return false;
            view.DataContext = new { Other = 1 };
            return view.Track.Value == 25;
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsEqualTo(0);
    }

    /// <summary>Resolves lexical resources and distinguishes explicit null from an omitted policy.</summary>
    /// <param name="objectElement">Whether Binding uses object syntax.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BindingValuePoliciesExecuteResourcesAndExplicitNull(bool objectElement)
    {
        const string markupBinding = "Text=\"{Binding Value, FallbackValue={StaticResource Backup}, TargetNullValue={StaticResource Empty}}\"";
        const string objectBinding = "<TextBlock.Text><Binding Path=\"Value\" FallbackValue=\"{StaticResource Backup}\" TargetNullValue=\"{StaticResource Empty}\" /></TextBlock.Text>";
        var markup = $$$"""
            <UserControl Width="100">
              <UserControl.Resources><x:String x:Key="Backup">missing</x:String><x:String x:Key="Empty">empty</x:String></UserControl.Resources>
              <StackPanel>
                <TextBlock x:Name="Policy" {{{(objectElement ? string.Empty : markupBinding)}}}>{{{(objectElement ? objectBinding : string.Empty)}}}</TextBlock>
                <TextBlock x:Name="NullPolicy" Text="{Binding Value, FallbackValue={x:Null}, TargetNullValue={x:Null}}" />
              </StackPanel>
            </UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            view.DataContext = new { Other = 1 };
            if (view.Policy.Text != "missing") return false;
            var definition = global::System.Windows.Data.BindingOperations.GetBinding(view.NullPolicy, global::System.Windows.Controls.TextBlock.TextProperty);
            if (definition is null || definition.FallbackValue is not null || definition.TargetNullValue is not null ||
                !definition.ShouldSerializeFallbackValue() || !definition.ShouldSerializeTargetNullValue()) return false;
            view.DataContext = new { Value = (string?)null };
            if (view.Policy.Text != "empty") return false;
            view.DataContext = new { Value = "ready" };
            return view.Policy.Text == "ready" && view.NullPolicy.Text == "ready";
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsEqualTo(0);
    }
}
