// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the children of a multi-binding take part in the proposed values and the validation steps of a binding group.</summary>
public sealed class MultiBindingGroupProposalTests
{
    /// <summary>The name of the group the bindings join.</summary>
    private const string GroupName = "Name";

    /// <summary>The first name the source starts with.</summary>
    private const string InitialFirst = "Ada";

    /// <summary>The last name the source starts with.</summary>
    private const string InitialLast = "Lovelace";

    /// <summary>The combined name a user types.</summary>
    private const string EditedName = "Grace|Hopper";

    /// <summary>The first name the user's edit carries.</summary>
    private const string EditedFirst = "Grace";

    /// <summary>The last name the user's edit carries.</summary>
    private const string EditedLast = "Hopper";

    /// <summary>Selects the optional features of the aggregate that a test builds.</summary>
    [Flags]
    private enum DefinitionOptions
    {
        /// <summary>No option.</summary>
        None = 0,

        /// <summary>The aggregate carries logging validation rules.</summary>
        Rules = 1,

        /// <summary>The aggregate writes when its target changes.</summary>
        PropertyChanged = 2,

        /// <summary>The converted-value rule rejects the value.</summary>
        Reject = 4,

        /// <summary>The aggregate does not write its sources.</summary>
        OneWay = 8,
    }

    /// <summary>A group rule reads the converted values of the children while the group validates.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GroupRuleReadsTheConvertedChildValues()
    {
        var source = new PersonSource();
        var (group, _, target) = CreateEditor(source, GroupName, DefinitionOptions.None);
        var rule = new GroupReadRule(ValidationStep.ConvertedProposedValue, source);
        group.ValidationRules.Add(rule);

        target.Text = EditedName;
        var committed = group.CommitEdit();

        await Assert.That(committed).IsTrue();
        await Assert.That(rule.First).IsEqualTo(EditedFirst);
        await Assert.That(rule.Last).IsEqualTo(EditedLast);
        await Assert.That(source.FirstName).IsEqualTo(EditedFirst);
    }

    /// <summary>A group rule at the raw step reads the values that the reverse converter produced for the children.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GroupRuleReadsTheRawChildValues()
    {
        var source = new PersonSource();
        var (group, _, target) = CreateEditor(source, GroupName, DefinitionOptions.None);
        var rule = new GroupReadRule(ValidationStep.RawProposedValue, source);
        group.ValidationRules.Add(rule);

        target.Text = EditedName;
        _ = group.ValidateWithoutUpdate();

        await Assert.That(rule.First).IsEqualTo(EditedFirst);
        await Assert.That(rule.Last).IsEqualTo(EditedLast);
        await Assert.That(source.FirstName).IsEqualTo(InitialFirst);
    }

    /// <summary>A group rule that rejects a child value stops the commit before any source is written.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RejectingGroupRuleKeepsTheSourcesUntouched()
    {
        var source = new PersonSource();
        var (group, _, target) = CreateEditor(source, GroupName, DefinitionOptions.None);
        group.ValidationRules.Add(new GroupReadRule(ValidationStep.ConvertedProposedValue, source) { Reject = EditedLast });

        target.Text = EditedName;
        var committed = group.CommitEdit();

        await Assert.That(committed).IsFalse();
        await Assert.That(source.FirstName).IsEqualTo(InitialFirst);
        await Assert.That(source.LastName).IsEqualTo(InitialLast);
        await Assert.That(group.HasValidationError).IsTrue();
    }

    /// <summary>The proposals of the children outlive the multi-binding when the group shares proposed values.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SharedProposalsOutliveTheMultiBinding()
    {
        var source = new PersonSource();
        var (group, _, target) = CreateEditor(source, GroupName, DefinitionOptions.None);
        group.SharesProposedValues = true;

        target.Text = EditedName;
        BindingOperations.ClearBinding(target, TextBox.TextProperty);
        var found = group.TryGetValue(source, nameof(PersonSource.FirstName), out var first);
        var foundLast = group.TryGetValue(source, nameof(PersonSource.LastName), out var last);

        await Assert.That(found).IsTrue();
        await Assert.That(first).IsEqualTo(EditedFirst);
        await Assert.That(foundLast).IsTrue();
        await Assert.That(last).IsEqualTo(EditedLast);
        await Assert.That(group.IsDirty).IsTrue();
    }

    /// <summary>Outside of a validation pass the children report the value of the target as their raw proposal.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ChildrenReportTheTargetValueOutsideValidation()
    {
        var source = new PersonSource();
        var (group, _, target) = CreateEditor(source, GroupName, DefinitionOptions.None);

        target.Text = EditedName;
        var found = group.TryGetValue(source, nameof(PersonSource.FirstName), out var value);

        await Assert.That(found).IsTrue();
        await Assert.That(value).IsEqualTo(EditedName);
    }

