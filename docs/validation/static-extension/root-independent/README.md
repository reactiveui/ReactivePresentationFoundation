# Independent StaticExtension verification

Root reviewed the open class, two reference fields, provider/resolver mutation rules, field-before-property lookup, enum behavior and internal converter. Existing System.Xaml bodies and fields are unchanged. New public declaration shape, slots and nullable metadata match the reference; two separately verified runtime attributes make raw whole-reference attribute equality false.

Root reviewed the replay adapter and full Evidence004 projection. Only named transport details and diagnostic Message fields on structurally identified captured exceptions are excluded. Application Message values, exception types/parameters/HResults/causes, state, callbacks, ordering and descriptor arguments remain compared. Its seven sensitivity controls contain one accepted diagnostic change and six rejected semantic changes. All 69 comparisons pass.

Four independent genuine-reference/actual-SDK Control and Missing calls pass unchanged. Four additional fixed allocation calls pass with actual private System.Xaml 1d232aaf ownership and no native loads: explicitly typed reference lookup 0 bytes, qualified lookup 88, descriptor 136 and positive array control 4,120. Qualified lookup performs all 4,225 provider/resolver calls including warmup and the first post-setup operation. These are synchronous managed costs, not native WPF or CPU-speed comparisons.

Root independently parsed every final XML result, numeric counter and actual persisted exit: 551 WindowsBase, 1,838 Presentation and 175 Skia tests, totaling 2,564 passed with zero failures/skips. The first missing-data/native setup failures remain preserved separately; root did not rerun the broad suite. Source/config continuity binds the normally compiled 9f source to the documentation-only 5f publication parent.

The staging incident and exact byte restoration are documented in staging-incident. Historical intermediate guard failures are retained. Final callers/test actors are independent regular files, fixture data transport is qualified, and final runtime guards pass. Managed Linux execution does not certify native Windows/macOS behavior or a general runtime XAML reader.
