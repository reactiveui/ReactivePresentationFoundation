// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Verifies a multi-binding that names a binding group takes part in the group's edit transactions.</summary>
public sealed class MultiBindingGroupTests
{
    /// <summary>The name of the group the bindings join.</summary>
    private const string GroupName = "Name";

    /// <summary>The first name the source starts with.</summary>
    private const string InitialFirst = "Ada";

    /// <summary>The last name the source starts with.</summary>
    private const string InitialLast = "Lovelace";

    /// <summary>The combined name after the source starts.</summary>
    private const string InitialName = "Ada|Lovelace";

    /// <summary>The combined name a user types.</summary>
    private const string EditedName = "Grace|Hopper";

    /// <summary>The first name the user's edit carries.</summary>
    private const string EditedFirst = "Grace";

    /// <summary>The last name the user's edit carries.</summary>
    private const string EditedLast = "Hopper";

    /// <summary>The number of members of the two-member group.</summary>
    private const int TwoMembers = 2;

    /// <summary>A multi-binding with a group name no longer throws and joins the named group of an ancestor.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MultiBindingJoinsTheNamedGroup()
    {
        var (group, _, target) = CreateEditor(new(), GroupName);

        var expression = BindingOperations.GetMultiBindingExpression(target, TextBox.TextProperty);

        await Assert.That(expression).IsNotNull();
        await Assert.That(expression!.BindingGroup).IsSameReferenceAs(group);
        await Assert.That(group.BindingExpressions.Contains(expression)).IsTrue();
        await Assert.That(group.BindingExpressions.Count).IsEqualTo(1);
    }

    /// <summary>A multi-binding whose group name matches no ancestor group stays out of every group.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MultiBindingWithAnUnknownGroupNameStaysUngrouped()
    {
        var (group, _, target) = CreateEditor(new(), "Other");

        var expression = BindingOperations.GetMultiBindingExpression(target, TextBox.TextProperty);

        await Assert.That(expression!.BindingGroup).IsNull();
        await Assert.That(group.BindingExpressions.Count).IsEqualTo(0);
    }

    /// <summary>A multi-binding without a group name does not join a group.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MultiBindingWithoutAGroupNameStaysUngrouped()
    {
        var (group, _, target) = CreateEditor(new(), string.Empty);

        var expression = BindingOperations.GetMultiBindingExpression(target, TextBox.TextProperty);

        await Assert.That(expression!.BindingGroup).IsNull();
        await Assert.That(group.BindingExpressions.Count).IsEqualTo(0);
    }

    /// <summary>An edit of the target is held back until the group commits, and then written to every child source.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EditsAreWrittenWhenTheGroupCommits()
    {
        var source = new PersonSource();
        var (group, _, target) = CreateEditor(source, GroupName);

        target.Text = EditedName;
        var beforeCommit = (source.FirstName, source.LastName);
        var dirty = group.IsDirty;
        var committed = group.CommitEdit();

        await Assert.That(beforeCommit).IsEqualTo((InitialFirst, InitialLast));
        await Assert.That(dirty).IsTrue();
        await Assert.That(committed).IsTrue();
        await Assert.That(source.FirstName).IsEqualTo(EditedFirst);
        await Assert.That(source.LastName).IsEqualTo(EditedLast);
    }

    /// <summary>Cancelling the edit restores the target from the sources and writes nothing.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CancelEditRestoresTheTarget()
    {
        var source = new PersonSource();
        var (group, _, target) = CreateEditor(source, GroupName);

        target.Text = EditedName;
        group.CancelEdit();

        await Assert.That(target.Text).IsEqualTo(InitialName);
        await Assert.That(source.FirstName).IsEqualTo(InitialFirst);
        await Assert.That(source.LastName).IsEqualTo(InitialLast);
    }

