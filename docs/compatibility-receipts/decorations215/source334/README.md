# Applied ItemsSource mode and retained view state (source334)

Separates applied source mode from nullable source identity. A real nonnull-to-bound-null metadata transition retains read-only/fixed-size source mode without creating a local view. An unchanged initial null binding, or clearing an already-null binding, does not manufacture a metadata transition. An unbound nonnull-to-null transition restores direct items. Native no-view defaults, mutation rejection ordering, nullable culture, deferred content access and editable-operation errors are retained.

Owner sort/group collections retain identity through view replacement. Owner edits propagate to the active view; external view edits propagate back and make incoming replacement descriptors authoritative. Pending filters apply when nonnull; an explicit null filter does not erase an incoming view's existing predicate. Owner refresh deferrals survive absent and replaced views. Weak currency/descriptor subscriptions follow actual view identity. Public Remove now returns void, matching WPF; nonnative public IsReadOnly is removed in favor of IList.IsReadOnly. Existing tests calling these APIs were migrated without removing their scenarios. CollectionView.Count rejects deferred access and the generated dispatcher error matches native wording.

Each probe directory contains one C# source and separate Windows WPF/RPF projects targeting net10/net11. Checkout-specific assembly references are recorded in Rpf.csproj. Build/run Release with separate project outputs. No window is shown. Outputs are normalized to UTF-8 LF, including embedded exception line endings. Four outputs per passing program match:

| Program | Physical lines | SHA256 of normalized output |
| --- | ---: | --- |
| parity | 32 | 2D14F0FB0BFE89CE697288668A059AB8CC78091B6BB7BD42E9909F924D22F81A |
| edge | 13 | 0FC652B74C47CBA8629FF4738C343474202CD78058CADACCF7009161A124A968 |
| failure | 7 | 4F43204BB39091793C488B6F2EED4CC7FFB6022478CA614D954C021BA64D91FE |
| thread | 4 | E2FE5AA99B364C160C82B7CEB7EE0660EED42A7F08347FC912F9AF4D49E00374 |

Failure controls preserve native behavior: failed shaping leaves an ordinary replacement view deferred, whereas a replacement during owner deferral releases the failed view on the next replacement. The foreign-thread control checks native absent-view fast paths and failed token completion. The mirror probe's first five rows match, including two-way descriptor edits and replacement adoption. Its last three currency rows deliberately retain a mismatch: native attachment emits an extra CurrentChanging/CurrentChanged pair. This probe is diagnostic, not a fully passing acceptance claim.

Fresh final Presentation Release build: zero warnings/errors with SDK11.0.100-rc.3.26522.148 and CustomAfterMicrosoftCommonProps=C:/Temp/rpf-owner329-portable-after.props preserving nearest project props. TUnit DLL execution uses --coverage --coverage-output-format cobertura --report-trx --results-directory C:/Temp/rpf-source334-mirror-<TFM>-results. Each framework: 6081 total, 6079 passing, one retained SymbolicLinksRespectDereferenceOption failure because the host lacks symlink privilege, one expected native-dialog skip. All15 new source-mode cases pass. MTP inspected the final net10 Cobertura report: ItemCollection root file273/322 lines and142/231 branches; coverage is partial and does not imply complete view-state coverage.

Before the final descriptor-direction correction, the seven-module Release matrix built with zero warnings/errors. Per framework: Presentation6078 passing plus the same failure/skip; WindowsBase1094, Media119, Platform120, Skia408, SDK855 passing; Linux.AtSpi42 passing and4 skips. These consumer results precede the final two-line shaping correction and added regression; the final Presentation build, full dual-framework run and all five RPF probes were rerun afterward.

Remaining: native currency refresh/attachment event ordering; ItemCollection's actual CollectionView base and remaining interface/declaration differences; local insertion/filter and reentrant HasItems behavior; other CollectionView deferred guards; generator/template and host lifecycle, tree walkers/layout, platform and native AOT cohorts. This increment does not establish full ItemCollection, WPF API, behavior or native AOT parity. No suppressions or regression removals were added.
