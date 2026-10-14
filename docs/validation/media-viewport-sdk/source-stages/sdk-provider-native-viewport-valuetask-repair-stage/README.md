# Native viewport fixture ValueTask consumption repair

Source-only, separately guarded overlay against the final SDK stage's exact fixture SHA `effebfd5814b8a11e068c216c1c8276f59632c73a273c002c21fdc0ecfca73d5`. Root's actual initial strict build reported three CA2012 errors; no runtime result is asserted. The original stage is untouched.

Three expressions change: unused initial disposal converts its ValueTask to Task once, and both repeated-disposal completion checks consume their newly returned ValueTask with AsTask once. The initial completion property and GetResult now use the same Task. All original conditions, expected values and genuine native pixels/cache identity/retained-frame checks remain unchanged, including the 100ms observation, bounded 15-second cross-thread final release, mandatory cleanup and real actor drain.

The project is copied byte-exact beside the proposed Program.cs. Root can build that complete fixture with the existing explicit RPFSDKRuntimeDirectory pointing to actual compatible final dependencies and native assets, or apply only the guarded Program.cs replacement to its admitted fixture. No dependency DLLs are supplied and source identities do not certify a compiled runtime. Root owns the new strict build and unused/held native execution. No production source, gate source, live tree, Git, suppression or assertion was changed.
