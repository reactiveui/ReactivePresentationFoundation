# Current serialization-hook integration

Parent `fe63318e72c59567834f63af573b08ed98bb6785` already includes the descriptor, canonical named-argument, nullable, namescope, binding/resource and dispatcher-lifetime work. Historical worker products and counts remain separate from this current epoch.

WindowsBase, its forwarding facade and PresentationFramework build strictly with zero warnings/errors. The actual six DLL/PDB/XML families are frozen in `products.sha256`: WB `5ebeb9d80ea2a2caa08297035eeff6978d68c717087832c5f1ad0c3fb822625a`, PF `ab743f7e2827483d61cb050819b85d9840309dc9410ae86ef9a61869b69f2743`. The other three families are retained unchanged. All 517 producer source/project inputs and 18 products retain their hashes after execution.

The new protected method uses annotation-only disable/restore around its declaration header. Warnings and implementation analysis remain enabled; the query body is unchanged from the reviewed worker slice. Current canonical `dp` argument names and all prior foundation changes are preserved.

| Linux actor | Compilation | Passed | Failed / skipped |
| --- | --- | ---: | ---: |
| WindowsBase | Fresh strict build | 162 | 0 / 0 |
| Presentation | Fresh strict build | 1,488 | 0 / 0 |
| Skia rendering | Retained actor, over current products | 159 | 0 / 0 |
| **Total** | | **1,809** | **0 / 0** |

Eight cases are new: four WindowsBase and four Presentation tests. The first strict WB test compilation exposed one stale parameter name in the newly integrated test override (`dependencyProperty` versus current base `dp`). The parameter and its bound use were renamed mechanically; assertions are preserved. The failure log is retained, and both final attempt002 test builds pass with zero warnings/errors.

The unchanged shared caller builds through the actual RPF SDK with zero warnings/errors in 3.34 seconds. Independent actual runtime probes cover the frozen genuine caller and freshly compiled SDK caller, five entries each, with explicit private implementation owners. Metadata checks cover the canonical protected-internal new virtual slot, parameter name and oblivious reference annotation. A separate selected semantic-attribute review finds no missing noncompiler attributes on this method, the published descriptor contracts or the planned IsSealed property in the pinned reference.

The original frozen allocation actor reports ordinary DO construction at 120 B, warmed property reads at 0 B, one-entry local snapshots at 40 B and the new query at 0 B. The positive allocation control is 4,120 B. No instance field is added. These are local managed allocation observations, not a native WPF speed comparison; this observer does not report collection counts.

Complete staged runtime guards pass. Retained rendering dependencies are hardlinked from immutable prior artifacts, excluding generated outputs and all eighteen replaced products; candidate products are separate copies. No source tree or prior product is overwritten through these links. Raw test reports/binaries remain in ignored artifacts; logs, TRX counters and hashes are retained here.

Expression-origin integration in this slice is specifically for FrameworkElement local bindings and local dynamic resources. BindingOperations currently rejects non-FrameworkElement targets; ordinary DependencyObject/Freezable/Animatable/FCE binding support remains a separate base-functionality gap. Recognition of local origins does not certify canonical expression objects in ReadLocalValue/enumeration, complete serializers or native Windows/macOS behavior.
