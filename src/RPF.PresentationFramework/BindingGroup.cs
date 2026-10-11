// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Controls;

namespace System.Windows.Data;

/// <summary>Coordinates validation and transactional updates for a set of binding expressions.</summary>
public partial class BindingGroup : DependencyObject
{
    /// <summary>Stores the ordered group validation rules.</summary>
    private readonly Collection<ValidationRule> _validationRules;

    /// <summary>Stores errors published directly by this group.</summary>
    private readonly List<ValidationError> _groupErrors = [];

    /// <summary>Owns weak entity-error subscriptions for the lifetime of this group.</summary>
    private readonly NotifyDataErrorCleanup _notifyDataErrorCleanup = new();

    /// <summary>Stores entity-level errors by their notification source.</summary>
    private readonly Dictionary<INotifyDataErrorInfo, NotifyDataErrorState> _notifyErrors = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Retains proposals when sharing is enabled.</summary>
    private readonly List<ProposedValue> _sharedProposedValues = [];

    /// <summary>Stores the lazily created public expression collection.</summary>
    private BindingExpressionCollection? _bindingExpressions;

    /// <summary>References the framework element that locally owns this group.</summary>
    private WeakReference<DependencyObject>? _owner;

    /// <summary>Stores proposals participating in the current validation pass.</summary>
    private List<ProposedValue> _proposedValues = [];

    /// <summary>Stores the validation stage exposed to proposal lookups.</summary>
    private ValidationStep? _validationStep;

    /// <summary>Tracks whether this group owns an open item edit transaction.</summary>
    private bool _isEditing;

    /// <summary>Stores whether proposals survive member removal.</summary>
    private bool _sharesProposedValues;

    /// <summary>Stores whether entity-level notification errors are observed.</summary>
    private bool _validatesOnNotifyDataError = true;

    /// <summary>Coalesces foreign-thread notification refreshes.</summary>
    private int _notifyRefreshPending;

    /// <summary>Initializes a new instance of the <see cref="BindingGroup"/> class.</summary>
    public BindingGroup() => _validationRules = new NonNullValidationRuleCollection();

    /// <summary>Initializes a new instance of the <see cref="BindingGroup"/> class for a container: it shares the rules of the master group and copies its settings.</summary>
    /// <param name="master">The <see cref="ItemsControl.ItemBindingGroup"/> of the items control.</param>
    internal BindingGroup(BindingGroup master)
    {
        IsContainerCopy = true;
        _validationRules = master._validationRules;
        Name = master.Name;
        NotifyOnValidationError = master.NotifyOnValidationError;
        _sharesProposedValues = master._sharesProposedValues;
        _validatesOnNotifyDataError = master._validatesOnNotifyDataError;
    }

    /// <summary>Gets the expressions currently coordinated by this group.</summary>
    public Collection<BindingExpressionBase> BindingExpressions => Expressions;

    /// <summary>Gets the ordered cross-binding validation rules.</summary>
    public Collection<ValidationRule> ValidationRules => _validationRules;

    /// <summary>Gets or sets the name used by bindings that explicitly select this group.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets whether group validation changes raise the bubbling validation event.</summary>
    public bool NotifyOnValidationError { get; set; }

    /// <summary>Gets the dependency object that locally owns this group.</summary>
    public DependencyObject? Owner => _owner is not null && _owner.TryGetTarget(out var owner) ? owner : null;

    /// <summary>Gets or sets whether detached members retain their latest proposed values.</summary>
    public bool SharesProposedValues
    {
        get => _sharesProposedValues;
        set => SetSharesProposedValues(value);
    }

    /// <summary>Gets or sets whether entity-level <see cref="INotifyDataErrorInfo"/> errors are observed.</summary>
    public bool ValidatesOnNotifyDataError
    {
        get => _validatesOnNotifyDataError;
        set
        {
            VerifyAccess();
            if (_validatesOnNotifyDataError == value)
            {
                return;
            }

            _validatesOnNotifyDataError = value;
            ReconcileNotifyDataErrorSubscriptions();
        }
    }

    /// <summary>Gets whether every current source item can restore an edit transaction.</summary>
    public bool CanRestoreValues => CanRestoreCurrentItems();

