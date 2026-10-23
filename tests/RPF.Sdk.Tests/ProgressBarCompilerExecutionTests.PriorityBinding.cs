// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Executes generated priority bindings through the real public binding contracts.</summary>
public sealed partial class ProgressBarCompilerExecutionTests
{
    /// <summary>Follows priority recovery and failure, retained identities, clearing and reassignment.</summary>
    /// <param name="explicitCollection">Whether the child collection uses property syntax.</param>
    /// <returns>The generated consumer assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PriorityBindingExecutesRecoveryAndRetirement(bool explicitCollection)
    {
        const string children = "<Binding Path=\"Preferred\" /><Binding Path=\"Busy\" />";
        var bindings = explicitCollection ? $"<PriorityBinding.Bindings>{children}</PriorityBinding.Bindings>" : children;
        var markup = $$"""
            <UserControl Width="100"><ProgressBar x:Name="Track">
              <ProgressBar.IsIndeterminate><PriorityBinding>{{bindings}}</PriorityBinding></ProgressBar.IsIndeterminate>
            </ProgressBar></UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            var property = global::System.Windows.Controls.ProgressBar.IsIndeterminateProperty;
            var definition = global::System.Windows.Data.BindingOperations.GetPriorityBinding(view.Track, property);
            var expression = global::System.Windows.Data.BindingOperations.GetPriorityBindingExpression(view.Track, property);
            if (definition is null || expression is null || expression.BindingExpressions.Count != 2 ||
                !ReferenceEquals(expression.ParentPriorityBinding, definition) ||
                !ReferenceEquals(global::System.Windows.Data.BindingOperations.GetBindingBase(view.Track, property), definition) ||
                !ReferenceEquals(global::System.Windows.Data.BindingOperations.GetBindingExpressionBase(view.Track, property), expression)) return false;
            view.DataContext = new { Busy = false };
            if (view.Track.IsIndeterminate || !ReferenceEquals(expression.ActiveBindingExpression, expression.BindingExpressions[1])) return false;
            view.DataContext = new { Preferred = true, Busy = false };
            if (!view.Track.IsIndeterminate || !ReferenceEquals(expression.ActiveBindingExpression, expression.BindingExpressions[0])) return false;
            view.DataContext = new { Busy = false };
            if (view.Track.IsIndeterminate || !ReferenceEquals(expression.ActiveBindingExpression, expression.BindingExpressions[1])) return false;
            global::System.Windows.Data.BindingOperations.ClearBinding(view.Track, property);
            if (global::System.Windows.Data.BindingOperations.GetPriorityBindingExpression(view.Track, property) is not null ||
                global::System.Windows.Data.BindingOperations.GetPriorityBinding(view.Track, property) is not null) return false;
            view.DataContext = new { Preferred = true, Busy = false };
            if (view.Track.IsIndeterminate) return false;
            var replacement = global::System.Windows.Data.BindingOperations.SetBinding(view.Track, property, definition);
            return view.Track.IsIndeterminate && !ReferenceEquals(replacement, expression) &&
                ReferenceEquals(global::System.Windows.Data.BindingOperations.GetPriorityBinding(view.Track, property), definition);
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsEqualTo(0);
    }

    /// <summary>Compiles real comparison objects with and without lexical lookup use and retires their style.</summary>
    /// <param name="condition">Whether the comparison is a multi-data condition.</param>
    /// <param name="resourcePolicy">Whether a parent policy needs a lexical lookup function.</param>
    /// <returns>The generated consumer assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task PriorityComparisonObjectsExecute(bool condition, bool resourcePolicy)
    {
        var policy = resourcePolicy ? "FallbackValue=\"{StaticResource Backup}\"" : string.Empty;
        var binding = $"<PriorityBinding {policy}><Binding Path=\"Preferred\" /><Binding Path=\"Busy\" /></PriorityBinding>";
        var comparison = condition
            ? $"<MultiDataTrigger><MultiDataTrigger.Conditions><Condition Value=\"True\"><Condition.Binding>{binding}</Condition.Binding></Condition>" +
                "</MultiDataTrigger.Conditions><Setter Property=\"Opacity\" Value=\"0.25\" /></MultiDataTrigger>"
            : $"<DataTrigger Value=\"True\"><DataTrigger.Binding>{binding}</DataTrigger.Binding><Setter Property=\"Opacity\" Value=\"0.25\" /></DataTrigger>";
        var markup = $$"""
            <UserControl Width="100"><UserControl.Resources>
              <x:String x:Key="Backup">False</x:String>
              <Style x:Key="BusyStyle" TargetType="ProgressBar"><Setter Property="Opacity" Value="1" />
                <Style.Triggers>{{comparison}}</Style.Triggers>
              </Style>
            </UserControl.Resources><ProgressBar x:Name="Track" Style="{StaticResource BusyStyle}" /></UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            view.DataContext = new { Busy = false };
            if (view.Track.Opacity != 1) return false;
            view.DataContext = new { Preferred = true, Busy = false };
            if (view.Track.Opacity != 0.25) return false;
            view.DataContext = new { Busy = false };
            if (view.Track.Opacity != 1) return false;
            view.DataContext = new { Busy = true };
            if (view.Track.Opacity != 0.25) return false;
            view.Track.Style = null;
            if (view.Track.Opacity != 1) return false;
            view.DataContext = new { Preferred = false, Busy = true };
            view.DataContext = new { Preferred = true, Busy = false };
            return view.Track.Opacity == 1;
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsEqualTo(0);
    }

    /// <summary>Emits keyed definitions with dictionary sources and applies their actual retained definition.</summary>
    /// <returns>The generated consumer assertions.</returns>
    [Test]
    public async Task PriorityResourceExecutesActualDictionarySources()
    {
        const string markup = """
            <UserControl Width="100"><UserControl.Resources>
              <x:String x:Key="Backup">backup</x:String>
              <PriorityBinding x:Key="Choice" FallbackValue="{StaticResource Backup}">
                <PriorityBinding.Bindings><Binding Path="Missing" /><Binding Source="{StaticResource Backup}" /></PriorityBinding.Bindings>
              </PriorityBinding>
            </UserControl.Resources><TextBlock x:Name="Output" /></UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            var definition = view.Resources["Choice"] as global::System.Windows.Data.PriorityBinding;
            if (definition is null || definition.Bindings.Count != 2 || definition.FallbackValue is not string fallback || fallback != "backup") return false;
            var expression = global::System.Windows.Data.BindingOperations.SetBinding(
                view.Output, global::System.Windows.Controls.TextBlock.TextProperty, definition);
            return view.Output.Text == "backup" && ReferenceEquals(expression.ParentBindingBase, definition);
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsEqualTo(0);
    }
}
