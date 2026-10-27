# Inherited CollectionView parameter names (api344)

CollectionView.OnPropertyChanged now names its parameter e, and the three-argument SetCurrent overload names its third parameter count, matching native WPF. These names are source-call contracts for subclasses using named arguments. Implementations and notification behavior are unchanged. The canonical ItemCollection reflection test checks the inherited names too.

The rebuilt api340 C# structural fixture has no missing or changed native declared/inherited member signature lines for ItemCollection. The sole extra signature is RPF's protected IsRefreshDeferred property, an addition permitted by the user's contract requirement. This comparison does not establish complete attribute metadata, runtime or whole-framework parity.

Both checked-in snapshots have normalized SHA256 BD0D09D00CAFC8CE40301449DCE7394C81B2CD546E716298044DDD3423FF70E3. Replay with api340's isolated project and current Release DLLs.

The remote TUnit1.76.28 dependency update239e932aa was merged without rewriting history. Final Release presentation and Skia builds against that update have zero warnings/errors on net10/net11. Each runtime passes6,114 presentation tests with the same retained symlink-privilege failure1 and native-dialog skip1 (6,116 total), and all408 Skia tests. MTP inspected final CollectionView.cs coverage by file (seven missed lines and five partially covered branch sites); its method lookup did not resolve OnPropertyChanged. Test logs and TRX/Cobertura are under C:/Temp/rpf-api344-*; builds are rpf-api344-build.log and rpf-api344-skia-build.log.

The previous migration receiptapi343 remains historical evidence. Its two inherited parameter-name follow-ups are resolved here. Underlying ListCollectionView live shaping/item metadata, annotation audit, cached-local-view notification differences and full nativeAOT/WPF parity remain open.
