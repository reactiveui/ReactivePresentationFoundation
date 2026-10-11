// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Verifies exception errors of bindings in a binding group and one-way bindings that adopt shared proposed values.</summary>
public sealed class BindingGroupProposalDependentTests
{
    /// <summary>The price the model starts with.</summary>
    private const int InitialPrice = 10;

    /// <summary>The price text a user types.</summary>
    private const string EditedPrice = "42";

    /// <summary>The note text whose setter throws.</summary>
    private const string FailingNote = "bad";

    /// <summary>The filter content that replaces the exception message.</summary>
    private const string FilteredContent = "filtered";

    /// <summary>Covers BindingExpression.UpdateSource: a setter failure inside a binding group is a validation error even without ValidatesOnExceptions.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SetterFailureInAGroupIsAnError()
    {
        var model = new Terms();
        var (group, _, editor) = CreateNoteEditor(model, null);

        editor.Text = FailingNote;
        var committed = group.CommitEdit();

        await Assert.That(committed).IsFalse();
        await Assert.That(Validation.GetHasError(editor)).IsTrue();
        await Assert.That(Validation.GetErrors(editor)[0].RuleInError).IsTypeOf<ExceptionValidationRule>();
        await Assert.That(Validation.GetErrors(editor)[0].Exception).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Covers BindingExpression.UpdateSource: outside of a group the same failure stays silent without ValidatesOnExceptions.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SetterFailureWithoutAGroupIsNotAnError()
    {
        var model = new Terms();
        var editor = new TextBox { DataContext = model };
        var expression = editor.SetBinding(
            TextBox.TextProperty,
            new Binding(nameof(Terms.Note)) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });

        editor.Text = FailingNote;

        await Assert.That(expression.HasError).IsFalse();
        await Assert.That(Validation.GetHasError(editor)).IsFalse();
    }

    /// <summary>Covers BindingExpression.ProcessException: the exception filter is consulted first, in a group too.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GroupSetterFailureConsultsTheFilterFirst()
    {
        var model = new Terms();
        var (group, _, editor) = CreateNoteEditor(model, static (_, _) => FilteredContent);

        editor.Text = FailingNote;
        _ = group.CommitEdit();

        await Assert.That(Validation.GetErrors(editor)[0].ErrorContent).IsEqualTo(FilteredContent);
    }

    /// <summary>Covers BindingExpression.ProcessException: a filter that returns null suppresses the error in a group.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GroupSetterFailureCanBeSuppressedByTheFilter()
    {
        var model = new Terms();
        var (group, _, editor) = CreateNoteEditor(model, static (_, _) => null);

        editor.Text = FailingNote;
        var committed = group.CommitEdit();

        await Assert.That(committed).IsFalse();
        await Assert.That(Validation.GetHasError(editor)).IsFalse();
    }

    /// <summary>Covers BindingExpression.GetInitialValue: a one-way binding created after a failed commit shows the proposed value.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OneWayBindingAdoptsTheSharedProposal()
    {
        var model = new Terms();
        var (group, owner, _) = CreatePriceEditor(model);
        var kept = group.TryGetValue(model, nameof(Terms.Price), out var keptValue);

        var display = CreateDisplay(owner);
        var inherited = display.BindingGroup;

        await Assert.That(kept).IsTrue();
        await Assert.That(keptValue).IsEqualTo(EditedPrice);
        await Assert.That(inherited).IsSameReferenceAs(group);
        await Assert.That(group.IsDirty).IsTrue();
        await Assert.That(display.Text).IsEqualTo(EditedPrice);
    }

