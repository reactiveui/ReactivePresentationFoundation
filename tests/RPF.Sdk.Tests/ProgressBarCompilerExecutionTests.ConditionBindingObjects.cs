// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Executes generated object-valued multi-data condition bindings.</summary>
public sealed partial class ProgressBarCompilerExecutionTests
{
    /// <summary>Compiles actual property-element conditions and follows context replacement and style retirement.</summary>
    /// <param name="aggregate">Whether the condition uses a composite binding.</param>
    /// <returns>The generated consumer assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConditionBindingObjectsExecuteActualConsumers(bool aggregate)
    {
        var markup = $$"""
            <UserControl Width="100" xmlns:local="clr-namespace:ProgressFeedbackFixture">
              <UserControl.Resources>
                <local:BothConverter x:Key="Both" />
                <Style x:Key="BusyStyle" TargetType="ProgressBar">
                  <Setter Property="Opacity" Value="1" />
                  <Style.Triggers><MultiDataTrigger><MultiDataTrigger.Conditions>
                    <Condition Value="True" SourceName=""><Condition.Binding>
                      {{ConditionBindingObject(aggregate)}}
                    </Condition.Binding></Condition>
                    <Condition Binding="{Binding Busy}" Value="True" />
                  </MultiDataTrigger.Conditions><Setter Property="Opacity" Value="0.25" /></MultiDataTrigger></Style.Triggers>
                </Style>
              </UserControl.Resources>
              <ProgressBar x:Name="Track" Style="{StaticResource BusyStyle}" />
            </UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            var trigger = view.Track.Style?.Triggers[0] as global::System.Windows.MultiDataTrigger;
            if (trigger is null || trigger.Conditions.Count != 2 ||
                trigger.Conditions[0].Value is not string text || text != "True" ||
                trigger.Conditions[0].SourceName != "" || trigger.Conditions[1].SourceName is not null) return false;
            view.DataContext = new FeedbackSource { Busy = false };
            if (view.Track.Opacity != 1) return false;
            view.DataContext = new FeedbackSource { Busy = true };
            if (view.Track.Opacity != 0.25) return false;
            view.DataContext = new FeedbackSource { Busy = false };
            if (view.Track.Opacity != 1) return false;
            view.DataContext = new FeedbackSource { Busy = true };
            if (view.Track.Opacity != 0.25) return false;
            view.Track.Style = null;
            if (view.Track.Opacity != 1) return false;
            view.DataContext = new FeedbackSource { Busy = false };
            view.DataContext = new FeedbackSource { Busy = true };
            return view.Track.Opacity == 1;
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsEqualTo(0);
    }

    /// <summary>Executes condition objects in template content and retires them when the template is replaced.</summary>
    /// <param name="aggregate">Whether the condition uses a composite binding.</param>
    /// <returns>The generated consumer assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TemplateConditionBindingObjectsExecuteActualConsumers(bool aggregate)
    {
        var markup = $$"""
            <UserControl Width="100" xmlns:local="clr-namespace:ProgressFeedbackFixture">
              <UserControl.Resources><local:BothConverter x:Key="Both" /></UserControl.Resources>
              <Button x:Name="Templated"><Button.Template><ControlTemplate TargetType="Button">
                <Border Name="Chrome" Opacity="1" />
                <ControlTemplate.Triggers><MultiDataTrigger><MultiDataTrigger.Conditions>
                  <Condition Value="True"><Condition.Binding>{{ConditionBindingObject(aggregate)}}</Condition.Binding></Condition>
                  <Condition Binding="{Binding Busy}" Value="True" />
                </MultiDataTrigger.Conditions><Setter TargetName="Chrome" Property="Opacity" Value="0.25" />
                </MultiDataTrigger></ControlTemplate.Triggers>
              </ControlTemplate></Button.Template></Button>
            </UserControl>
            """;
        const string verify = """
            var view = new View();
            view.InitializeComponent();
            view.DataContext = new FeedbackSource { Busy = false };
            if (!view.Templated.ApplyTemplate() || view.Templated.Template is null) return false;
            var chrome = view.Templated.Template.FindName("Chrome", view.Templated) as global::System.Windows.Controls.Border;
            if (chrome is null || chrome.Opacity != 1) return false;
            view.DataContext = new FeedbackSource { Busy = true };
            if (chrome.Opacity != 0.25) return false;
            view.DataContext = new FeedbackSource { Busy = false };
            if (chrome.Opacity != 1) return false;
            view.DataContext = new FeedbackSource { Busy = true };
            if (chrome.Opacity != 0.25) return false;
            view.Templated.Template = null;
            if (chrome.Opacity != 1) return false;
            view.DataContext = new FeedbackSource { Busy = false };
            view.DataContext = new FeedbackSource { Busy = true };
            return chrome.Opacity == 1;
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsEqualTo(0);
    }

    /// <summary>Creates the supported regular or composite condition binding declaration.</summary>
    /// <param name="aggregate">Whether the declaration uses a composite binding.</param>
    /// <returns>The property-element child markup.</returns>
    private static string ConditionBindingObject(bool aggregate) => aggregate
        ? "<MultiBinding Converter=\"{StaticResource Both}\" FallbackValue=\"{StaticResource Both}\" Mode=\"OneWay\"><Binding Path=\"Busy\" /><Binding Path=\"Busy\" /></MultiBinding>"
        : "<Binding Path=\"Busy\" />";
}
