# Binding validation and notification switches

This page records how `MultiBinding`, `BindingGroup` and the binding expressions publish validation errors and transfer notifications, and where RPF still differs from WPF 11.0.0. The upstream sources are `MultiBindingExpression.cs`, `BindingExpressionBase.cs`, `BindingExpression.cs`, `BindingGroup.cs` and `MultiBinding.cs` of dotnet/wpf v11.0.0.

## MultiBinding switches

A multi-binding creates one expression for the target and one child expression for each child binding. The child expressions are listed in `MultiBindingExpression.BindingExpressions`.

| Switch on `MultiBinding` | What it does |
| --- | --- |
| `ValidatesOnExceptions`, or an `ExceptionValidationRule` in `ValidationRules` | The children treat their failures as validation errors: a source setter exception and an exception of the child converter's `ConvertBack`. Upstream this is the parent walk of `LookupValidationRule` in the `BindingExpressionBase` constructor. |
| `ValidatesOnDataErrors` | Only recorded. Upstream reads the flag of each child binding (`BindingExpression.Validate`), never the one of the multi-binding, and so does RPF: a child checks `IDataErrorInfo` after its source was written when its own binding has `ValidatesOnDataErrors`; an explicit `DataErrorValidationRule` in the rules of a child runs as the rule of that child (`RuleInError` is that instance), reading `IDataErrorInfo` of the source item that the child resolved. |
| `ValidatesOnNotifyDataErrors` | Not yet read, see the open items. |
| `NotifyOnValidationError` | `Validation.Error` is raised, with `Added` and `Removed`, for the errors that the multi-binding expression itself publishes (rule failures, conversion failure). Errors of a child follow the switch of the child binding, as upstream. |
| `NotifyOnTargetUpdated` | `Binding.TargetUpdated` is raised after a value reached the target. A re-read after a source update that leaves the target value unchanged raises nothing, as upstream. |
| `NotifyOnSourceUpdated` | `Binding.SourceUpdated` is raised after the sources were written, also when every child answered `Binding.DoNothing`. |
| `UpdateSourceExceptionFilter` | Called with the child expression and the exception when the child binding has no filter of its own. Its result is handled as for a `Binding`: null suppresses the error, a `ValidationError` is used as is, any other object becomes the content of an `ExceptionValidationRule` error. The filter is consulted even when no error would be created. |

The `ConvertBack` of the `IMultiValueConverter` itself is not guarded: as upstream ("MultiValueConverters are always user-defined, so don't catch exceptions") its exceptions propagate.

### Child validation steps

At each step the rules of the multi-binding run first, then the rules of each child with the value that belongs to the child. A child that fails does not fail the multi-binding, but its value is not written (the v3.5 behaviour that upstream keeps). The raw step of a child sees the value that the multi-binding converter produced for it. The implicit data error check of a child runs at the updated-value step.

`HasError`, `HasValidationError` and `ValidationError` of the multi-binding expression include its children; `ValidationErrors` lists only the errors of the multi-binding expression itself (upstream would throw an `ArgumentNullException` when only a child has an error).

`ValidateWithoutUpdate` on the multi-binding expression runs the raw rules, splits the value with the converter and runs the raw and converted rules of every child, without writing a source.

A failure to split or convert the edit publishes a conversion error on the multi-binding expression, as upstream.

## BindingGroup

A source write that throws while the binding belongs to a binding group becomes an `ExceptionValidationRule` error even without `ValidatesOnExceptions` (`BindingExpression.UpdateSource`: `ProcessException(ex, ValidatesOnExceptions || BindingGroup != null)`). The exception filter is consulted first. Converter exceptions still need `ValidatesOnExceptions`.

When the group sets `SharesProposedValues`, a read-only (one-way) binding to the same source property that is created while the group retains a proposal for it starts with the converted proposal (or its fallback when the proposal did not convert) and is remembered as a dependent of the proposal. `CancelEdit`, and a commit that succeeds, release the proposals and re-read the sources of the dependents (`ProposedValueTable.UpdateDependents` upstream). A two-way binding still adopts the raw proposal.

## Values the target property rejects

A binding never throws for a value its target property does not take (wrong type, or refused by the validation callback of the property). As `BindingExpression.TransferValue` in WPF ("if the value isn't acceptable to the target property, don't use it"), the value is replaced by the fallback value of the binding, or by the default value of the property, and the status of the expression is `UpdateTargetError`. The check is made after the converter, `TargetNullValue` and `StringFormat`. The next value the property takes is used and returns the status to `Active`. `MultiBinding` and `PriorityBinding` apply the same rule to their combined value. A value set directly (`SetValue`) still throws `ArgumentException` with WPF's message, "'{value}' is not a valid value for property '{name}'.".

## Open items

* `ValidatesOnNotifyDataErrors` of a multi-binding and of its children: the child expressions do not subscribe to `INotifyDataErrorInfo`, so there is nothing to switch off yet.
* Explicit `DataErrorValidationRule` and `NotifyDataErrorValidationRule` on a multi-binding itself.

## Performance

The switches add one flag read per transfer or write when they are off. Benchmarks were deferred; a later pass should measure `MultiBindingExpression` target transfer (`TransferValue`), `MultiBindingExpression.UpdateSource` and `BindingGroup.CommitEdit`, with the switches off and on.

Verified on Linux. Not verified on Windows or macOS.
