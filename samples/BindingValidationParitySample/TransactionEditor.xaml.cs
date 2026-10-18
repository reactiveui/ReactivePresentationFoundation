// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace BindingValidationParitySample;

/// <summary>Composes two editors into one staged validation and edit transaction.</summary>
public partial class TransactionEditor : UserControl
{
    /// <summary>The expected number of begun edit sessions in the full scenario.</summary>
    private const int ExpectedBeginCount = 4;

    /// <summary>The expected number of cancelled edit sessions in the full scenario.</summary>
    private const int ExpectedCancelCount = 3;

    /// <summary>The accepted price used by the rollback stage.</summary>
    private const int RollbackPrice = 12;

    /// <summary>The accepted availability used by the rollback stage.</summary>
    private const int RollbackDays = 24;

    /// <summary>The accepted price used by the commit stage.</summary>
    private const int CommittedPrice = 18;

    /// <summary>The accepted availability used by the commit stage.</summary>
    private const int CommittedDays = 30;

    /// <summary>The editable transaction model.</summary>
    private readonly OfferTermsModel _model = new();

    /// <summary>The group coordinating proposed values and edit callbacks.</summary>
    private readonly BindingGroup _group;

    /// <summary>Initializes a new instance of the <see cref="TransactionEditor"/> class.</summary>
    public TransactionEditor()
    {
        InitializeComponent();
        DataContext = _model;
        _group = new()
        {
            Name = "OfferTerms",
            NotifyOnValidationError = true,
        };
        _group.ValidationRules.Add(new OfferTermsRule { Item = _model });
        TransactionRoot.BindingGroup = _group;
        _ = PriceEditor.SetBinding(TextBox.TextProperty, CreateBinding(nameof(OfferTermsModel.Price)));
        _ = DaysEditor.SetBinding(TextBox.TextProperty, CreateBinding(nameof(OfferTermsModel.DaysAvailable)));
        RefreshReceipt("Ready for a transaction", true);
    }

    /// <summary>Runs every deterministic transaction transition and returns its visible receipt.</summary>
    /// <param name="receipt">The resulting cross-platform receipt.</param>
    /// <returns>Whether every transition matched WPF behavior.</returns>
    public bool RunFullScenario(out string receipt)
    {
        ResetScenario();

        var rawRejected = RejectRawProposal();
        var crossRejected = RejectCrossFieldProposal();
        var rolledBack = UpdateThenRollback();
        var committed = CommitAcceptedProposal();
        var lifecycle = _model.BeginEditCount == ExpectedBeginCount &&
            _model.CancelEditCount == ExpectedCancelCount && _model.EndEditCount == 1;
        var pass = rawRejected && crossRejected && rolledBack && committed && lifecycle && !_group.HasValidationError;

        receipt =
            $"raw={rawRejected} | cross-field={crossRejected} | rollback={rolledBack} | commit={committed} | " +
            $"callbacks={_model.BeginEditCount}/{_model.CancelEditCount}/{_model.EndEditCount}";
        RefreshReceipt(receipt, pass);
        return pass;
    }