    /// <summary>Gets whether any member or the group itself contains an uncommitted proposal.</summary>
    public bool IsDirty => GetIsDirty();

    /// <summary>Gets a snapshot of the distinct source items represented by the group.</summary>
    public IList Items
    {
        get
        {
            VerifyAccess();
            var items = GetItems();
            ReconcileNotifyDataErrorSubscriptions(items);
            return ArrayList.ReadOnly(new(items));
        }
    }

    /// <summary>Gets whether the group or one of its member expressions has a validation error.</summary>
    public bool HasValidationError => ValidationErrors is not null;

    /// <summary>Gets a snapshot of validation errors belonging to this group, or null when valid.</summary>
    public ReadOnlyCollection<ValidationError>? ValidationErrors => CreateValidationErrors();

    /// <summary>Gets a value indicating whether an items control created the group as the copy of its item binding group for a container.</summary>
    internal bool IsContainerCopy { get; }

    /// <summary>Gets the lazily created expression collection.</summary>
    private BindingExpressionCollection Expressions => _bindingExpressions ??= new(this);

    /// <summary>Begins an edit transaction on every editable source item.</summary>
    public void BeginEdit()
    {
        VerifyAccess();
        if (_isEditing)
        {
            return;
        }

        var items = GetItems();
        for (var index = items.Count - 1; index >= 0; index--)
        {
            (items[index] as IEditableObject)?.BeginEdit();
        }

        _isEditing = true;
    }

    /// <summary>Cancels the current edit transaction and restores every member target.</summary>
    public void CancelEdit()
    {
        VerifyAccess();
        ClearGroupErrors();
        var items = GetItems();
        for (var index = items.Count - 1; index >= 0; index--)
        {
            (items[index] as IEditableObject)?.CancelEdit();
        }

        var expressions = new BindingExpressionBase[Expressions.Count];
        Expressions.CopyTo(expressions, 0);
        for (var index = expressions.Length - 1; index >= 0; index--)
        {
            if (!expressions[index].IsDetached)
            {
                expressions[index].UpdateTarget();
            }
        }

        _proposedValues.Clear();
        var dependents = TakeSharedProposalDependents();
        _isEditing = false;
        RefreshDependents(dependents);
    }

    /// <summary>Validates and writes all proposals, then commits each editable source item.</summary>
    /// <returns>Whether every validation stage and item commit succeeded.</returns>
    public bool CommitEdit()
    {
        VerifyAccess();
        var result = UpdateAndValidate(ValidationStep.CommittedValue);
        _isEditing = _isEditing && !result;
        return result;
    }

    /// <summary>Validates raw and converted proposals without writing any source.</summary>
    /// <returns>Whether every pre-write validation stage succeeded.</returns>
    public bool ValidateWithoutUpdate()
    {
        VerifyAccess();
        return UpdateAndValidate(ValidationStep.ConvertedProposedValue);
    }

    /// <summary>Validates and writes every current proposal without committing item transactions.</summary>
    /// <returns>Whether every stage through updated-value validation succeeded.</returns>
    public bool UpdateSources()
    {
        VerifyAccess();
        return UpdateAndValidate(ValidationStep.UpdatedValue);
    }

    /// <summary>Gets the proposal associated with a source item and property.</summary>
    /// <param name="item">The source item.</param>
    /// <param name="propertyName">The source property name.</param>
    /// <returns>The value appropriate to the current validation stage.</returns>
    /// <exception cref="ValueUnavailableException">No available proposal matches the requested source property.</exception>
    public object? GetValue(object item, string propertyName)
    {
        if (TryGetValue(item, propertyName, out var value))
        {
            return value;
        }

        throw new ValueUnavailableException($"A proposed value for '{propertyName}' is not available in this binding group.");
    }

    /// <summary>Tries to get the proposal associated with a source item and property.</summary>
    /// <param name="item">The source item.</param>
    /// <param name="propertyName">The source property name.</param>
    /// <param name="value">The matching proposal, or <see cref="DependencyProperty.UnsetValue"/>.</param>
    /// <returns>Whether an available proposal was found.</returns>
    public bool TryGetValue(object item, string propertyName, out object? value)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(propertyName);
        VerifyAccess();
        var proposals = _proposedValues.Count == 0 ? CreateProposalSnapshot(validateRaw: false) : _proposedValues;
        var proposal = FindProposal(proposals, item, propertyName) ?? FindProposal(_sharedProposedValues, item, propertyName);
        if (proposal is null)
        {
            value = DependencyProperty.UnsetValue;
            return false;
        }

