# Generated-page name allocation evidence

The baseline is published `552c890a3c5a6182f198d175d9c5ffdf3161082f`. This compares two actual compiler outputs from identical passive XAML/codebehind, using the exact same first observer and unchanged runtime products. It does not compare a passive old consumer constructor with a new constructor containing extra assertions or lookups.

The shared fixture and reusable C# instructions are in [GeneratedPageNames.Measurements](../../../../benchmarks/GeneratedPageNames.Measurements/README.md). Four pages contain the same fixed tree of 32 Border children with zero, one, four or 32 x:Name attributes. A separate page supplies an ordinary visual target and a template-hidden logical target. Constructors only call InitializeComponent. Measured construction only creates the page and retains the last instance; validation runs outside allocation counters. Named fields exist in both old/new page assemblies at each width.

| Workload | Old B/op | New B/op | Change |
|---|---:|---:|---:|
| Construction, zero names | 125456.234375 | 125456.234375 | 0 |
| Construction, one name | 125680.234375 | 125816.234375 | +136 |
| Construction, four names | 126352.234375 | 126736.234375 | +384 |
| Construction, 32 names | 132624.234375 | 134624.234375 | +2000 |
| Warm existing visual-name lookup | 80 | 0 | −80 |

Registration adds intentional construction allocation. These counts are allocated bytes, not post-GC retained sizes, and no zero-allocation registration claim is made. Construction warms 16 and measures 512 operations; both phases pass graph/identity validation and record one gen0 collection per width. Fractional values are exact aggregate averages. Lookup warms 128 and measures 4096 calls on a prepared page using a preallocated alias and expected object; that workload is valid and correct in both phases.

The hidden-before-layout and original-alias-after-Name-change baseline observations both return unsupported/result=1. Both corrected cases return supported=true/result=31; the final gate explicitly checks those markers because the observation process exits zero for an unsupported baseline. These are correctness observations, not CPU comparisons. All nine final cases return marker 31. Lifetime checks release the owner and both named children after observer-owned roots are cleared. A separate allocation/GC control measures 65560 B/op with six gen0 collections in both phases. No runtime type generation, compilation or reflection invocation occurs in measured operations.

Exact identities:

- Observer DLL: `8ecc3fe6e2b4139479f3e660a9f55380f7196a1be281322bf5d92bc127265f4c`.
- Observer Source.cs: `209ef25465c18001f2a069ee49d757260d551c3f4eed795a4287fe52eb36f230`.
- Old/new actual compiler DLLs: `116e0b6c3ee36b88115cbca66c148c08f78533867b7bd58d6e5312ca52bd78ec` / `64859ba6195125b12391a35240fc2fe17155a2a406d08c12a6511c9fa0438872`.
- Old/new generated fixture DLLs: `0b8643f73417b003b1855609a166bd57f1149d6ab6a78a9d680029ab59dc981e` / `20df5dfc964449bc73e53f8a5a7a847ce2b79b35a825ee411a86820d1a321832`.

The actor, old fixture and new fixture builds passed with zero warnings/errors in 3.08 s, 3.34 s and 2.99 s. The same Shared source passed ordinary Microsoft WPF Page/BAML compilation with zero warnings/errors in 2.48 s. All 207 resolved reference paths are pinned, including Microsoft.WindowsDesktop.App.Ref 10.0.13 and the BCL-only observer contract; no RPF product reference appears. That Microsoft fixture is distinct and is not used as a native Windows runtime or pixel oracle.

`before-observations.json`, `final-observations.json` and `comparison-summary.json` preserve exact results. `old-generated/`, `new-generated/` and the diff preserve the actual independently authored compiler output. Input ledgers and `guard-results.json` record source, actor, compiler, fixture, generated source, unchanged six runtime families, complete runtime and preserved consumer checks before/after. No implementation DLLs or reference assemblies are redistributed. The 62-case results from six prior observers remain a separately preserved feature baseline; they were not freshly rerun because runtime bytes and inputs are unchanged.

The runtime heap cap was 512 MiB. Elapsed ticks during concurrent work are diagnostic. These measurements do not establish a CPU ranking, native WPF speed, retained-memory size or universal allocation behavior. Complete local receipts remain under `artifacts/parity-recovery/page-generated-names-552c`.
