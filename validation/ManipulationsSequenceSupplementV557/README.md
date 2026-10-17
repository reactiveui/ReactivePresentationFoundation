# Manipulation sequence supplement V557

Source-only preparation. No observations, parity verdict, build, or execution is supplied here. The original 4,128-row V459/V475 caller and its captured corpus remain unchanged.

The new caller contains 80 scenarios: five families, four modes, four cultures (invariant, en-US, fr-FR, tr-TR). The public entry type intentionally remains `ManipulationProcessorReferenceCalls`, allowing the unchanged V459 host to invoke this independent assembly. `Run` executes only the supplemental matrix. The copied, unused original scenario helpers do not execute. Availability remains the original two public probes. Public getters, float bit records, deferred velocity reads, event order, identity observations, exception diagnostics, and lossless snapshot factoring are retained from V459.

The root executor can run `bash validation/ManipulationsSequenceSupplementV557/capture-genuine.sh /absolute/fresh/capture Availability`, inspect the retained availability and guards, then run `bash validation/ManipulationsSequenceSupplementV557/capture-full.sh /absolute/fresh/capture`. The capture pins the original WindowsDesktop 10.0.12 runtime hash and compiles against canonical V134 reference metadata. The capture freezes caller/host/runtime, preserves PDB documents, hashes sources before/after, and prohibits overwriting original evidence. The decoder expects precisely 80 observations plus one immutable snapshot table. The existing original 4,128 observations must not be recaptured or replaced.

After root review, the exact same supplemental frozen DLL should run alongside both existing callers in the same coverage process. Compare against its own genuine capture; retain every exception and every observation. No expected value may be derived from RPF.

## Targeted source map

All line references below describe `validation/ManipulationsFullIntegrationV482/Sources/ManipulationSequence.cs` before supplemental execution; they are source hypotheses, not coverage claims.

| Family | Source targets | Construction |
| --- | --- | --- |
| rotation | 304/306/309 orientation adjustment; 365/366/370/372 signed atan2 normalization | Twelve exact cardinal quarter-turns in each direction within 12 ms, both unpinned two-contact and pinned single-contact. Read all angular velocity getters inside each event and after the trajectory. The history therefore spans multiple turns before age eviction. |
| smoothing-age | 1294/1299 old-item eviction; reset boundary at 1273 | Radii 20/21 retain smoothing. Gaps are 150, 199, 200, and 200.0001 ms from the last frame; synthetic and older samples age past the window while the newest is still inside it, plus exact reset boundary cases. |
| scale-overflow | 463/465 smoothing sum overflow fallback | Expand finite radii 20 to 1e18 or 1e12; replace both IDs at radius 20 without ending the manipulation, preserving cumulative scale. Repeat four times, then resume small-radius smoothing at normal and long intervals. This targets overflowing a sum of finite saturated scale samples. |
| membership-completion | 716/719 Waiting return; 601 removal path; 150 clear | Complete the active manipulation during enumeration after the outer call snapshots old IDs. Outer removal then operates on the completed sequence. Two modes yield nothing, two yield a replacement contact; nested explicit completion and nested empty removal are both retained. This uses an ordinary public IEnumerable, without private reflection or product access. |
| pinned-radius | 352 short-circuit old/new pivot-radius edges; 960 pinned vector | Two-contact origin distances remain 50, while pivot distance independently starts below minimum, moves below minimum, equals minimum, or lies above it. Rotate/Scale mask pins the pivot and exercises old/new eligibility separately. |

## Reachability limits retained in the denominator

`HasDifferentCoordinate` line 331's NaN input edges cannot be reached through ordinary valid public manipulator values: `Manipulator2D` constructor and both coordinate setters reject every NaN before a snapshot can enter the sequence. Sequence snapshots are copied public values; sequence arithmetic never writes coordinates back into those snapshots. Overflow elsewhere cannot introduce NaN into this helper. No invalid IL, private reflection, or unsafe memory is introduced to manufacture these edges.

The null arm of `_manipulatorStates?.Clear()` at line 150 is also structurally unavailable through an ordinary public explicit completion: the processor retains a sequence only when its Started event is forwarded, after additions have created the dictionary. Completion callbacks clear the processor's current sequence reference before invoking the user. The reentrant enumerable scenarios target the separate reachable Waiting-state completion path, without claiming this null arm.

No coverage exclusions, denominator reductions, deleted failures, or redundant product operations are proposed. Remaining missing branches require root's raw coverage review and a separate proof or new genuine case.
