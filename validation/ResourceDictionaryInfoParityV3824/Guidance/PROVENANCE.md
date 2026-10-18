# Pinned authority and provenance

## Official reference package

`Microsoft.WindowsDesktop.App.Ref` 10.0.13 is the public contract authority. The reviewed package is 7,717,232 bytes with SHA-256 `0a3a1df1fdcc315d3eb636ccded23ba1ba43bb32557dcf75c0d9adf2c6560480`. Its nuspec declares package ID `Microsoft.WindowsDesktop.App.Ref`, version `10.0.13`, MIT licensing, and dotnet/dotnet repository commit `4099f83977f4d29604a9aeb971fb0a7bc1d5f699`.

The package member `ref/net10.0/PresentationFramework.dll` is 535,848 bytes with SHA-256 `bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8`, identity `PresentationFramework, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`, and recorded MVID `800492ad-d4f6-46d8-9b86-7fec4a69c9b4`. The matching XML member is 3,712,670 bytes with SHA-256 `7ede0d79a113e963c9e611b2b9a1167dc4681eace7ac05e55831cab0e2625246`.

## Official implementation package

`Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.13 is the implementation metadata authority. The reviewed package is 39,195,063 bytes with SHA-256 `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2`. Its nuspec declares package ID `Microsoft.WindowsDesktop.App.Runtime.win-x64`, version `10.0.13`, MIT licensing, and the same dotnet/dotnet repository commit.

The package member `runtimes/win-x64/lib/net10.0/PresentationFramework.dll` is 15,824,720 bytes with SHA-256 `c6950a0d6addfb7a365c11fe0aa82a4677043a263102f1779aa9be8fd3624019`, the same assembly identity, and recorded MVID `eabbfb6a-5827-4079-836f-8bd5a531e293`. Both official packages carry a 1,137-byte `LICENSE` member with SHA-256 `a89886665765362eb77e0f8e26602c924520041d1711b2eedc136434fe4d01ab`.

## Genuine WPF source

The body and private-shape authority is public MIT dotnet/wpf tag `v10.0.13`, commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. The reviewed source archive is 20,720,666 bytes with SHA-256 `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac`.

The original archive member `src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Diagnostics/ResourceDictionaryInfo.cs` hashes to `db179b8fc26225912f45468f17d86d8b12c4180bffbe161ea9982f4e6ae3badd`. The original repository-root `LICENSE.TXT` hashes to `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b`. The retained copies normalize the final line ending and are separately bound by `SHA256SUMS.txt`.

`PresentationFramework.ref-excerpt.txt` transcribes the `ResourceDictionaryInfo` declaration at lines 9671–9678 from a generated REF C# file whose complete SHA-256 is `0168bc28c5c8d658438f3f2bbacb6f7bf8624ff1dc307b8ad81dbb970bdc0995`; the namespace wrapper is retained for context. The excerpt establishes four public getter/property pairs and the internal parameterless REF placeholder. It does not redefine the implementation-private constructor profile.

The repository's API inventory independently records eight public declaration rows for `ResourceDictionaryInfo`. The final candidate must still be compared statically and independently against the pinned REF and runtime; `expected-contract.json` is not an observed result.
