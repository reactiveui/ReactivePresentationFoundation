# Provider-description genuine-caller source review v3467

No source defect found in `/workspace/scratch/provider-description-genuine-caller-v3453`; no patch is proposed. Ready for root-owned execution and evidence review, subject to the separate full metadata and product gates. This review ran no managed program, build, test, authored script, syntax check, Git operation or verification seal and made no live writes.

## Caller and semantics

Source independently accounts for 22 cases in seven groups: default 1; short constructor 4; full constructor 6; unrestricted flags 8; Turkish culture 1; callback 1; value copy 1. These match the v3400-corrected focused tests, with additional four-value checks in several cases. This is a source count, not 22 observed runtime passes.

All two constructor accesses and four getters pass through seven explicitly `NoInlining` typed probes. The struct results cross the probe boundary and feed assertions, preventing the caller from reducing the entire exercise to known local constants. `Read` consumes all four properties. `CreateCallback` explicitly constructs the genuine delegate; `Invoke` calls its genuine three-parameter invocation with `IntPtr(123), -7, int.MinValue`, records each argument and checks one null provider result. Delegate and provider identity probes use genuine Client/Types-owned signatures; no provider implementation or unsupported stub is introduced.

Null and empty remain distinct; whitespace survives lowercasing; class/image null decisions are exercised independently. Turkish current culture covers both constructors and image normalization, with restoration in `finally`. Flags preserve 0, 1, 2, 3, 4, -1 and both Int32 extremes. Both constructors preserve callback reference identity without eager invocation. Copy checks retain all four values after original reassignment. These agree with the retained genuine source and v3400 corrected product source.

`Metadata.CallerContract` requires precisely eight emitted genuine callable entries: two struct constructors, four getters, delegate constructor and Invoke. It compares full decoded signatures against genuine REF methods, checks call/newobj/callvirt choices and records MemberRef tokens. The host resolves all eight tokens against physical candidate owners before running the exercise. Actual emitted-IL admission and runtime binding still require root execution; source review alone does not establish them.

## Admission and scope

The caller project and host hard-pin genuine 10.0.13 REF hashes. Compiler-only WindowsBase has a separate fixed hash, full identity and full-key check; the project removes the core facade while retaining the exact genuine reference. Caller metadata must emit exactly Client and Types among WPF AssemblyRefs. Compiler resolution/build attestation remains root evidence, as documented.

The host requires exactly two physical runtime owners, exact genuine full identities and full public keys, fixed genuine hashes, supplied candidate/caller/source/input hashes, paths and captured MVIDs. All five compiled source/project inputs are pinned. Authorities and pins are rechecked after execution. These pins establish retained byte identity; they do not themselves prove compiler provenance or independent binary attestation.

The guarded ALC admits the two owners plus the unchanged caller only and requires exactly three loaded assemblies. Isolated DLL directories are checked before and after. WPF/caller delegation to Default is forbidden; other managed dependencies must match full identities and physical paths in the active runtime directory. Native requests throw and increment a counter that must remain zero. Startup and final Default-WPF/duplicate-owner checks are present. The standalone runtime/path requirement is explicit.

Independently pinned official runtime Client/Types copies are permitted as candidate inputs in a separate process. Any extra WPF/native dependency remains a failure; source and report boundaries correctly limit a successful attempt to portable managed data/delegate observations. No Windows, provider-method, COM, accessibility-tree or native behavior is claimed.

Selected callable admission is explicitly bounded. Full REF/runtime type, fields/order/mutability, attributes, parameter names/nullability and complete delegate metadata parity remain the separate root-owned v3350 gate; this fixture does not replace it.

## Existing evidence inspected

Root-owned v3466 receipts 0 and 1 report successful Release caller and host builds, respectively, each with exit code 0, no timeout and zero build warnings/errors. I read those receipts/logs without repeating their commands. They are build evidence, not a runtime binding, 22-case, official-runtime, full-contract or coverage result. Root must retain genuine reference-resolution/compiler evidence and complete the documented runtime, original TUnit, metadata, coverage and regression gates.
