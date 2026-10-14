# ProgressBar member-name inventory — Partial

The actual pre-hook .NET 10 metadata audit against Microsoft WindowsDesktop reference metadata removes three missing declared member names for `System.Windows.Controls.ProgressBar`: `IsIndeterminateProperty`, `get_IsIndeterminate`, and `set_IsIndeterminate`. The scoped catalog patch changes only this row’s missing-name list. Its Partial status, reference member count, ancestry/native-family fields, all other specialized catalog rows, header fields and aggregate counts remain unchanged.

Five declared names remain missing:

- `OnApplyTemplate`
- `OnCreateAutomationPeer`
- `OnMaximumChanged`
- `OnMinimumChanged`
- `OnValueChanged`

These names are a lower-bound metadata gap inventory. Name presence does not establish matching signatures, protected override behavior, interfaces, automation, theme/style semantics, timing, rendering or Microsoft WPF parity. Other catalog rows retain their specialized published evidence; the generated full inventory is preserved as raw execution evidence and must not replace that catalog wholesale.

The [raw pre-hook generated inventory](raw/metadata/pre-hook-inventory.json) records the actual reference/runtime paths. Its [before input hashes](raw/metadata/pre-hook-before.sha256) and [after input hashes](raw/metadata/pre-hook-after.sha256) are byte-identical, and the [exit record](raw/metadata/pre-hook.exit-code.txt) is zero. The pre-hook audit does not certify the pending lifecycle-hook source. Root must rerun metadata after the final hook build and confirm this expected five-name Partial row before publication; final documentation must identify that rerun’s actual module/source guards.

| Actual evidence | SHA-256 |
| --- | --- |
| `artifacts/progressbar-metadata-prehook-inventory.json` | `d75adedeff72d71f1567827faa7e8ae3d22c6d05ba309181d448cb8d621121f5` |
| `artifacts/progressbar-metadata-prehook-before.sha256` | `555d484c994baeea78c72d28258dd57bdf5162faa86289db738a81e0c89508c2` |
| `artifacts/progressbar-metadata-prehook-after.sha256` | `555d484c994baeea78c72d28258dd57bdf5162faa86289db738a81e0c89508c2` |
| `artifacts/progressbar-metadata-prehook.stdout.log` | `e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855` |
| `artifacts/progressbar-metadata-prehook.stderr.log` | `e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855` |
| `artifacts/progressbar-metadata-prehook.exit-code.txt` | `9a271f2a916b0b6ee6cecb2426f0b3206ef074578be55d9bc94f6f3fe3ab86aa` |
| `artifacts/progressbar-metadata-audit-wrapper-build.log` | `b9918b66c74bb8dd66ef3f737a2d155d908ca0510a86c2bd68f102379305b2f8` |
| `artifacts/progressbar-metadata-audit-wrapper-actual-build.log` | `1c2bcd766c2d12dec4993285af0de646de7032970ace3b3c4a3821bbad2bd0c1` |
