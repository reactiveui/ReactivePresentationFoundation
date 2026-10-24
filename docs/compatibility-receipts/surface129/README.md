# CollectionView external surface and Culture metadata

The RPF projection helpers `ViewItems` and `PublishProjection` are now private
protected. Same-assembly derived views retain their implementation hooks without
adding protected APIs to the external WPF surface. `Culture` carries WPF's exact
`CultureInfoIetfLanguageTagConverter` type-converter attribute; tests exercise
conversion as well as metadata visibility.

Authority: .NET WindowsDesktop 10.0.13 `CollectionView` reference metadata and
dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`.
This receipt covers API visibility and conversion metadata, not all behavioral
contracts of CollectionView or the full WPF API.

Linux x64 net10.0 strict framework/test builds passed with zero warnings/errors.
Two new surface cases passed within the 45-case focused cohort. The shared
regression cohort passed 1,679 core cases and 19 isolated implicit-style cases
(1,698 unique total, zero failures/skips); focused cases are included.
Process isolation follows the documented retained throwing-fixture limitation
in currency123. No new analyzer suppressions were introduced.
