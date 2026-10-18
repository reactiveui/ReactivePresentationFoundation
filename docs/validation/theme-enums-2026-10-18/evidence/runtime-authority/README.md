# Retained theme runtime authority v3382

Ready for root metadata inspection. All six genuine implementation DLLs were extracted with ordinary shell unzip; no managed code, build, test, Git, download or authored script executed. No Windows behavior evidence claimed.

Archive: `/tmp/genuine-wpf-runtime-v2169/official-runtime.nupkg`.
Measured SHA256: `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2`.
Retained prior checkpoint `/workspace/scratch/genuine-runtime-recovery-v3036/official-package.sha256` records the identical archive/path/hash; `/workspace/scratch/next-managed-oracle-v3095/README.md` records its earlier package provenance inspection.

The extracted nuspec identifies Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13, Microsoft, MIT, repository https://github.com/dotnet/dotnet commit `4099f83977f4d29604a9aeb971fb0a7bc1d5f699`. Unmodified LICENSE and nuspec are retained under `authority/`. No package signature/SHA512 verification was performed in this task; trust beyond these existing pins remains the prior import provenance/root review responsibility.

Exact archive entry prefix: `runtimes/win-x64/lib/net10.0/`.
Extracted files live at `/workspace/scratch/theme-runtime-authority-v3382/authority/`:

| File | SHA256 |
| --- | --- |
| PresentationFramework.Aero.dll | ce419389f68e5d353c5e1e7e7165f699adab0a6a24f65fdd62f643984e1a8f9f |
| PresentationFramework.Aero2.dll | 77bd49ae59a3af3b3dd67927a44c8cc180c42f65de03ef4b7a4cdf7e1239c73d |
| PresentationFramework.AeroLite.dll | f3b354199847c36afa159fc1e8b17691aee795daf50cf5a354a66ac3248a4bbd |
| PresentationFramework.Classic.dll | 405d25df57e92d3adbea942e523d1cdca9f63999b298bfbb41438c7c7595d5b2 |
| PresentationFramework.Luna.dll | aceced0acd889a3acb5d3c20d2d4361edf57e05b8eea593644fc4392cae66a86 |
| PresentationFramework.Royale.dll | 0400c95958b6956c38264f39fcf6d8829641c1328b478392c62fe899ab447995 |

`authority.sha256` retains measured hashes for all six DLLs, LICENSE and nuspec, with absolute paths. Runtime identity/MVID/public metadata inspection remains root-owned and was not attempted.

Root reproducible extraction commands (choose a fresh destination):

```sh
sha256sum /tmp/genuine-wpf-runtime-v2169/official-runtime.nupkg
mkdir -p /tmp/theme-runtime-root-review-v3382
unzip -j /tmp/genuine-wpf-runtime-v2169/official-runtime.nupkg \
  'runtimes/win-x64/lib/net10.0/PresentationFramework.Aero.dll' \
  'runtimes/win-x64/lib/net10.0/PresentationFramework.Aero2.dll' \
  'runtimes/win-x64/lib/net10.0/PresentationFramework.AeroLite.dll' \
  'runtimes/win-x64/lib/net10.0/PresentationFramework.Classic.dll' \
  'runtimes/win-x64/lib/net10.0/PresentationFramework.Luna.dll' \
  'runtimes/win-x64/lib/net10.0/PresentationFramework.Royale.dll' \
  'LICENSE' 'Microsoft.WindowsDesktop.App.Runtime.win-x64.nuspec' \
  -d /tmp/theme-runtime-root-review-v3382
sha256sum /tmp/theme-runtime-root-review-v3382/*
sha256sum -c /workspace/scratch/theme-runtime-authority-v3382/authority.sha256
```
