// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Executes generated object-valued data trigger bindings.</summary>
public sealed partial class ProgressBarCompilerExecutionTests
{
    /// <summary>Compiles actual property-element bindings and follows context replacement and retirement.</summary>
    /// <param name="aggregate">Whether the declaration uses a composite binding.</param>
    /// <returns>The generated consumer assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DataTriggerBindingObjectsExecuteActualConsumers(bool aggregate)
    {
        var binding = aggregate
            ? "<MultiBinding Converter=\"{StaticResource Both}\" Mode=\"OneWay\"><Binding Path=\"Busy\" /><Binding Path=\"Busy\" /></MultiBinding>"
            : "<Binding Path=\"Busy\" />";
        var markup = $$"""
            <UserControl Width="100" xmlns:local="clr-namespace:ProgressFeedbackFixture">
              <UserControl.Resources>
                <local:BothConverter x:Key="Both" />
                <Style x:Key="BusyStyle" TargetType="ProgressBar">
                  <Setter Property="Opacity" Value="1" />
                  <Style.Triggers><DataTrigger Value="True"><DataTrigger.Binding>
                    {{binding}}
                  </DataTrigger.Binding><Setter Property="Opacity" Value="0.25" /></DataTrigger></Style.Triggers>
                </Style>
              </UserControl.Resources>
              <ProgressBar x:Name="Track" Style="{StaticResource BusyStyle}" />
            </UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            view.DataContext = new FeedbackSource { Busy = false };
            if (view.Track.Opacity != 1) return false;
            view.DataContext = new FeedbackSource { Busy = true };
            if (view.Track.Opacity != 0.25) return false;
            view.DataContext = new FeedbackSource { Busy = false };
            if (view.Track.Opacity != 1) return false;
            view.Track.Style = null;
            view.DataContext = new FeedbackSource { Busy = true };
            return view.Track.Opacity == 1;
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsEqualTo(0);
    }
}
