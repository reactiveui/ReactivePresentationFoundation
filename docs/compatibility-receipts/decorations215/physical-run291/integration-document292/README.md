# Physical Run/document integration

The live document and the dependency-property pipeline now compose actual physical removal/insertion operations with one typed reactive notification lifetime. Native metadata callbacks still execute immediately for each physical operation. Typed observers flush after final physical content and layout invalidation, before the document publishes its batched revision. Live pointers are prepared only for real physical mutations; speculative whole-replacement pointer movement was removed.

The Core transaction uses exact property identities, keeps actual storage acceptance and synchronous equality callbacks intact, coalesces first prior/latest accepted values, and releases its transaction before observer reentry or failure. Its owner-thread disposal check does not consume the lifetime when disposal is rejected on another thread. Acquisition neither reads nor projects values. Public/protected APIs were not added.

For unread deferred old values, WindowsBase selectively projects the internal raw old identity only when matching typed observers demand a previous value. The projection does not install a cache entry. Authority is rechecked after projection/validation, and the actual cached storage identity is recaptured immediately before acceptance. Physical pointer edits separately capture a known prior aggregate before mutation when demanded; ordinary cached snapshot values remain authoritative. This keeps failed-child defaults and cached versus unread retained-shell histories distinct.

Whole-document rich import now copies actual embedded content rather than history placeholders and preserves effective formatting on copied top-level blocks. HTML export writes its synthetic document root as a body element, preserving document-root formatting without adding a semantic nested section on each round trip.

Verification uses fresh Release products and direct TUnit/Microsoft.Testing.Platform execution. The available Mtpunittestmcp server exposes coverage inspection only; the parent inspects the fresh Cobertura reports through that server.

- Core net10.0: strict build, zero warnings/errors; 61 passed, zero failed/skipped. Final evidence: core-build-net10.txt, core-tests-net10-final.txt and core-results-net10-final/61d76701-6476-4938-952b-0b1de6f46cbe.cobertura.xml.
- Core net11.0: strict build, zero warnings/errors; 61 passed, zero failed/skipped. Final evidence: core-build-net11-final.txt, core-tests-net11-final.txt and core-results-net11-final/e256dd56-cb50-434c-a557-7af0d4256a6e.cobertura.xml.
- Presentation net10.0: strict build, zero warnings/errors; 5,788 passed, zero failed, one existing Linux-only GTK/native-dialog skip on Windows; 5,789 total. Evidence: pf-build-net10-composed.txt, pf-tests-net10-composed.txt and pf-results-net10-composed/2e71ad1c-02ce-42ec-9f52-58be7646f9cb.cobertura.xml.
- Presentation net11.0: strict build, zero warnings/errors; 5,788 passed, zero failed, one existing Linux-only GTK/native-dialog skip on Windows; 5,789 total. Evidence: pf-build-net11-composed.txt, pf-tests-net11-composed.txt and pf-results-net11-composed/91f5162d-5e96-45de-a9ab-c95bbbc6b730.cobertura.xml.

Ten new Core cases cover nested exact-property coalescing, unrelated immediate properties, observer reentry, disposed subscriptions, net-unchanged transactions, observer exceptions, acquisition without callbacks, empty transactions, reentrant/throwing equality, projected notification history without cache seeding, and rejected off-thread disposal followed by successful owner-thread completion. Three new Presentation cases cover unread pointer history and cached/unread retained-parent history, including the failed new child's genuine default prior value.

final-identities-net10.json and final-identities-net11.json record all changed integration sources and the relevant product/test artifacts. For each TFM, the producer Core DLL matches both Core and Presentation test consumers; WindowsBase, PresentationCore and PresentationFramework producer DLLs match the Presentation test consumers.

This receipt establishes these Windows managed suites only. Parent-owned independent oracle, Linux, complete canonical pipeline and NativeAOT results must be recorded separately. Earlier logs in this directory are diagnostic intermediate runs; only the final Core and composed Presentation runs above establish this integration result.

Parent evidence consolidation: expanded integration Cobertura reports have been losslessly moved into ../integration-coverage292.zip, retaining their original relative paths and a per-member SHA256 manifest. The archive was completely read back and verified before removing the untracked expanded XML copies. integration-coverage292.json records archive/expanded sizes and its SHA256. Refer to archive members for the coverage paths named above; no coverage was discarded.

Raw text logs are retained under their original relative paths in ../integration-logs292.zip (inventory: ../integration-logs292.json). Each archive member was read back and hash-verified before removing its untracked expanded copy.

Full HTML and TUnit JSON reports are retained under their original relative paths in ../integration-reports292.tar.xz (inventory: ../integration-reports292.json), with complete per-member readback verification.
