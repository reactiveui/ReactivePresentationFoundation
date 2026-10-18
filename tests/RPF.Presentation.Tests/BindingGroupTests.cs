// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Verifies WPF-compatible grouped validation and editable transactions.</summary>
public sealed class BindingGroupTests
{
    /// <summary>The initial model price.</summary>
    private const int InitialPrice = 10;

    /// <summary>The initial model availability.</summary>
    private const int InitialDays = 20;

    /// <summary>The price that activates the group relationship rule.</summary>
    private const int ExpensivePrice = 150;

    /// <summary>The invalid availability for an expensive offer.</summary>
    private const int InvalidDays = 3;

    /// <summary>The accepted rollback price.</summary>
    private const int RollbackPrice = 12;

    /// <summary>The accepted rollback availability.</summary>
    private const int RollbackDays = 24;

    /// <summary>The accepted committed price.</summary>
    private const int CommittedPrice = 18;

    /// <summary>The accepted committed availability.</summary>
    private const int CommittedDays = 30;

    /// <summary>The number of bindings in the transaction.</summary>
    private const int ExpectedMemberCount = 2;

    /// <summary>The number of edit sessions in the rollback-and-commit test.</summary>
    private const int ExpectedEditSessionCount = 2;

    /// <summary>Verifies public defaults and the inherited owner surface.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ContractsMatchWpfDefaults()
    {
        var binding = new Binding();
        var group = new BindingGroup();
        var owner = new Grid();

        await Assert.That(binding.BindingGroupName).IsEqualTo(string.Empty);
        await Assert.That(group.Name).IsNull();
        await Assert.That(group.NotifyOnValidationError).IsFalse();
        await Assert.That(group.SharesProposedValues).IsFalse();
        await Assert.That(group.ValidatesOnNotifyDataError).IsTrue();
        await Assert.That(group.BindingExpressions).IsEmpty();
        await Assert.That(group.ValidationRules).IsEmpty();
        await Assert.That(group.ValidationErrors).IsNull();
        await Assert.That(group.HasValidationError).IsFalse();
        await Assert.That(group.IsDirty).IsFalse();
        await Assert.That(group.Owner).IsNull();

        owner.BindingGroup = group;

        await Assert.That(group.Owner).IsSameReferenceAs(owner);
        await Assert.That(owner.GetValue(FrameworkElement.BindingGroupProperty)).IsSameReferenceAs(group);

        owner.BindingGroup = null;

        await Assert.That(owner.BindingGroup).IsNull();
        await Assert.That(group.Owner).IsNull();
    }

