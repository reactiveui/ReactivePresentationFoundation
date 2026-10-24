# Template binding queries and local clearing

Matches dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
PresentationFramework/System/Windows/Data/BindingOperations.cs and StyleHelper.GetExpression and
the effective-entry lookup in WindowsBase DependencyObject.GetExpression.

RPF's compiler marks lowered TemplateBinding expressions internally. The common
BindingOperations query now excludes that marker, matching WPF's distinction
between a TemplateBindingExpression and a BindingExpressionBase. Ordinary
bindings supplied by templates remain visible while effective; a literal local
value masks them, matching the property engine's expression lookup. Typed/base definition and
expression queries and IsDataBound share this admission rule.

ClearBinding preserves template expressions and literal local values. Visible
ordinary template expressions clear only the local layer. Local and pending
expressions retain RPF's existing reservation-aware retirement path, preserving
reentrant callback winners, cancellation and exception handling; nonvisual
expressions retain their owned local-expression retirement. ClearAllBindings
already enumerates local binding properties and requires no source change.

One older expression-publication test's explicit retirement cleanup now calls
FrameworkElement.ClearBinding, the RPF helper that can retire a template
expression, instead of the WPF BindingOperations method that preserves it. Its
publication and lower-style assertions are unchanged.
Public signatures are unchanged. No new suppression is introduced.

The BAML fixture exposed this existing framework behavior. These focused tests
use the public runtime attachment APIs directly, independent of the BAML loader.
General PropertyPath parameter observation is a separate queued runtime gap;
this increment does not establish complete WPF parity. Required reactive-memory,
multi-agent and TUnit MCP tools were unavailable; direct collaboration/local
TUnit tooling was used.

Final Linux Debug net10.0 framework/test builds pass with zero warnings/errors.
The focused five-class cohort passes 89 cases, including 14 new query/clearing/
null-guard cases and every formerly failing lifecycle scenario. Scoped regression
passes 1,919 core plus 19 style cases in a separate process: 1,938 distinct, no
failures/skips. Style remains isolated from the existing throwing Decorator
fixture. These scoped results do not constitute a full solution test run.
