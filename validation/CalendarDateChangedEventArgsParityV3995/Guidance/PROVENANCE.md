# Pinned authority and provenance

## Official reference package

`Microsoft.WindowsDesktop.App.Ref` 10.0.13 is the public contract authority. The reviewed package is 7,717,232 bytes with SHA-256 `0a3a1df1fdcc315d3eb636ccded23ba1ba43bb32557dcf75c0d9adf2c6560480`. Its nuspec declares package ID `Microsoft.WindowsDesktop.App.Ref`, version `10.0.13`, MIT licensing, and dotnet/dotnet repository commit `4099f83977f4d29604a9aeb971fb0a7bc1d5f699`.

The package member `ref/net10.0/PresentationFramework.dll` is 535,848 bytes with SHA-256 `bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8`, identity `PresentationFramework, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`, and MVID `800492ad-d4f6-46d8-9b86-7fec4a69c9b4`. The matching XML member is 3,712,670 bytes with SHA-256 `7ede0d79a113e963c9e611b2b9a1167dc4681eace7ac05e55831cab0e2625246`.

## Official implementation package

`Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.13 is the implementation metadata and IL authority. The reviewed package is 39,195,063 bytes with SHA-256 `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2`. Its nuspec declares the matching package ID and version, MIT licensing, and the same dotnet/dotnet repository commit.

The package member `runtimes/win-x64/lib/net10.0/PresentationFramework.dll` is 15,824,720 bytes with SHA-256 `c6950a0d6addfb7a365c11fe0aa82a4677043a263102f1779aa9be8fd3624019`, the same assembly identity, and MVID `eabbfb6a-5827-4079-836f-8bd5a531e293`. Both official packages carry a 1,137-byte `LICENSE` member with SHA-256 `a89886665765362eb77e0f8e26602c924520041d1711b2eedc136434fe4d01ab`.

## Genuine WPF source

The body, private metadata, and assignment-order authority is public MIT dotnet/wpf tag `v10.0.13`, commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. The reviewed source archive is 20,720,666 bytes with SHA-256 `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac`.

The original archive member `src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/CalendarDateChangedEventArgs.cs` hashes to `b2217d454399f0f66e533f844303dffceba4c7e595ce7343563452bf11c2138f`. The original repository-root `LICENSE.TXT` hashes to `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b`. The retained copies are separately bound by `SHA256SUMS.txt`.

`PresentationFramework.ref-excerpt.txt` transcribes the `CalendarDateChangedEventArgs` declaration from the generated 10.0.13 REF C# authority. Its internal parameterless constructor is a body-free reference placeholder. Public REF rows establish the PresentationFramework owner, `RoutedEventArgs` base, public nonsealed class shape, two `Nullable<DateTime>` getter properties, and absence of a public constructor. Genuine source and runtime metadata establish the internal constructor, private setters, backing fields, compiler-generated attributes, and Removed-then-Added assignment order.

The repository API worklist records four public declaration rows for this type and marks it absent at the original selection base. Final candidate verification remains independent of this expected record.