    /// <summary>Verifies inherited membership and guarded public collection edits.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ExpressionsJoinInheritedGroupAndCollectionStaysSynchronized()
    {
        var model = new EditableTerms();
        var group = new BindingGroup { Name = "NamedGroup" };
        var (owner, price, days) = CreateEditors(model, group);
        var priceExpression = Attach(price, nameof(EditableTerms.Price));
        var daysExpression = Attach(days, nameof(EditableTerms.DaysAvailable));

        await Assert.That(owner.BindingGroup).IsSameReferenceAs(group);
        await Assert.That(priceExpression.BindingGroup).IsSameReferenceAs(group);
        await Assert.That(daysExpression.BindingGroup).IsSameReferenceAs(group);
        await Assert.That(group.BindingExpressions.Count).IsEqualTo(ExpectedMemberCount);
        await Assert.That(group.Items.Count).IsEqualTo(1);
        await Assert.That(group.Items[0]).IsSameReferenceAs(model);
        await Assert.That(group.CanRestoreValues).IsTrue();

        _ = group.BindingExpressions.Remove(priceExpression);

        await Assert.That(priceExpression.BindingGroup).IsNull();
        await Assert.That(group.BindingExpressions).HasSingleItem();

        group.BindingExpressions.Insert(0, priceExpression);

        await Assert.That(priceExpression.BindingGroup).IsSameReferenceAs(group);
        await Assert.That(group.BindingExpressions[0]).IsSameReferenceAs(priceExpression);
        await Assert.That(() => group.BindingExpressions.Add(priceExpression)).Throws<ArgumentException>();
        await Assert.That(() => group.BindingExpressions.Add(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies a named binding can select an outer group through a differently named inner group.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task NamedBindingFindsOuterGroupThroughInnerGroup()
    {
        var model = new EditableTerms();
        var outerGroup = new BindingGroup { Name = "Outer" };
        var innerGroup = new BindingGroup { Name = "Inner" };
        var outer = new Grid { DataContext = model, BindingGroup = outerGroup };
        var inner = new Grid { BindingGroup = innerGroup };
        var editor = new TextBox();
        _ = outer.Children.Add(inner);
        _ = inner.Children.Add(editor);
        var expression = editor.SetBinding(
            TextBox.TextProperty,
            new Binding(nameof(EditableTerms.Price))
            {
                Mode = BindingMode.TwoWay,
                BindingGroupName = "Outer",
            });

        await Assert.That(expression.BindingGroup).IsSameReferenceAs(outerGroup);
        await Assert.That(outerGroup.BindingExpressions).HasSingleItem();
        await Assert.That(innerGroup.BindingExpressions).IsEmpty();
    }

    /// <summary>Verifies raw conversion and converted group rules stop all source setters.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PrewriteStagesRejectAllSourcesAsOneUnit()
    {
        var model = new EditableTerms();
        var rule = new OfferRelationshipRule(model);
        var group = new BindingGroup { NotifyOnValidationError = true };
        group.ValidationRules.Add(rule);
        var (owner, price, days) = CreateEditors(model, group);
        _ = Attach(price, nameof(EditableTerms.Price));
        _ = Attach(days, nameof(EditableTerms.DaysAvailable));

        SetText(price, "not-a-number");
        SetText(days, InitialDays.ToString(CultureInfo.InvariantCulture));
        var rawPrice = group.GetValue(model, nameof(EditableTerms.Price));
        var missingFound = group.TryGetValue(model, nameof(EditableTerms.Unused), out var missingValue);
        var rawAccepted = group.ValidateWithoutUpdate();

        await Assert.That(rawPrice).IsEqualTo("not-a-number");
        await Assert.That(missingFound).IsFalse();
        await Assert.That(missingValue).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(() => group.GetValue(model, nameof(EditableTerms.Unused))).Throws<ValueUnavailableException>();
        await Assert.That(rawAccepted).IsFalse();
        await Assert.That(model.Price).IsEqualTo(InitialPrice);
        await Assert.That(model.DaysAvailable).IsEqualTo(InitialDays);

        group.CancelEdit();
        SetText(price, ExpensivePrice.ToString(CultureInfo.InvariantCulture));
        SetText(days, InvalidDays.ToString(CultureInfo.InvariantCulture));
        var convertedAccepted = group.ValidateWithoutUpdate();

        await Assert.That(convertedAccepted).IsFalse();
        await Assert.That(rule.SeenPrice).IsEqualTo(ExpensivePrice);
        await Assert.That(rule.SeenDays).IsEqualTo(InvalidDays);
        await Assert.That(model.Price).IsEqualTo(InitialPrice);
        await Assert.That(model.DaysAvailable).IsEqualTo(InitialDays);
        await Assert.That(group.HasValidationError).IsTrue();
        await Assert.That(Validation.GetHasError(owner)).IsTrue();
        await Assert.That(Validation.GetErrors(owner)).HasSingleItem();
        await Assert.That(Validation.GetErrors(owner)[0].BindingInError).IsSameReferenceAs(group);
    }

    /// <summary>Verifies source publication can be rolled back and a later edit can commit.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task EditableTransactionUpdatesRollsBackAndCommits()
    {
        var model = new EditableTerms();
        var group = new BindingGroup();
        var (_, price, days) = CreateEditors(model, group);
        _ = Attach(price, nameof(EditableTerms.Price));
        _ = Attach(days, nameof(EditableTerms.DaysAvailable));

        group.BeginEdit();
        SetText(price, RollbackPrice.ToString(CultureInfo.InvariantCulture));
        SetText(days, RollbackDays.ToString(CultureInfo.InvariantCulture));
        var updated = group.UpdateSources();

        await Assert.That(updated).IsTrue();
        await Assert.That(model.Price).IsEqualTo(RollbackPrice);
        await Assert.That(model.DaysAvailable).IsEqualTo(RollbackDays);

        group.CancelEdit();

        await Assert.That(model.Price).IsEqualTo(InitialPrice);
        await Assert.That(model.DaysAvailable).IsEqualTo(InitialDays);
        await Assert.That(price.Text).IsEqualTo(InitialPrice.ToString(CultureInfo.InvariantCulture));
        await Assert.That(days.Text).IsEqualTo(InitialDays.ToString(CultureInfo.InvariantCulture));

        group.BeginEdit();
        SetText(price, CommittedPrice.ToString(CultureInfo.InvariantCulture));
        SetText(days, CommittedDays.ToString(CultureInfo.InvariantCulture));
        var committed = group.CommitEdit();

        await Assert.That(committed).IsTrue();
        await Assert.That(model.Price).IsEqualTo(CommittedPrice);
        await Assert.That(model.DaysAvailable).IsEqualTo(CommittedDays);
        await Assert.That(model.BeginEditCount).IsEqualTo(ExpectedEditSessionCount);
        await Assert.That(model.CancelEditCount).IsEqualTo(1);
        await Assert.That(model.EndEditCount).IsEqualTo(1);
        await Assert.That(group.IsDirty).IsFalse();
        await Assert.That(group.HasValidationError).IsFalse();
    }

    /// <summary>Verifies a grouped default TextBox trigger defers its focus-loss write.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task DefaultTriggerDefersFocusLossUntilGroupUpdate()
    {
        var model = new EditableTerms();
        var group = new BindingGroup();
        var (_, price, days) = CreateEditors(model, group);
        _ = Attach(price, nameof(EditableTerms.Price));
        _ = Attach(days, nameof(EditableTerms.DaysAvailable));

        var priceFocused = price.Focus();
        SetText(price, RollbackPrice.ToString(CultureInfo.InvariantCulture));
        var focusMoved = days.Focus();
        var priceAfterFocusLoss = model.Price;
        var updated = group.UpdateSources();
        _ = System.Windows.Input.Keyboard.Focus(null);

        await Assert.That(priceFocused).IsTrue();
        await Assert.That(focusMoved).IsTrue();
        await Assert.That(priceAfterFocusLoss).IsEqualTo(InitialPrice);
        await Assert.That(updated).IsTrue();
        await Assert.That(model.Price).IsEqualTo(RollbackPrice);
    }

    /// <summary>Verifies explicit automatic triggers keep their ordinary behavior inside a group.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ExplicitAutomaticTriggersBypassGroupDeferral()
    {
        var model = new EditableTerms();
        var group = new BindingGroup();
        var (_, price, days) = CreateEditors(model, group);
        _ = Attach(price, nameof(EditableTerms.Price), UpdateSourceTrigger.PropertyChanged);
        _ = Attach(days, nameof(EditableTerms.DaysAvailable), UpdateSourceTrigger.LostFocus);

        var priceFocused = price.Focus();
        SetText(price, CommittedPrice.ToString(CultureInfo.InvariantCulture));
        var priceAfterChange = model.Price;
        var daysFocused = days.Focus();
        SetText(days, CommittedDays.ToString(CultureInfo.InvariantCulture));
        var priceRefocused = price.Focus();
        var daysAfterFocusLoss = model.DaysAvailable;
        _ = System.Windows.Input.Keyboard.Focus(null);

        await Assert.That(priceFocused).IsTrue();
        await Assert.That(daysFocused).IsTrue();
        await Assert.That(priceRefocused).IsTrue();
        await Assert.That(priceAfterChange).IsEqualTo(CommittedPrice);
        await Assert.That(daysAfterFocusLoss).IsEqualTo(CommittedDays);
    }

    /// <summary>Creates an owner and two text editors before binding attachment.</summary>
    /// <param name="model">The shared editable model.</param>
    /// <param name="group">The inherited binding group.</param>
    /// <returns>The owner and both descendant editors.</returns>
    private static (Grid Owner, TextBox Price, TextBox Days) CreateEditors(EditableTerms model, BindingGroup group)
    {
        var owner = new Grid { DataContext = model, BindingGroup = group };
        var price = new TextBox();
        var days = new TextBox();
        _ = owner.Children.Add(price);
        _ = owner.Children.Add(days);
        return (owner, price, days);
    }

    /// <summary>Attaches one ordinary default-trigger group member.</summary>
    /// <param name="target">The target text editor.</param>
    /// <param name="path">The model property path.</param>
    /// <param name="trigger">The requested source-update trigger.</param>
    /// <returns>The attached binding expression.</returns>
    private static BindingExpressionBase Attach(
        TextBox target,
        string path,
        UpdateSourceTrigger trigger = UpdateSourceTrigger.Default) => target.SetBinding(
        TextBox.TextProperty,
        new Binding(path)
        {
            Mode = BindingMode.TwoWay,
            NotifyOnValidationError = true,
            UpdateSourceTrigger = trigger,
        });

    /// <summary>Changes one bound target without replacing its expression.</summary>
    /// <param name="target">The target editor.</param>
    /// <param name="value">The proposed text.</param>
    private static void SetText(TextBox target, string value) => target.SetCurrentValue(TextBox.TextProperty, value);

    /// <summary>Implements an editable two-property model with deterministic callbacks.</summary>
    private sealed class EditableTerms : IEditableObject
    {
        /// <summary>The captured price.</summary>
        private int _snapshotPrice;

        /// <summary>The captured availability.</summary>
        private int _snapshotDays;

        /// <summary>Whether the model currently owns a snapshot.</summary>
        private bool _editing;

        /// <summary>Gets or sets the price.</summary>
        public int Price { get; set; } = InitialPrice;

        /// <summary>Gets or sets the availability.</summary>
        public int DaysAvailable { get; set; } = InitialDays;

        /// <summary>Gets or sets an unbound value used to verify unavailable proposals.</summary>
        public int Unused { get; set; }

        /// <summary>Gets the number of begun edit sessions.</summary>
        public int BeginEditCount { get; private set; }

        /// <summary>Gets the number of cancelled edit sessions.</summary>
        public int CancelEditCount { get; private set; }

        /// <summary>Gets the number of completed edit sessions.</summary>
        public int EndEditCount { get; private set; }

        /// <inheritdoc/>
        public void BeginEdit()
        {
            if (_editing)
            {
                return;
            }

            _snapshotPrice = Price;
            _snapshotDays = DaysAvailable;
            _editing = true;
            BeginEditCount++;
        }

        /// <inheritdoc/>
        public void CancelEdit()
        {
            if (!_editing)
            {
                return;
            }

            _editing = false;
            Price = _snapshotPrice;
            DaysAvailable = _snapshotDays;
            CancelEditCount++;
        }

        /// <inheritdoc/>
        public void EndEdit()
        {
            if (!_editing)
            {
                return;
            }

            _editing = false;
            EndEditCount++;
        }
    }

    /// <summary>Validates the relationship between two converted proposed values.</summary>
    /// <param name="item">The source item whose proposals are required.</param>
    private sealed class OfferRelationshipRule(EditableTerms item) : ValidationRule(ValidationStep.ConvertedProposedValue, false)
    {
        /// <summary>Gets the price observed through proposed-value lookup.</summary>
        internal int SeenPrice { get; private set; }

        /// <summary>Gets the availability observed through proposed-value lookup.</summary>
        internal int SeenDays { get; private set; }

        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo) => ValidationResult.ValidResult;

        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo, BindingGroup owner)
        {
            if (!owner.TryGetValue(item, nameof(EditableTerms.Price), out var priceValue) ||
                !owner.TryGetValue(item, nameof(EditableTerms.DaysAvailable), out var daysValue) ||
                priceValue is not int price || daysValue is not int days)
            {
                return new(false, "Both proposed values are required.");
            }

            SeenPrice = price;
            SeenDays = days;
            return price == ExpensivePrice && days == InvalidDays
                ? new(false, "Expensive offers require a longer availability.")
                : ValidationResult.ValidResult;
        }
    }
}