    /// <summary>An unnamed multi-binding joins the implicit group of the data context that its children write.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UnnamedMultiBindingJoinsTheImplicitGroup()
    {
        var source = new PersonSource();
        var group = new BindingGroup();
        var owner = new Grid { DataContext = source, BindingGroup = group };
        var target = new TextBox();
        _ = owner.Children.Add(target);
        _ = target.SetBinding(TextBox.TextProperty, CreateDefinition(null, string.Empty, DefinitionOptions.None));

        var expression = BindingOperations.GetMultiBindingExpression(target, TextBox.TextProperty);
        target.Text = EditedName;
        var committed = group.CommitEdit();

        await Assert.That(expression!.BindingGroup).IsSameReferenceAs(group);
        await Assert.That(group.BindingExpressions.Contains(expression)).IsTrue();
        await Assert.That(committed).IsTrue();
        await Assert.That(source.FirstName).IsEqualTo(EditedFirst);
    }

    /// <summary>An unnamed multi-binding stays out of the group when its target has another data context.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UnnamedMultiBindingWithAnotherDataContextStaysUngrouped()
    {
        var group = new BindingGroup();
        var owner = new Grid { DataContext = new PersonSource(), BindingGroup = group };
        var target = new TextBox { DataContext = new PersonSource() };
        _ = owner.Children.Add(target);
        _ = target.SetBinding(TextBox.TextProperty, CreateDefinition(null, string.Empty, DefinitionOptions.None));

        var expression = BindingOperations.GetMultiBindingExpression(target, TextBox.TextProperty);

        await Assert.That(expression!.BindingGroup).IsNull();
        await Assert.That(group.BindingExpressions.Count).IsEqualTo(0);
    }

    /// <summary>An unnamed multi-binding whose children do not write their sources stays out of the group.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UnnamedReadOnlyMultiBindingStaysUngrouped()
    {
        var group = new BindingGroup();
        var owner = new Grid { DataContext = new PersonSource(), BindingGroup = group };
        var target = new TextBox();
        _ = owner.Children.Add(target);
        _ = target.SetBinding(TextBox.TextProperty, CreateDefinition(null, string.Empty, DefinitionOptions.OneWay));

        var expression = BindingOperations.GetMultiBindingExpression(target, TextBox.TextProperty);

        await Assert.That(expression!.BindingGroup).IsNull();
    }

    /// <summary>The rules of the multi-binding run at the raw, converted, updated and committed steps of a group commit.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MultiBindingRulesRunAtEveryStepOfAGroupCommit()
    {
        var source = new PersonSource();
        var log = new List<string>();
        var (group, _, target) = CreateEditor(source, GroupName, DefinitionOptions.Rules, log);

        target.Text = EditedName;
        var committed = group.CommitEdit();

        await Assert.That(committed).IsTrue();
        await Assert.That(string.Join(",", log)).IsEqualTo("RawProposedValue:String,ConvertedProposedValue:Object[],UpdatedValue:MultiBindingExpression,CommittedValue:MultiBindingExpression");
        await Assert.That(source.FirstName).IsEqualTo(EditedFirst);
    }

    /// <summary>The rules of an ungrouped multi-binding run at every step when it writes its sources.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MultiBindingRulesRunWithoutAGroup()
    {
        var source = new PersonSource();
        var log = new List<string>();
        var (_, _, target) = CreateEditor(source, string.Empty, DefinitionOptions.Rules | DefinitionOptions.PropertyChanged, log);

        target.Text = EditedName;

        await Assert.That(string.Join(",", log)).IsEqualTo("RawProposedValue:String,ConvertedProposedValue:Object[],UpdatedValue:MultiBindingExpression,CommittedValue:MultiBindingExpression");
        await Assert.That(source.LastName).IsEqualTo(EditedLast);
    }

    /// <summary>A rule of the multi-binding that rejects the converted values keeps the sources untouched and reports the error.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RejectingMultiBindingRuleBlocksTheWrite()
    {
        var source = new PersonSource();
        var log = new List<string>();
        var (_, _, target) = CreateEditor(source, string.Empty, DefinitionOptions.Rules | DefinitionOptions.PropertyChanged | DefinitionOptions.Reject, log);

        target.Text = EditedName;
        var expression = BindingOperations.GetMultiBindingExpression(target, TextBox.TextProperty);

        await Assert.That(source.FirstName).IsEqualTo(InitialFirst);
        await Assert.That(expression!.HasError).IsTrue();
    }

    /// <summary>Builds an editor whose multi-binding names a group of its ancestor.</summary>
    /// <param name="source">The source model.</param>
    /// <param name="groupName">The group name of the multi-binding.</param>
    /// <param name="options">The optional features.</param>
    /// <param name="log">The log of the rules.</param>
    /// <returns>The group, its owner and the target.</returns>
    private static (BindingGroup Group, Grid Owner, TextBox Target) CreateEditor(PersonSource source, string groupName, DefinitionOptions options, List<string>? log = null)
    {
        var group = new BindingGroup { Name = GroupName };
        var owner = new Grid { BindingGroup = group };
        var target = new TextBox();
        _ = owner.Children.Add(target);
        _ = target.SetBinding(TextBox.TextProperty, CreateDefinition(source, groupName, options, log));
        return (group, owner, target);
    }

