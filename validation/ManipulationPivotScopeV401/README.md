# Manipulation pivot scope preparation (V401)

Preparation only. This freezes a three-type public API cohort: `ManipulationParameters2D`, `ManipulationPivot2D`, and `Manipulations2D`; it does not implement these types or claim parity acceptance.

## Frozen public contract

Source of truth: `validation/ApiBaselineV134/capture/audit/reference-declarations.jsonl.gz`, filtered into `Guidance/reference-declarations.jsonl` without rewriting any of the three declaration rows. The frozen owner in `validation/ManipulatorMetadataV375/records/frozen-owner-reference.json` identifies `System.Windows.Input.Manipulations`, version `10.0.0.0`, reference assembly, MVID `c4eb0d5c-5d47-4445-86f6-fef64862042f`.

`ManipulationParameters2D` is a public abstract, non-sealed class deriving `System.Object`, with metadata flags `Public, Abstract, BeforeFieldInit`, no interfaces or generic parameters, and an empty `members` array. Its exact frozen row therefore has zero public/protected member rows, including no public/protected constructor. It is part of this cohort because it is the public base of `ManipulationPivot2D`; omitting the type would lose part of the public contract. The cohort totals three types and 18 member rows (base 0 + pivot 10 + enum 8).

`ManipulationPivot2D` is a public, sealed class deriving `ManipulationParameters2D`, with one public parameterless constructor and three public read/write `Single` properties: `X`, `Y`, and `Radius`. The exact metadata row has 10 public rows: `.ctor()`, get/set accessors for each property, and the three property rows. It has no public static methods or interfaces.

`Manipulations2D` is the exact type name (plural), a public flags enum based on `System.Enum`/`Int32`. Its eight public metadata rows are `value__` and these six named values plus `All`: `None=0`, `TranslateX=1`, `TranslateY=2`, `Translate=3`, `Scale=4`, `Rotate=8`, `All=15`. The retained constant blobs are little-endian (`00000000`, `01000000`, `02000000`, `03000000`, `04000000`, `08000000`, `0F000000`). The enum has no callable public methods.

## Behavior and scope

The pivot constructor leaves `X`, `Y`, and `Radius` as `NaN`. Public setters accept finite values and `NaN`; X/Y reject infinities. Radius accepts `NaN` or finite values at least `1.0`, and rejects infinities and values below `1.0`. The source uses shared `Validations.CheckFiniteOrNaN` for X/Y and a private pivot-radius check for Radius; test all boundaries through public property setters and read values back through public getters. No special processor is needed to exercise these public rules.

There is one integration coupling to carry forward: the guidance base `ManipulationParameters2D` has an internal constructor and an internal abstract `Set(ManipulationProcessor2D)` member. The guidance pivot overrides it to assign `processor.Pivot`; it also has an internal `HasPosition` getter consumed by processor logic. Compiling this guidance unchanged requires the processor type/member surface. The base's internal constructor prevents external subclass construction, and the pivot is sealed, so outside callers cannot invoke or override these internal members through the public API.

An isolated public API implementation can retain the real public abstract base and its internal constructor while omitting the unused internal base/pivot `Set` members and pivot `HasPosition` until their real processor consumer is implemented. These omissions are a public-only implementation scope decision, not evidence of full manipulation processor parity. Do not introduce a fake processor, stub type, or test hook to satisfy the guidance dependency. Alternatively, defer the cohort until real processor integration.

The acceptance gate remains >=98% line coverage across whole new implementation files, including every compiled line; no compiled member or line may be excluded from the coverage denominator. Omitting unimplemented processor-only members from an isolated implementation is distinct from excluding compiled code from coverage. Public validation branches are reachable through setters; the enum is branch-free. This preparation establishes no coverage result and no processor behavior proof. The retained guidance sources below remain unchanged, including their internal processor members.

## Guidance provenance

Unchanged MIT guidance extracted from the retained WPF v10.0.0 source archive, SHA256 `6eaf366fa852f131b55e5efeea3731c2e4f6c8dbfa688431e8203b955f694b5d`: `ManipulationPivot2D.cs`, `Manipulations2D.cs`, `ManipulationParameters2D.cs`, `Validations.cs`, `Exceptions.cs`, and `Strings.resx`. `LICENSE.TXT` is retained alongside them. These files are guidance only; none is wired into a build or executable oracle.

Guidance file SHA256:

- `ManipulationPivot2D.cs`: `e5f7051ae5650b66c2d4fa282999fb94d644847c8a3156f84a0ccfd111cc10d7`
- `Manipulations2D.cs`: `867701feb3117112abcab7fd0e260dcbbe0132dff829242f5661bcb66a95f9f8`
- `ManipulationParameters2D.cs`: `99ba81787d873656b8d830f5f22e9db75a910a9f8e6e900f2e97a268c18b2d36`
- `Validations.cs`: `08160b4dc94329b46d2630659f90fca539f3b486a67259baef1413479edb6300`
- `Exceptions.cs`: `3146a30e7d8c547faaf74e3122d2869468f06ebe1f9bd98708e5ef433628f4a1`
- `Strings.resx`: `d0f9d394f1fc5c04ae9a46168a813d7c5ea060610c48af67f9efc0a2be79315a`
- `LICENSE.TXT`: `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b`

The declaration evidence is frozen from the public reference metadata capture, not inferred from source. No builds, tests, runtime probes, PE inspection, product edits, or source compilation were performed.