    /// <summary>An ungrouped multi-binding keeps writing without a commit when its trigger is property changed.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UngroupedMultiBindingKeepsItsOwnTrigger()
    {
        var source = new PersonSource();
        var (_, _, target) = CreateEditor(source, string.Empty, UpdateSourceTrigger.PropertyChanged);

        target.Text = EditedName;

        await Assert.That(source.FirstName).IsEqualTo(EditedFirst);
        await Assert.That(source.LastName).IsEqualTo(EditedLast);
    }

    /// <summary>Clearing the binding removes the expression from its group.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ClearingTheBindingLeavesTheGroup()
    {
        var (group, _, target) = CreateEditor(new(), GroupName);

        BindingOperations.ClearBinding(target, TextBox.TextProperty);

        await Assert.That(group.BindingExpressions.Count).IsEqualTo(0);
    }

    /// <summary>A multi-binding and an ordinary binding of the same group commit together.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MultiBindingAndBindingCommitTogether()
    {
        var source = new PersonSource();
        var group = new BindingGroup { Name = GroupName };
        var owner = new Grid { DataContext = source, BindingGroup = group };
        var name = new TextBox();
        var other = new TextBox();
        _ = owner.Children.Add(name);
        _ = owner.Children.Add(other);
        _ = name.SetBinding(TextBox.TextProperty, CreateDefinition(source, GroupName, UpdateSourceTrigger.Default));
        _ = other.SetBinding(TextBox.TextProperty, new Binding(nameof(PersonSource.Title)) { Mode = BindingMode.TwoWay, BindingGroupName = GroupName });

        name.Text = EditedName;
        other.Text = "Countess";
        var beforeCommit = source.Title;
        var committed = group.CommitEdit();

        await Assert.That(group.BindingExpressions.Count).IsEqualTo(TwoMembers);
        await Assert.That(beforeCommit).IsEmpty();
        await Assert.That(committed).IsTrue();
        await Assert.That(source.Title).IsEqualTo("Countess");
        await Assert.That(source.FirstName).IsEqualTo(EditedFirst);
    }

    /// <summary>Builds an editor whose multi-binding names a group of its ancestor.</summary>
    /// <param name="source">The source model.</param>
    /// <param name="groupName">The group name of the multi-binding.</param>
    /// <param name="trigger">The update trigger of the multi-binding.</param>
    /// <returns>The group, its owner and the target.</returns>
    private static (BindingGroup Group, Grid Owner, TextBox Target) CreateEditor(PersonSource source, string groupName, UpdateSourceTrigger trigger = UpdateSourceTrigger.Default)
    {
        var group = new BindingGroup { Name = GroupName };
        var owner = new Grid { BindingGroup = group };
        var target = new TextBox();
        _ = owner.Children.Add(target);
        _ = target.SetBinding(TextBox.TextProperty, CreateDefinition(source, groupName, trigger));
        return (group, owner, target);
    }

    /// <summary>Creates an editable aggregate over both name properties.</summary>
    /// <param name="source">The source model.</param>
    /// <param name="groupName">The group name.</param>
    /// <param name="trigger">The update trigger.</param>
    /// <returns>The definition.</returns>
    private static MultiBinding CreateDefinition(PersonSource source, string groupName, UpdateSourceTrigger trigger)
    {
        var definition = new MultiBinding
        {
            Converter = new NameConverter(),
            Mode = BindingMode.TwoWay,
            BindingGroupName = groupName,
            UpdateSourceTrigger = trigger,
        };
        definition.Bindings.Add(new Binding(nameof(PersonSource.FirstName)) { Source = source });
        definition.Bindings.Add(new Binding(nameof(PersonSource.LastName)) { Source = source });
        return definition;
    }

    /// <summary>Holds a first name, a last name and a title that bindings write.</summary>
    private sealed class PersonSource
    {
        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = InitialFirst;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = InitialLast;

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;
    }

    /// <summary>Joins and splits a name with a bar.</summary>
    private sealed class NameConverter : IMultiValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) => $"{values[0]}|{values[1]}";

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            var parts = ((string)value).Split('|', TwoMembers);
            return parts.Length == TwoMembers ? [parts[0], parts[1]] : [Binding.DoNothing, Binding.DoNothing];
        }
    }
}