    /// <summary>Creates an editable aggregate over both name properties.</summary>
    /// <param name="source">The explicit source, or null to use the data context.</param>
    /// <param name="groupName">The group name.</param>
    /// <param name="options">The optional features.</param>
    /// <param name="log">The log of the rules.</param>
    /// <returns>The definition.</returns>
    private static MultiBinding CreateDefinition(PersonSource? source, string groupName, DefinitionOptions options, List<string>? log = null)
    {
        var definition = new MultiBinding
        {
            Converter = new NameConverter(),
            Mode = (options & DefinitionOptions.OneWay) != 0 ? BindingMode.OneWay : BindingMode.TwoWay,
            BindingGroupName = groupName,
            UpdateSourceTrigger = (options & DefinitionOptions.PropertyChanged) != 0 ? UpdateSourceTrigger.PropertyChanged : UpdateSourceTrigger.Default,
        };
        var first = new Binding(nameof(PersonSource.FirstName));
        var last = new Binding(nameof(PersonSource.LastName));
        if (source is not null)
        {
            first.Source = source;
            last.Source = source;
        }

        definition.Bindings.Add(first);
        definition.Bindings.Add(last);
        if ((options & DefinitionOptions.Rules) != 0)
        {
            foreach (var step in new[] { ValidationStep.RawProposedValue, ValidationStep.ConvertedProposedValue, ValidationStep.UpdatedValue, ValidationStep.CommittedValue })
            {
                definition.ValidationRules.Add(new LoggingRule(step, log!, (options & DefinitionOptions.Reject) != 0 && step == ValidationStep.ConvertedProposedValue));
            }
        }

        return definition;
    }

    /// <summary>Holds a first name and a last name that bindings write.</summary>
    private sealed class PersonSource
    {
        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = InitialFirst;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = InitialLast;
    }

    /// <summary>Joins and splits a name with a bar.</summary>
    private sealed class NameConverter : IMultiValueConverter
    {
        /// <summary>The number of parts of a name.</summary>
        private const int TwoMembers = 2;

        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) => $"{values[0]}|{values[1]}";

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            var parts = ((string)value).Split('|', TwoMembers);
            return parts.Length == TwoMembers ? [parts[0], parts[1]] : [Binding.DoNothing, Binding.DoNothing];
        }
    }

    /// <summary>Reads the proposed values of both children from the group.</summary>
    private sealed class GroupReadRule : ValidationRule
    {
        /// <summary>The source whose properties the rule reads.</summary>
        private readonly PersonSource _source;

        /// <summary>Initializes a new instance of the <see cref="GroupReadRule"/> class.</summary>
        /// <param name="step">The step that the rule runs at.</param>
        /// <param name="source">The source whose properties the rule reads.</param>
        internal GroupReadRule(ValidationStep step, PersonSource source)
            : base(step, false) => _source = source;

        /// <summary>Gets or sets the last name that the rule rejects.</summary>
        internal string? Reject { get; set; }

        /// <summary>Gets the first name that the group reported.</summary>
        internal object? First { get; private set; }

        /// <summary>Gets the last name that the group reported.</summary>
        internal object? Last { get; private set; }

        /// <inheritdoc/>
        public override ValidationResult Validate(object value, CultureInfo cultureInfo) => ValidationResult.ValidResult;

        /// <inheritdoc/>
        public override ValidationResult Validate(object value, CultureInfo cultureInfo, BindingGroup owner)
        {
            First = owner.GetValue(_source, nameof(PersonSource.FirstName));
            Last = owner.GetValue(_source, nameof(PersonSource.LastName));
            return Reject is not null && Equals(Last, Reject) ? new(false, "rejected") : ValidationResult.ValidResult;
        }
    }

    /// <summary>Records the step and the shape of the value it receives.</summary>
    private sealed class LoggingRule : ValidationRule
    {
        /// <summary>The log that receives the entries.</summary>
        private readonly List<string> _log;

        /// <summary>Whether the rule rejects the value.</summary>
        private readonly bool _reject;

        /// <summary>Initializes a new instance of the <see cref="LoggingRule"/> class.</summary>
        /// <param name="step">The step that the rule runs at.</param>
        /// <param name="log">The log that receives the entries.</param>
        /// <param name="reject">Whether the rule rejects the value.</param>
        internal LoggingRule(ValidationStep step, List<string> log, bool reject)
            : base(step, false)
        {
            _log = log;
            _reject = reject;
        }

        /// <inheritdoc/>
        public override ValidationResult Validate(object value, CultureInfo cultureInfo)
        {
            _log.Add($"{ValidationStep}:{value.GetType().Name}");
            return _reject ? new(false, "rejected") : ValidationResult.ValidResult;
        }
    }
}
