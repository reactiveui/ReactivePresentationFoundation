# HeaderedContentControl computed header state

`HasHeader` now computes from the current effective `Header` after the existing mutation-verification and getter callbacks complete. A custom RPF callback that clears the header during that work can finish with `Header == null` and `HasHeader == false`. Previously, the outer flag setter could publish a Boolean computed before that callback, leaving the contradictory null/true state even after another layout request.

The public API and class extensibility stay unchanged. The internal Boolean helper invokes its trusted factory once inside the existing publication phase, after ordinary prepublication callouts. It uses the existing key authorization, validation, coercion, raw/effective acceptance, owner-thread checks, first-error and completion behavior. A nested accepted write to that same flag can supersede an older attempt.

The regression cases derive from the existing RPF `VerifyMutationAccess` and `GetValueCore` hooks. Each accepts a real nested `Header = null`; the second route runs while reading `HasHeader`. These protected hooks are RPF extensions, not an asserted native-WPF callback protocol. Both tests verify nested current state, original nested/outer `OnHeaderChanged` arguments and order, and raw/effective null/false after a separately requested Measure/Arrange. The equal false flag introduces no public flag Begin/End callback. Original header notifications and user hooks remain delivered.

This is a targeted prepublication repair. It does not promise a joint atomic invariant across every arbitrary override, metadata coercer or later exception. A handler that throws or omits its base implementation can prevent ordinary follow-up work. The selector old-result, formatter old-text and nested template/detach representation issues remain separate known debts; no representation revision counters, cleanup fences or retries are introduced.

DependencyObject retains its existing 12 instance fields. The HeaderedContentControl callsite adds a compiler-owned empty singleton and cached trusted factory, with no user owner/context retained. The warmed internal helper measured 72 bytes per call on .NET 10.0.12, including its existing phase and Boolean boxing. First-use factory-cache allocation has not been measured; no zero-allocation or unchanged cold-constructor claim is made.

See the validation scope and evidence, [WB helper regressions](../../tests/RPF.WindowsBase.Tests/DerivedReadOnlyBooleanTests.cs) and [two control regressions](../../tests/RPF.Presentation.Tests/HeaderedContentComputedFlagTests.cs). The existing [headered-content layout guide](headered-content-layout-dispatch.md) covers the independent layout dispatch work.

After the upstream template migration, fresh foundation and presentation builds and actors pass the 2,688-case combined Linux gate. This count includes the separate ArrayExtension candidate; it is not a count of tests added by this repair.
