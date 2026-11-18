// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Collections.ObjectModel;

namespace RPF.Presentation.Tests;

/// <summary>Checks the visual states that <c>Control.UpdateVisualState</c> of WPF moves a button and a text box to, from the properties the states depend on.</summary>
[NotInParallel]
public sealed class ControlVisualStateTests
{
    /// <summary>The name of the group of the common states.</summary>
    private const string CommonGroup = "CommonStates";

    /// <summary>The name of the group of the focus states.</summary>
    private const string FocusGroup = "FocusStates";

    /// <summary>The name of the state of a control that has no keyboard focus.</summary>
    private const string UnfocusedState = "Unfocused";

    /// <summary>The name of the state of a control that is enabled.</summary>
    private const string NormalState = "Normal";

    /// <summary>The name of the state of a control that is disabled.</summary>
    private const string DisabledState = "Disabled";

    /// <summary>A button goes to the disabled state while it is disabled and to the normal state again when it is enabled.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ButtonFollowsItsEnabledState()
    {
        var button = CreateButton();
        var root = (FrameworkElement)VisualTreeHelper.GetChild(button, 0);
        var initial = (StateOf(root, CommonGroup), StateOf(root, FocusGroup));
        button.IsEnabled = false;
        var disabled = StateOf(root, CommonGroup);
        button.IsEnabled = true;
        var enabled = StateOf(root, CommonGroup);
        await Assert.That(initial).IsEqualTo((NormalState, UnfocusedState));
        await Assert.That(disabled).IsEqualTo(DisabledState);
        await Assert.That(enabled).IsEqualTo(NormalState);
    }

    /// <summary>A text box goes to the read only state, the disabled state and the normal state, and to the focus states.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TextBoxFollowsItsReadOnlyAndEnabledState()
    {
        var text = CreateTextBox();
        var root = (FrameworkElement)VisualTreeHelper.GetChild(text, 0);
        var initial = (StateOf(root, CommonGroup), StateOf(root, FocusGroup));
        text.IsReadOnly = true;
        var readOnly = StateOf(root, CommonGroup);
        text.IsEnabled = false;
        var disabled = StateOf(root, CommonGroup);
        text.IsEnabled = true;
        text.IsReadOnly = false;
        var normal = StateOf(root, CommonGroup);
        await Assert.That(initial).IsEqualTo((NormalState, UnfocusedState));
        await Assert.That(readOnly).IsEqualTo("ReadOnly");
        await Assert.That(disabled).IsEqualTo(DisabledState);
        await Assert.That(normal).IsEqualTo(NormalState);
    }

    /// <summary>The state of a control is not updated while its template is applied, and is the right one when the application has ended.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateApplicationEndsInTheStateOfTheProperties()
    {
        var button = new Button { IsEnabled = false, Template = CreateTemplate() };
        _ = button.ApplyTemplate();
        var root = (FrameworkElement)VisualTreeHelper.GetChild(button, 0);
        await Assert.That(StateOf(root, CommonGroup)).IsEqualTo(DisabledState);
    }

    /// <summary>Creates a button whose template has groups of the common and the focus states.</summary>
    /// <returns>The button, with its template applied.</returns>
    private static Button CreateButton()
    {
        var button = new Button { Template = CreateTemplate() };
        _ = button.ApplyTemplate();
        return button;
    }

    /// <summary>Creates a text box whose template has groups of the common and the focus states.</summary>
    /// <returns>The text box, with its template applied.</returns>
    private static TextBox CreateTextBox()
    {
        var text = new TextBox { Template = new(typeof(TextBox)) { VisualTree = CreateRoot() } };
        _ = text.ApplyTemplate();
        return text;
    }

    /// <summary>Creates a template of a button whose root holds groups of states that exist only by their names.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTemplate() => new(typeof(Button)) { VisualTree = CreateRoot() };

    /// <summary>Creates the root of a template, whose state groups each instance of the template owns.</summary>
    /// <returns>The factory of the root.</returns>
    private static FrameworkElementFactory CreateRoot()
    {
        var root = new FrameworkElementFactory(typeof(Grid));
        root.SetValue(VisualStateManager.VisualStateGroupsProperty, new GroupsExtension());
        return root;
    }

    /// <summary>Gets the name of the current state of a group of a template root.</summary>
    /// <param name="root">The element that holds the groups.</param>
    /// <param name="group">The name of the group.</param>
    /// <returns>The name of the state, or null.</returns>
    private static string? StateOf(FrameworkElement root, string group)
    {
        foreach (var candidate in VisualStateManager.GetVisualStateGroups(root))
        {
            if (candidate is VisualStateGroup found && found.Name == group)
            {
                return found.CurrentState?.Name;
            }
        }

        return null;
    }

    /// <summary>Creates the state groups of one instance of a template.</summary>
    private sealed class GroupsExtension : System.Windows.Markup.MarkupExtension
    {
        /// <summary>Creates the groups.</summary>
        /// <param name="serviceProvider">The service provider of the target.</param>
        /// <returns>A collection of the groups.</returns>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            var common = new VisualStateGroup { Name = CommonGroup };
            foreach (var name in new[] { NormalState, "MouseOver", "Pressed", DisabledState, "ReadOnly" })
            {
                _ = common.States.Add(new VisualState { Name = name });
            }

            var focus = new VisualStateGroup { Name = FocusGroup };
            _ = focus.States.Add(new VisualState { Name = "Focused" });
            _ = focus.States.Add(new VisualState { Name = UnfocusedState });
            return new ObservableCollection<VisualStateGroup> { common, focus };
        }
    }
}
#endif