    /// <inheritdoc/>
    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        Validation.AddErrorHandler(this, OnValidationError);
    }

    /// <summary>Creates one ordinary default-trigger group member.</summary>
    /// <param name="path">The model property path.</param>
    /// <returns>The binding definition.</returns>
    private static Binding CreateBinding(string path) => new(path)
    {
        Mode = BindingMode.TwoWay,
        NotifyOnValidationError = true,
    };

    /// <summary>Starts a model edit session.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="args">The routed click event.</param>
    private void OnBegin(object sender, RoutedEventArgs args)
    {
        _group.BeginEdit();
        RefreshReceipt("Edit session begun", true);
    }

    /// <summary>Validates both proposals without changing either source.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="args">The routed click event.</param>
    private void OnPreview(object sender, RoutedEventArgs args) =>
        RefreshReceipt("Previewed proposed values", _group.ValidateWithoutUpdate());

    /// <summary>Publishes both accepted proposals without ending the edit session.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="args">The routed click event.</param>
    private void OnUpdateSources(object sender, RoutedEventArgs args) =>
        RefreshReceipt("Updated both sources", _group.UpdateSources());

    /// <summary>Publishes both proposals and ends the edit session.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="args">The routed click event.</param>
    private void OnCommit(object sender, RoutedEventArgs args) =>
        RefreshReceipt("Committed edit session", _group.CommitEdit());

    /// <summary>Restores the model snapshot and refreshes both targets.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="args">The routed click event.</param>
    private void OnCancel(object sender, RoutedEventArgs args)
    {
        _group.CancelEdit();
        RefreshReceipt("Cancelled and restored edit session", true);
    }

    /// <summary>Runs the complete deterministic transaction scenario.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="args">The routed click event.</param>
    private void OnRunScenario(object sender, RoutedEventArgs args) => _ = RunFullScenario(out _);

    /// <summary>Projects bubbling group errors into durable inline feedback.</summary>
    /// <param name="sender">The routed event source.</param>
    /// <param name="args">The validation transition.</param>
    private void OnValidationError(object? sender, ValidationErrorEventArgs args)
    {
        args.Handled = true;
        RefreshValidationFeedback();
    }

    /// <summary>Restores the initial values and lifecycle counters.</summary>
    private void ResetScenario()
    {
        _group.CancelEdit();
        _model.Reset();
        PriceEditor.GetBindingExpression(TextBox.TextProperty)?.UpdateTarget();
        DaysEditor.GetBindingExpression(TextBox.TextProperty)?.UpdateTarget();
        RefreshValidationFeedback();
    }

    /// <summary>Assigns both uncommitted target strings.</summary>
    /// <param name="price">The proposed price text.</param>
    /// <param name="days">The proposed availability text.</param>
    private void SetEditors(string price, string days)
    {
        PriceEditor.SetCurrentValue(TextBox.TextProperty, price);
        DaysEditor.SetCurrentValue(TextBox.TextProperty, days);
    }

    /// <summary>Gets whether both model properties retain their deterministic starting values.</summary>
    /// <returns>Whether both starting values are present.</returns>
    private bool HasInitialValues() =>
        _model.Price == OfferTermsModel.InitialPrice && _model.DaysAvailable == OfferTermsModel.InitialDaysAvailable;

    /// <summary>Publishes one durable transaction receipt.</summary>
    /// <param name="operation">The operation summary.</param>
    /// <param name="pass">Whether its observed contract passed.</param>
    private void RefreshReceipt(string operation, bool pass)
    {
        TransactionState.Text = pass ? "PASS" : "REJECTED";
        TransactionReceipt.Text =
            $"{(pass ? "PASS" : "REJECTED")} | {operation} | model={_model.Price}/{_model.DaysAvailable} | " +
            $"edit={_model.BeginEditCount}/{_model.CancelEditCount}/{_model.EndEditCount}";
        RefreshValidationFeedback();
    }

    /// <summary>Displays the first group-level validation error.</summary>
    private void RefreshValidationFeedback()
    {
        var errors = Validation.GetErrors(TransactionRoot);
        TransactionError.Text = errors.Count == 0
            ? string.Empty
            : errors[0].ErrorContent?.ToString() ?? string.Empty;
    }

    /// <summary>Exercises target conversion failure without changing either source.</summary>
    /// <returns>Whether conversion was rejected and both sources were preserved.</returns>
    private bool RejectRawProposal()
    {
        _group.BeginEdit();
        SetEditors("not-a-number", "20");
        var rejected = !_group.ValidateWithoutUpdate() && HasInitialValues();
        _group.CancelEdit();
        return rejected;
    }

    /// <summary>Exercises a converted cross-field rule without changing either source.</summary>
    /// <returns>Whether group validation rejected both proposals.</returns>
    private bool RejectCrossFieldProposal()
    {
        _group.BeginEdit();
        SetEditors("150", "3");
        var rejected = !_group.ValidateWithoutUpdate() && HasInitialValues();
        _group.CancelEdit();
        return rejected;
    }

    /// <summary>Publishes valid values and restores them through IEditableObject.</summary>
    /// <returns>Whether publication and rollback both succeeded.</returns>
    private bool UpdateThenRollback()
    {
        _group.BeginEdit();
        SetEditors(RollbackPrice.ToString(CultureInfo.InvariantCulture), RollbackDays.ToString(CultureInfo.InvariantCulture));
        var updated = _group.UpdateSources() && _model.Price == RollbackPrice && _model.DaysAvailable == RollbackDays;
        _group.CancelEdit();
        return updated && HasInitialValues();
    }

    /// <summary>Publishes valid values and completes the IEditableObject transaction.</summary>
    /// <returns>Whether source publication and commit both succeeded.</returns>
    private bool CommitAcceptedProposal()
    {
        _group.BeginEdit();
        SetEditors(CommittedPrice.ToString(CultureInfo.InvariantCulture), CommittedDays.ToString(CultureInfo.InvariantCulture));
        return _group.CommitEdit() && _model.Price == CommittedPrice && _model.DaysAvailable == CommittedDays;
    }
}
