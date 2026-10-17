# Public branch routes for root-owned genuine/candidate validation

This plan derives from source and is not runtime evidence. Use ordinary public constructors, getters/setters, event subscriptions, Process, Complete, and SetParameters only. Read all actual event getters, retain args across calls, and encode floats as raw bits. Caller expectations must come from independent genuine observations. V440's wider scenario plan remains applicable.

| Executable area | Public routes |
| --- | --- |
| Initial/default fields and no-velocity rejection | Fresh processor; all behaviors null; explicitly default behaviors; targets supplied without velocities; Process and Complete. |
| Startup check ordering | Simultaneously invalid translation/expansion/rotation; repair each in order and retry; missing target for each behavior; X-only/Y-only/equal/unequal expansion velocities; target X-only/Y-only/equal/unequal and valid deceleration. |
| Null/default callback branches | Replace each default behavior by null, then concrete behavior; repeat null; replace concrete object with a distinct object; detach old object and mutate it. |
| Changed notification empty/nonempty paths | Configure behavior before attachment, after attachment, and shared by two processors; same/opposite-signed-zero/equal values, invalid values, and unequal valid assignments for every setter. |
| Running change rejection | Start motion and change each attached property; read updated field and mutual resets after exception; continue processing old cache; complete/reset/reinitialize. Check origin setters separately, including invalid origin while running. |
| Shared callback order | Attach one behavior to two processors in each order; have exactly one running; mutate and inspect the nonrunning processor's later motion to expose first-callback short-circuit on exception. |
| Reset state guard and timestamp setup | Configure before processing; configure after completion; replace behavior during running; retry failed initialization with same/different timestamp; restart with the prior initial timestamp. |
| Dispatch | Null and all three concrete parameters through SetParameters, including same reference and replacement while running. |
| Timestamp comparisons | Fresh 0, 1, -1, long.MinValue, long.MaxValue; equal/advance/decrease; max-to-min accepted wrap; min-to-max rejected delta; accepted steps whose accumulated elapsed exceeds long.MaxValue; later calls after completion. |
| Vector projection | Both nonzero components including negative directions; X/Y only with other NaN; zero and subepsilon components; targets and deceleration; both velocities absent. |
| Scalar preparation | Unspecified dimension; zero velocity; both signs of ordinary velocity; subepsilon tick velocity; zero/tiny/ordinary targets; zero/subepsilon/ordinary deceleration; target-derived nearzero deceleration and infinite duration; positive and negative infinite displacement. |
| Advance states | One dimension absent, one active, and one stopped while another continues; same timestamp; before/exact/after natural stop; target-zero immediate completion; lower-bound clamp versus exactly-one radius. |
| Advance final/extrapolation paths | Natural duration completion with/without expansion; pre-duration extrapolation; expansion final value clamped at one; contraction crossing bound before duration; radius starts at one and contracts immediately on advancement. |
| Event presence/completion | No subscribers, Delta only, Completed only, both; natural completion, forced early completion, forced first completion, repeated completion; multi-dimension still-active test combinations. |
| Scale calculations | Expansion skipped; active expansion with zero increment at start/repeated timestamp; active nonzero increment; expansion stopped while rotation/translation continues; completion with and without expansion. |
| Velocity snapshot | First timestamp zero returning the shared Zero; nonzero start returning eager values; successive calls exposing lagged timestamp; stopped and skipped scalar velocities; early forced completion retaining nonzero scalar velocity. |
| Callback exceptions | Delta handler throws after advance, repeat timestamp, then advance and complete; Completed handler throws, later Process/Complete emits nothing until a public reset. |
| Callback reentrancy | Once-guarded same-time Process, Complete, behavior replacement/nulling, origin change during Completed, attached property mutation; record nested order, outer return, final IsRunning, and retained args. |
| Subscription operations | Add/remove every event accessor; absent/duplicate/multiple delegates; remove/add inside callbacks; receiver identity and ordered exceptions. |
| Extremes | Signed zeros, adjacent float values around conversion epsilon thresholds, huge finite origin/velocity/targets, tiny subnormals, noninteger stop time, output float overflow, cultures invariant/fr-FR/tr-TR. |

The same public corpus must cover the complete six executable files, not just the new public facade. Shared V451 coverage requires both genuine inertia eager-constructor events and genuine manipulation lazy-constructor events. Include the already accepted behavior contracts when integrating the supplements. Measure line and branch coverage over the actual new/changed source set, inspect missed branches, and add public scenarios rather than private probes or denominator filtering. Repository analyzer checks and metadata checks are separate from runtime coverage and remain mandatory.