    /// <summary>Covers BindingGroup.CancelEdit and ProposedValueTable.UpdateDependents: the one-way dependent shows the source value again.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CancelEditRefreshesTheOneWayDependent()
    {
        var model = new Terms();
        var (group, owner, _) = CreatePriceEditor(model);
        var display = CreateDisplay(owner);

        group.CancelEdit();

        await Assert.That(display.Text).IsEqualTo(InitialPrice.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Covers BindingGroup.ResetProposedValuesAfterUpdate: a successful commit refreshes the dependent from the source.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SuccessfulCommitRefreshesTheOneWayDependent()
    {
        var model = new Terms { Normalize = true };
        var (group, owner, _) = CreatePriceEditor(model);
        var display = CreateDisplay(owner);
        ((RejectingRule)group.ValidationRules[0]).Reject = false;

        var committed = group.CommitEdit();

        await Assert.That(committed).IsTrue();
        await Assert.That(model.Price).IsEqualTo(int.Parse(EditedPrice, CultureInfo.InvariantCulture) + 1);
        await Assert.That(display.Text).IsEqualTo(model.Price.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Creates an editor of the note that sits in a group.</summary>
    /// <param name="model">The model.</param>
    /// <param name="filter">The exception filter of the binding, or null.</param>
    /// <returns>The group, its owner and the editor.</returns>
    private static (BindingGroup Group, Grid Owner, TextBox Editor) CreateNoteEditor(Terms model, UpdateSourceExceptionFilterCallback? filter)
    {
        var group = new BindingGroup();
        var owner = new Grid { DataContext = model, BindingGroup = group };
        var editor = new TextBox();
        _ = owner.Children.Add(editor);
        _ = editor.SetBinding(
            TextBox.TextProperty,
            new Binding(nameof(Terms.Note)) { Mode = BindingMode.TwoWay, UpdateSourceExceptionFilter = filter });
        return (group, owner, editor);
    }

    /// <summary>Edits the price in a sharing group whose rule rejects the commit, so that the proposal is retained.</summary>
    /// <param name="model">The model.</param>
    /// <returns>The group, its owner and the editor.</returns>
    private static (BindingGroup Group, Grid Owner, TextBox Editor) CreatePriceEditor(Terms model)
    {
        var group = new BindingGroup { SharesProposedValues = true };
        group.ValidationRules.Add(new RejectingRule { Reject = true });
        var owner = new Grid { DataContext = model, BindingGroup = group };
        var editor = new TextBox();
        _ = owner.Children.Add(editor);
        _ = editor.SetBinding(TextBox.TextProperty, new Binding(nameof(Terms.Price)) { Mode = BindingMode.TwoWay });
        editor.Text = EditedPrice;
        _ = group.CommitEdit();
        return (group, owner, editor);
    }

    /// <summary>Creates a one-way display of the price in the owner.</summary>
    /// <param name="owner">The owner of the group.</param>
    /// <returns>The display.</returns>
    private static TextBlock CreateDisplay(Grid owner)
    {
        var display = new TextBlock();
        _ = owner.Children.Add(display);
        _ = display.SetBinding(TextBlock.TextProperty, new Binding(nameof(Terms.Price)));
        return display;
    }

    /// <summary>An editable model with a price and a note.</summary>
    private sealed class Terms : IEditableObject
    {
        /// <summary>Stores the price before an edit began.</summary>
        private int? _savedPrice;

        /// <summary>Gets or sets whether the price setter adds one.</summary>
        public bool Normalize { get; set; }

        /// <summary>Gets or sets the price.</summary>
        public int Price
        {
            get;
            set => field = Normalize ? value + 1 : value;
        } = InitialPrice;

        /// <summary>Gets or sets the note; one value is rejected.</summary>
        public string Note
        {
            get;
            set
            {
                if (value == FailingNote)
                {
                    throw new InvalidOperationException("The note is not accepted.");
                }

                field = value;
            }
        } = string.Empty;

        /// <inheritdoc/>
        public void BeginEdit() => _savedPrice = Price;

        /// <inheritdoc/>
        public void CancelEdit() => Price = _savedPrice ?? Price;

        /// <inheritdoc/>
        public void EndEdit()
        {
        }
    }

    /// <summary>Rejects the converted values of a group while its switch is on.</summary>
    private sealed class RejectingRule : ValidationRule
    {
        /// <summary>Initializes a new instance of the <see cref="RejectingRule"/> class.</summary>
        internal RejectingRule()
            : base(ValidationStep.ConvertedProposedValue, false)
        {
        }

        /// <summary>Gets or sets whether the rule rejects.</summary>
        internal bool Reject { get; set; }

        /// <inheritdoc/>
        public override ValidationResult Validate(object value, CultureInfo cultureInfo) => ValidationResult.ValidResult;

        /// <inheritdoc/>
        public override ValidationResult Validate(object value, CultureInfo cultureInfo, BindingGroup owner) =>
            Reject ? new(false, "rejected") : ValidationResult.ValidResult;
    }
}