        value = _validationStep is ValidationStep.ConvertedProposedValue or ValidationStep.UpdatedValue or ValidationStep.CommittedValue
            ? proposal.ConvertedValue
            : proposal.RawValue;
        if (!ReferenceEquals(value, Binding.DoNothing) && !ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            return true;
        }

        value = DependencyProperty.UnsetValue;
        return false;
    }

    /// <summary>Claims a local framework-element owner.</summary>
    /// <param name="owner">The owning element.</param>
    internal void AttachOwner(FrameworkElement owner)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(owner);
        if (Owner is { } current && !ReferenceEquals(current, owner))
        {
            throw new InvalidOperationException("A BindingGroup cannot be locally owned by more than one element.");
        }

        _owner = new(owner);
        RehomeErrors(null, owner);
        ReconcileNotifyDataErrorSubscriptions();
    }

    /// <summary>Releases an element only when it is this group's current owner.</summary>
    /// <param name="owner">The departing element.</param>
    internal void DetachOwner(FrameworkElement owner)
    {
        VerifyAccess();
        if (!ReferenceEquals(Owner, owner))
        {
            return;
        }

        RehomeErrors(owner, null);
        _owner = null;
        ReconcileNotifyDataErrorSubscriptions([]);
    }

    /// <summary>Adds a member after its expression-side group link has changed.</summary>
    /// <param name="expression">The expression joining this group.</param>
    /// <param name="index">The requested collection index, if explicit.</param>
    internal void AddMember(BindingExpressionBase expression, int? index = null)
    {
        VerifyAccess();
        if (!Expressions.Contains(expression))
        {
            Expressions.InsertOwned(index ?? Expressions.Count, expression);
        }

        RemoveSharedProposal(expression);
        ReconcileNotifyDataErrorSubscriptions();
    }

    /// <summary>Removes a member after its expression-side group link has changed.</summary>
    /// <param name="expression">The expression leaving this group.</param>
    internal void RemoveMember(BindingExpressionBase expression)
    {
        VerifyAccess();
        if (GetSourceBinding(expression) is { } binding)
        {
            PreserveSharedProposal(binding);
        }
        else if (expression is MultiBindingExpression multi)
        {
            PreserveSharedProposals(multi);
        }

        Expressions.RemoveOwned(expression);
        ReconcileNotifyDataErrorSubscriptions();
    }

    /// <summary>Preserves a dirty member before its source context or membership changes.</summary>
    /// <param name="binding">The current source-writing binding.</param>
    internal void PreserveSharedProposal(BindingExpression binding)
    {
        var item = binding.SourceItem;
        var property = binding.SourcePropertyName;
        if (!_sharesProposedValues || !binding.CanUpdateSource || !binding.IsDirty || item is null || string.IsNullOrEmpty(property) ||
            !binding.TryGetGroupRawValue(out var rawValue) || !binding.TryGetGroupConvertedValue(rawValue, out var convertedValue) ||
            !ReferenceEquals(item, binding.SourceItem) || !string.Equals(property, binding.SourcePropertyName, StringComparison.Ordinal))
        {
            return;
        }

        StoreSharedProposal(new(binding, rawValue, convertedValue));
    }

    /// <summary>Preserves the proposals of a dirty multi-binding before it leaves the group.</summary>
    /// <param name="multi">The departing member.</param>
    internal void PreserveSharedProposals(MultiBindingExpression multi)
    {
        if (!_sharesProposedValues || !multi.IsDirty)
        {
            return;
        }

        var proposals = new List<ProposedValue>();
        if (!AddMultiProposals(multi, proposals, validateRaw: true) || !multi.TryConvertGroupProposals())
        {
            return;
        }

        foreach (var proposal in proposals)
        {
            proposal.ConvertedValue = multi.GetGroupConvertedValue(proposal.ChildIndex);
            StoreSharedProposal(proposal);
        }
    }

    /// <summary>Gets the retained proposal that a one-way binding to a source property is initialized from.</summary>
    /// <param name="dependent">The binding being initialized, which is refreshed when the proposal is released.</param>
    /// <param name="item">The source item.</param>
    /// <param name="propertyName">The source property.</param>
    /// <param name="convertedValue">The converted proposed value, or the unavailable sentinel when the proposal did not convert.</param>
    /// <returns>Whether a proposal exists.</returns>
    internal bool TryUseSharedProposal(BindingExpression dependent, object item, string propertyName, out object? convertedValue)
    {
        convertedValue = DependencyProperty.UnsetValue;
        if (FindProposal(_sharedProposedValues, item, propertyName) is not { } proposal)
        {
            return false;
        }

        convertedValue = proposal.ConvertedValue;
        if (proposal.Dependents.Contains(dependent))
        {
            return true;
        }

        proposal.Dependents.Add(dependent);
        return true;
    }

    /// <summary>Refreshes the source-item projection when a priority root changes its active child.</summary>
    /// <param name="expression">The retained root member whose active source changed.</param>
    internal void RefreshPriorityMember(BindingExpressionBase expression)
    {
        RemoveSharedProposal(expression);
        ReconcileNotifyDataErrorSubscriptions();
    }

    /// <summary>Moves an existing member to the requested public collection index.</summary>
    /// <param name="expression">The expression to move.</param>
    /// <param name="index">The destination index.</param>
    internal void MoveMember(BindingExpressionBase expression, int index)
    {
        VerifyAccess();
        Expressions.MoveOwned(expression, index);
    }

    /// <summary>Projects a root group member to the actual source-writing single-source expression.</summary>
    /// <param name="expression">The public root member.</param>
    /// <returns>The ordinary or currently active priority child expression.</returns>
    private static BindingExpression? GetSourceBinding(BindingExpressionBase expression) => expression switch
    {
        BindingExpression binding => binding,
        PriorityBindingExpression priority => priority.ActiveBindingExpression as BindingExpression,
        _ => null,
    };

    /// <summary>Updates proposal-retention behavior and discards values that are no longer shared.</summary>
    /// <param name="value">Whether detached proposals should be retained.</param>
    private void SetSharesProposedValues(bool value)
    {
        VerifyAccess();
        if (_sharesProposedValues == value)
        {
            return;
        }

        _sharesProposedValues = value;
        if (value)
        {
            return;
        }

        _sharedProposedValues.Clear();
    }

    /// <summary>Determines whether every current item supports transactional rollback.</summary>
    /// <returns>Whether all current items implement <see cref="IEditableObject"/>.</returns>
    private bool CanRestoreCurrentItems()
    {
        VerifyAccess();
        foreach (var item in GetItems())
        {
            if (item is not IEditableObject)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether this group contains any uncommitted proposal.</summary>
    /// <returns>Whether the group is dirty.</returns>
    private bool GetIsDirty()
    {
        VerifyAccess();
        if (_proposedValues.Count != 0 || _sharedProposedValues.Count != 0)
        {
            return true;
        }

        foreach (var expression in Expressions)
        {
            if (expression.IsDirty)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Creates a stable aggregate of group-owned and member validation errors.</summary>
    /// <returns>The error snapshot, or null when the group is valid.</returns>
    private ReadOnlyCollection<ValidationError>? CreateValidationErrors()
    {
        VerifyAccess();
        var errors = new List<ValidationError>(_groupErrors);
        foreach (var expression in Expressions)
        {
            var member = (BindingExpressionBase?)GetSourceBinding(expression) ?? expression;
            if (member.ValidationErrors is not { } expressionErrors)
            {
                continue;
            }

            errors.AddRange(expressionErrors);
        }

        return errors.Count == 0 ? null : new(errors);
    }

    /// <summary>Runs each validation stage up to the requested endpoint.</summary>
    /// <param name="finalStep">The last validation stage to execute.</param>
    /// <returns>Whether every requested stage succeeded.</returns>
    private bool UpdateAndValidate(ValidationStep finalStep)
    {
        if (!PrepareProposals())
        {
            return CompleteValidation(result: false, clearSharedProposals: false);
        }

        if (finalStep == ValidationStep.ConvertedProposedValue)
        {
            return CompleteValidation(result: true, clearSharedProposals: false);
        }

        var result = UpdatePreparedValues();
        if (finalStep == ValidationStep.CommittedValue)
        {
            result = CommitPreparedValues(result);
        }

        return CompleteValidation(result, result && finalStep == ValidationStep.CommittedValue);
    }

    /// <summary>Collects and validates every proposal before any source setter runs.</summary>
    /// <returns>Whether raw and converted proposal stages succeeded.</returns>
    private bool PrepareProposals()
    {
        _proposedValues = CreateProposalSnapshot(validateRaw: true);
        return !(_proposedValues.Count == 0 && HasSourceUpdatingExpression()) &&
            ValidateStage(ValidationStep.RawProposedValue) &&
            ConvertProposals() &&
            ValidateStage(ValidationStep.ConvertedProposedValue);
    }

    /// <summary>Determines whether the group contains a binding that participates in source updates.</summary>
    /// <returns>Whether a source-updating expression exists.</returns>
    private bool HasSourceUpdatingExpression()
    {
        foreach (var expression in Expressions)
        {
            if (GetSourceBinding(expression) is { CanUpdateSource: true })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Writes prepared proposals and runs the updated-value barrier.</summary>
    /// <returns>Whether writing and updated-value validation succeeded.</returns>
    private bool UpdatePreparedValues() => UpdateValues() && ValidateStage(ValidationStep.UpdatedValue);

    /// <summary>Commits prepared source items and runs committed-value rules.</summary>
    /// <param name="previousResult">Whether the update stage succeeded.</param>
    /// <returns>Whether every commit operation and committed-value rule succeeded.</returns>
    private bool CommitPreparedValues(bool previousResult)
    {
        if (!previousResult)
        {
            return false;
        }

        var result = CommitValues();
        result = ValidateCommittedBindings() && result;
        return ValidateStage(ValidationStep.CommittedValue) && result;
    }

    /// <summary>Closes one validation pass and applies the requested proposal-retention result.</summary>
    /// <param name="result">The validation result to return.</param>
    /// <param name="clearSharedProposals">Whether a successful commit consumed shared proposals.</param>
    /// <returns><paramref name="result"/>.</returns>
    private bool CompleteValidation(bool result, bool clearSharedProposals)
    {
        List<BindingExpression>? dependents = null;
        if (clearSharedProposals)
        {
            dependents = TakeSharedProposalDependents();
        }
        else
        {
            PreserveCurrentProposals();
        }

        FinishValidation();
        RefreshDependents(dependents);
        return result;
    }

    /// <summary>Creates current raw proposal entries and optionally runs binding raw-value rules.</summary>
    /// <param name="validateRaw">Whether binding raw-value rules should run.</param>
    /// <returns>The current proposal snapshot, or an empty list when raw validation fails.</returns>
    private List<ProposedValue> CreateProposalSnapshot(bool validateRaw)
    {
        var proposals = new List<ProposedValue>(Expressions.Count + _sharedProposedValues.Count);
        foreach (var expression in Expressions)
        {
            if (expression is MultiBindingExpression multi)
            {
                if (!AddMultiProposals(multi, proposals, validateRaw))
                {
                    return [];
                }

                continue;
            }

            if (!AddSingleProposal(expression, proposals, validateRaw))
            {
                return [];
            }
        }

        foreach (var shared in _sharedProposedValues)
        {
            if (FindProposal(proposals, shared.Item, shared.PropertyName) is null)
            {
                proposals.Add(shared);
            }
        }

        return proposals;
    }

    /// <summary>Converts every proposal before any source setter is allowed to run.</summary>
    /// <returns>Whether every proposal converted and passed converted-value rules.</returns>
    private bool ConvertProposals()
    {
        var result = true;
        foreach (var proposal in _proposedValues)
        {
            if (proposal.HasConvertedValue || proposal.Expression is null)
            {
                continue;
            }

            if (!proposal.Expression.TryGetGroupConvertedValue(proposal.RawValue, out var value))
            {
                result = false;
                continue;
            }

            proposal.ConvertedValue = value;
        }

        return ConvertMultiProposals() && result;
    }

    /// <summary>Writes every prevalidated dirty proposal.</summary>
    /// <returns>Whether every source update succeeded.</returns>
    private bool UpdateValues()
    {
        var result = true;
        foreach (var proposal in _proposedValues)
        {
            if (proposal.Expression is not null)
            {
                result = proposal.Expression.UpdateSourceFromBindingGroup(proposal.ConvertedValue) && result;
            }
        }

        return UpdateMultiValues() && result;
    }

    /// <summary>Runs committed-value rules declared on individual bindings.</summary>
    /// <returns>Whether every binding committed-value rule succeeded.</returns>
    private bool ValidateCommittedBindings()
    {
        var result = true;
        foreach (var proposal in _proposedValues)
        {
            if (proposal.Expression is not null)
            {
                result = proposal.Expression.ValidateGroupCommittedValue(proposal.ConvertedValue) && result;
            }
        }

        return ValidateMultiCommittedValues() && result;
    }

    /// <summary>Commits each editable item and turns noncritical failures into owner validation errors.</summary>
    /// <returns>Whether every editable item committed successfully.</returns>
    private bool CommitValues()
    {
        var result = true;
        var items = GetItems();
        for (var index = items.Count - 1; index >= 0; index--)
        {
            if (items[index] is not IEditableObject editable)
            {
                continue;
            }

            try
            {
                editable.EndEdit();
            }
            catch (Exception exception) when (!BindingExpression.IsCriticalException(exception))
            {
                AddGroupError(new(ExceptionValidationRule.Instance, this, exception.Message, exception));
                result = false;
            }
        }

        return result;
    }

    /// <summary>Runs group rules for one stage and publishes their failures on the owner.</summary>
    /// <param name="step">The validation stage to run.</param>
    /// <returns>Whether every applicable group rule succeeded.</returns>
    private bool ValidateStage(ValidationStep step)
    {
        _validationStep = step;
        ClearGroupErrors(step);
        var result = true;
        foreach (var rule in _validationRules)
        {
            if (rule.ValidationStep != step)
            {
                continue;
            }

            ValidationResult validationResult;
            try
            {
                validationResult = rule.Validate(DependencyProperty.UnsetValue, Globalization.CultureInfo.CurrentCulture, this)
                    ?? throw new InvalidOperationException("A validation rule returned null.");
            }
            catch (ValueUnavailableException exception)
            {
                AddGroupError(new(rule, this, exception.Message, exception));
                result = false;
                continue;
            }

            if (!validationResult.IsValid)
            {
                AddGroupError(new(rule, this, validationResult.ErrorContent, null));
                result = false;
            }
        }

        return result;
    }

    /// <summary>Ends a validation pass without retaining stage-specific lookup state.</summary>
    private void FinishValidation()
    {
        _validationStep = null;
        _proposedValues = [];
        ReconcileNotifyDataErrorSubscriptions();
    }

    /// <summary>Retains proposals when sharing has been requested.</summary>
    private void PreserveCurrentProposals()
    {
        if (!_sharesProposedValues)
        {
            return;
        }

        foreach (var proposal in _proposedValues)
        {
            StoreSharedProposal(proposal);
        }
    }

    /// <summary>Stores at most one shared proposal for a source property.</summary>
    /// <param name="proposal">The proposal to retain.</param>
    private void StoreSharedProposal(ProposedValue proposal)
    {
        var existing = FindProposal(_sharedProposedValues, proposal.Item, proposal.PropertyName);
        if (existing is not null)
        {
            proposal.Dependents.AddRange(existing.Dependents);
            _ = _sharedProposedValues.Remove(existing);
        }

        _sharedProposedValues.Add(proposal);
    }

    /// <summary>Removes every retained proposal and collects the bindings that were initialized from them.</summary>
    /// <returns>The dependent one-way bindings, or null when there are none.</returns>
    private List<BindingExpression>? TakeSharedProposalDependents()
    {
        List<BindingExpression>? dependents = null;
        foreach (var proposal in _sharedProposedValues)
        {
            if (proposal.Dependents.Count == 0)
            {
                continue;
            }

            dependents ??= [];
            dependents.AddRange(proposal.Dependents);
        }

        _sharedProposedValues.Clear();
        return dependents;
    }

    /// <summary>Transfers a compatible retained proposal to a replacement source-writing expression.</summary>
    /// <param name="expression">The expression whose retained proposal is obsolete.</param>
    private void RemoveSharedProposal(BindingExpressionBase expression)
    {
        if (expression is MultiBindingExpression multi)
        {
            RemoveSharedProposals(multi);
            return;
        }

        if (GetSourceBinding(expression) is not { CanUpdateSource: true } binding || binding.SourceItem is null || string.IsNullOrEmpty(binding.SourcePropertyName))
        {
            return;
        }

        var proposal = FindProposal(_sharedProposedValues, binding.SourceItem, binding.SourcePropertyName);
        if (proposal is null)
        {
            return;
        }

        _ = _sharedProposedValues.Remove(proposal);
        if (expression is not BindingExpression || binding.TargetProperty is not { } property || !property.IsValidValue(proposal.RawValue!))
        {
            return;
        }

        binding.AdoptSharedProposal(this, proposal.Item, proposal.RawValue);
    }

    /// <summary>Drops the retained proposals for the sources that the children of a multi-binding write.</summary>
    /// <param name="multi">The member that joined the group.</param>
    private void RemoveSharedProposals(MultiBindingExpression multi)
    {
        foreach (var item in multi.GetGroupItems())
        {
            for (var index = _sharedProposedValues.Count - 1; index >= 0; index--)
            {
                if (ReferenceEquals(_sharedProposedValues[index].Item, item))
                {
                    _sharedProposedValues.RemoveAt(index);
                }
            }
        }
    }

    /// <summary>Builds a distinct current item snapshot.</summary>
    /// <returns>The distinct source items in encounter order.</returns>
    private List<object> GetItems()
    {
        var items = new List<object>();
        if (Owner is FrameworkElement owner && owner.DataContext is { } dataContext)
        {
            AddUniqueItem(items, dataContext);
        }

        foreach (var expression in Expressions)
        {
            if (GetSourceBinding(expression) is { CanUpdateSource: true, SourceItem: { } item })
            {
                AddUniqueItem(items, item);
            }
            else if (expression is MultiBindingExpression multi)
            {
                foreach (var groupItem in multi.GetGroupItems())
                {
                    AddUniqueItem(items, groupItem);
                }
            }
        }

        foreach (var proposal in _sharedProposedValues)
        {
            AddUniqueItem(items, proposal.Item);
        }

        return items;
    }

    /// <summary>Adds one group-owned error and publishes it on the owner.</summary>
    /// <param name="error">The error to add.</param>
    private void AddGroupError(ValidationError error)
    {
        _groupErrors.Add(error);
        if (Owner is not { } owner)
        {
            return;
        }

        Validation.AddValidationError(error, owner, NotifyOnValidationError);
    }

    /// <summary>Removes one group-owned error from the owner.</summary>
    /// <param name="error">The error to remove.</param>
    private void RemoveGroupError(ValidationError error)
    {
        if (!_groupErrors.Remove(error))
        {
            return;
        }

        if (Owner is not { } owner)
        {
            return;
        }

        Validation.RemoveValidationError(error, owner, NotifyOnValidationError);
    }

    /// <summary>Removes all non-notification errors raised at one validation stage.</summary>
    /// <param name="step">The validation stage to clear.</param>
    private void ClearGroupErrors(ValidationStep step)
    {
        foreach (var error in _groupErrors.ToArray())
        {
            if (error.RuleInError.ValidationStep == step && !ReferenceEquals(error.RuleInError, NotifyDataErrorValidationRule.Instance))
            {
                RemoveGroupError(error);
            }
        }
    }

    /// <summary>Removes every error owned directly by this group.</summary>
    private void ClearGroupErrors()
    {
        foreach (var error in _groupErrors.ToArray())
        {
            RemoveGroupError(error);
        }

        foreach (var pair in _notifyErrors)
        {
            pair.Value.Errors.Clear();
        }
    }

    /// <summary>Moves existing validation publications between owners.</summary>
    /// <param name="previous">The previous owner.</param>
    /// <param name="current">The new owner.</param>
    private void RehomeErrors(DependencyObject? previous, DependencyObject? current)
    {
        foreach (var error in _groupErrors)
        {
            if (previous is not null)
            {
                Validation.RemoveValidationError(error, previous, NotifyOnValidationError);
            }

            if (current is not null)
            {
                Validation.AddValidationError(error, current, NotifyOnValidationError);
            }
        }
    }
}
