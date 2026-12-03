# Generated Resources population

The portable XAML compiler captures one dictionary for each nonempty `Resources` property block, begins that dictionary's initialization, populates it, and attempts completion once. A getter or callback that changes the owner's current dictionary does not redirect that block's remaining writes. A later property block evaluates its own getter again.

The capture applies to population: `Source`, entries and merged additions. Resource reads retain their original lookup expressions. A template kept after an owner switches dictionaries still resolves through the owner's live getter when its factory runs. Capturing the population target does not add a generated field or retain the old dictionary through that factory.

Namespace declarations, empty dictionary wrappers and empty merged lists remain no-ops after normal validation. A merged list containing a new dictionary still performs an addition and is bracketed. A new dictionary object already has its own initialization; this repair covers existing dictionaries exposed by property blocks.

Target evaluation now occurs before the block's resource constructors. This intentionally changes error ordering for effectful getters: if both the getter and a later constructor would throw, the getter runs first. There is no claim that arbitrary getter counts, callback ordering or native WPF exception selection match the previous generated sequence.

The compiler uses its existing lexical cleanup protocol. It records an obligation only after `BeginInit` succeeds, clears the obligation before calling `EndInit`, and preserves the original body error if cleanup also throws. An unsuccessful Begin is never silently borrowed or ended. Completion can publish accepted dictionary mutations; failure does not roll them back. Completion attempts do not guarantee that arbitrary custom implementations close their state when they throw.

The public initialization interface has no phase token. Arbitrary user code that manually consumes and reopens the same object's outstanding generated phase is outside this lexical ownership policy. A new user phase opened by the generated End callback is preserved because the compiler clears its own slot before invoking that callback.

Validation uses the actual repository SDK and private portable runtime on Linux, not Microsoft runtime execution or a native application claim. Frozen before callers record the previous getter splitting, phase absence and exception order. The same authored inputs and observer exercise the new policy, with actual source/product/loaded-owner hashes. Separate controls retain live template reads, collection of the old dictionary while owner and template remain alive, and a positively held old dictionary. Measured construction allocations and getter counts are scoped to those fixtures; elapsed times are diagnostic.

The final current-runtime SDK suite passed 467 tests, including 24 new execution/validation rows. Same-source private-host replay passed 28 policy cases and six matched-runtime controls, with 140 loaded-family owner observations checked against exact staged paths/hashes. The whole-fixture owner/template allocation samples stayed at 2669.3125/3708.140625 bytes per retained object; the escaped-array positive stayed at 4120. Population getter calls fell from 1024 to 512 across 512 owners, while template lookup calls stayed at 512. These are bounded observations, not a universal performance claim.

Capturing/acquiring a block costs generated code space and stack locals. The representative two-entry InitializeComponent grew from 270 to 325 IL bytes, 8 to 10 locals, and 4 to 5 exception regions. The empty method stayed 75 bytes/2 locals/2 regions, and the template content factory stayed 100 bytes/4 locals/2 regions. Raw field rows for the generated fixture were unchanged. These measurements inspect only independently authored generated code, not Microsoft implementation bodies or semantic IL equivalence.

Compact receipts and qualifications: [validation](validation/xaml-resources-initialization/README.md). Reusable actual-SDK caller and observer: [fixture](../validation/COHORTS.md).
