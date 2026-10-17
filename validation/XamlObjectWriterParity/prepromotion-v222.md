# ObjectWriter draft prepromotion review — v222

Static review only. Root owns actual promotion, builds, analyzer validation, raw metadata comparison, frozen-caller execution and coverage. This review changed only the 14 writer implementation drafts, their source manifest and this note. It did not edit actual `src`, the frozen settings draft, interface draft, exception integration patch, canonical specification, corpus or harness, and did not build or execute product code or tests. No Python or JavaScript editing script was used.

## Reviewed behavior

The existing completion ordering is retained. In a root without pending fixups, `EndInitialization` and `OnAfterEndInit` run before final `_result` publication. The retained public observations `failure.end` and `failure.AfterEnd` both preserve scalar `alpha`. For a root with pending fixups, early publication precedes `ResolveFixups(true)`; `graph.unresolved.False` consequently exposes the partially completed root and throws before root EndInit. These two cases must remain distinct.

The existing `createdAtEnd` path is retained. An empty `NullExtension` constructed at EndObject receives AfterBegin, BeforeProperties, AfterProperties and AfterEnd callbacks in that order, as observed by `graph.null.False`. Text initialization sets `Created` earlier and continues to bypass construction callbacks. Retrieved collection frames keep their separate completion behavior.

No unobserved ambient-history, deferred-loader, fixup-token or namespace behavior was added. The existing limitations in `Implementation-HANDOFF.md` remain in effect; this static pass does not establish parity or coverage.

## Draft corrections

- Added documentation required by the repository's explicit private/internal/partial documentation settings, using existing `XamlXmlWriter` and `XamlObjectGraph` conventions and `inheritdoc` for service implementations.
- Expanded collapsed explicit public getters without replacing them with synthesized accessors. Added the existing-style SST1420 suppression only to Result, where canonical accessor metadata requires the explicit getter.
- Added the two established override-parameter suppressions, CA1725 and SST1318, independently to WriteStartObject and WriteStartMember. Their canonical parameter names differ from the canonical base names; the current XamlXmlWriter uses this same pattern.
- Removed the redundant IServiceProvider base entry from WriterServiceProvider: ITypeDescriptorContext already inherits it. GetService and runtime interface availability remain intact.
- Removed the unused private CreateEventHandler frame parameter. It was never read and no public signature changed.
- Removed an unreachable dictionary-key branch: for a non-null key and destination `typeof(object)`, the preceding `type.IsInstanceOfType(key)` already returns the key; null keys return earlier too. PreferUnconvertedDictionaryKeys behavior for the current conversion algorithm is unchanged. This removes unreachable executable coverage work without adding branches or excluding source.
- Parenthesized the nested conditional in name-scope fallback, used the current from-end index syntax, and wrapped the previously oversized construction-directive predicate/service base list.

No broad suppression, project override, analyzer exclusion, no-op placeholder exception, new executable helper or fixture-specific branch was added. Only the metadata-preserving Result and canonical override-name suppressions were added. Root's actual analyzer run can still reveal diagnostics that static review cannot prove.

## Typed line-coordinate integration and root recipe

`XamlObjectWriter.Errors.cs` still calls the strongly typed internal `XamlException.SetLineInfo(int, int)`. The unchanged prepared patch matches the current actual XamlException context: the explicit LinePosition getter/setter is immediately followed by Message documentation. It assigns existing `_lineNumber` and `_linePosition` fields and adds no public/protected member. The inspected actual XamlException source SHA256 was `209c67358375dd9914024bdbb9e182ccdb595af58117df5c93a99fe594609a6c`; recheck current context at root integration if the ambient work changed it.

After the ambient source freeze ends, root can perform the coordinated promotion:

```bash
cd /workspace/ReactivePresentationFoundation
sha256sum -c validation/XamlObjectWriterParity/ProductDraft.sha256
cp validation/XamlObjectWriterParity/ProductDraft/*.cs src/RPF.System.Xaml/
```

Then apply `validation/XamlObjectWriterParity/XamlException-LineInfo.DRAFT.patch` with the patch tool that accepts its `*** Begin Patch` format. In an isolated checkout, retarget its single absolute Update File path to that checkout's `src/RPF.System.Xaml/XamlException.cs`. Do not promote the writer without the helper. Do not replace ambient/access or duplicate-exception owners: retain their coordinated actual contracts and physical System.Windows.Extensions ownership/forwarder. Promote the independently owned Services draft according to its own manifest and handoff; this note pins only ObjectWriter inputs.

Root must build the actual products with configured analyzers, inspect exact public/protected metadata, create a fresh actual actor/dependency closure, and run the unchanged `validation/XamlObjectWriterActualV198/READY.md` recipe. Preserve all 200 rows, 110 successes and 90 expected failures, exact recursive exception comparison and at least 98% executable-line and branch coverage globally and for every complete owner file plus SetLineInfo. No coverage claim follows from static review. Keep outputs outside guarded trees and use unused execution paths.

## Original and final SHA256 pins

Paths below are relative to `validation/XamlObjectWriterParity/`. The source manifest remains repository-relative. Its final SHA256 is `7d573711a13b6c5d801fc5b95ec5ce8c29ab386430407c1fd949dedcacdc57be`.

| File | Original SHA256 | Final SHA256 |
| --- | --- | --- |
| ProductDraft/IXamlObjectWriterFactory.cs | f99e9dbf57a7c72fdcbdeea1be31212bdb678c1e5d45c962c96a9848529d5af0 | f99e9dbf57a7c72fdcbdeea1be31212bdb678c1e5d45c962c96a9848529d5af0 |
| ProductDraft/XamlObjectWriter.Ambient.cs | 2cca83380e2ee9183a38e4e5c42a73402ca3c20447068e9ec020b13b799b9ec5 | c7ff7eca4ba62b5a51cd4512ddcf2f9599904150c36d205204dbc51df545a75e |
| ProductDraft/XamlObjectWriter.Completion.cs | b23fe2d5b805ea2dc47e5a650b630ac9fbefe408bb01fe4e4ddb668533cb8529 | 13153c0b457c1ee290379074acfd4e2f00d8380c49c4cd1724f0be33349ffe21 |
| ProductDraft/XamlObjectWriter.Construction.cs | d568668a0b2acf0c84798062a54e38e13018c01bea022db85af7de31c33c6e4f | 10c66da1f6d9d8d244747624d3dd21b9c2396d659fcfda720bdde3b3867cfbfc |
| ProductDraft/XamlObjectWriter.Directives.cs | 7fd0f573be00419dccbf74c5c3be05d87f3dd06b628e09985594ff4ede43558b | 681322bd5abc86a1dd8b0a8c337a7c9a4b4ae7b20f6c2f8cb571c1bcc1b2045e |
| ProductDraft/XamlObjectWriter.Errors.cs | 4cc9c67e341595c28271a4366cb0ba3be97bee727467fa2af86df2ae3a34a515 | 2f56c2631edfee89f35cfbb1be0633eef04b2767fa6581f42319e0db5c53e127 |
| ProductDraft/XamlObjectWriter.Frames.cs | 731ffa45522437af78f8be09dba00212fce58aabeed9c3488801008c1b9e0ab6 | 9990b10d40cc4df94ff6d666838071a5220d2933c0b59e4b67b3e5a78f24ca9f |
| ProductDraft/XamlObjectWriter.Hooks.cs | be455271a7bececa81791f3120353ca730315c1c520206bc865600b4a6ea5adc | 3b16df24caefce83df49e3bb6782889cf9b04d06aa8ab96e6e37433037944eff |
| ProductDraft/XamlObjectWriter.Members.cs | 58d501bd3efbdfdc0b731bf08c92ff152ceee87adf0c15e894b1bb8229c2c306 | 4b7499c3737ab3de347ae1d7397d9e99d64359f85c8334f5ebb7fc28311a7b7d |
| ProductDraft/XamlObjectWriter.Names.cs | 9a476222e179408ced6b9764e86943d97674e2fe5e0fe4193a13a64ed1fc33b6 | 141ed9f8e1757a1727bed5e3fd9da41809fe14a34f903e0860cc78903470d494 |
| ProductDraft/XamlObjectWriter.Nodes.cs | f5cf4b545661a0168e2cd8c67d2859792424487756d00bdb75463e06f276c6b2 | 4981a87da5144d5059bfbca19895d40ecdc36c3deaeb38c49d6eec9b9368f6ac |
| ProductDraft/XamlObjectWriter.ServiceNames.cs | aad51da0c1e256804148b3a75819df35b7d449c29f6a00fea98757e05c66e11f | fa14ad31929d9f8db3af004d4d529fbc22cc1f163ed65a37bddcff4da454fbee |
| ProductDraft/XamlObjectWriter.Services.cs | a3caab86bc95466fb7ab1beb2961a5686e9577f67f1b09b01a8ce3c191e9c744 | f4708e27a528156960e401409a4305816a623854246b1cdd1bdbc001c44ab2f3 |
| ProductDraft/XamlObjectWriter.Values.cs | e903a6bd748299d653d0e7635ea821fb6b01a10e7175e0ed698621e23787d552 | 5de5dd24f16a8eea8b7dc809965f9523ba9f68016a1ae833e2fb7cb0fe68d35f |
| ProductDraft/XamlObjectWriter.cs | 60b491be277a3f9dc848339b88ee3662c4bfb37c5caeccf5aff6ca4fe855b34a | 9a902fa464c25ce1ffbfbd0b6af1bdfe6ba45eb21c4078db7706bad7dd624107 |
| ProductDraft/XamlObjectWriterSettings.cs | f3b62bf3a2c2e9741016071bab4b3f0f231f18db46112ec23e9868957169f061 | f3b62bf3a2c2e9741016071bab4b3f0f231f18db46112ec23e9868957169f061 |
| XamlException-LineInfo.DRAFT.patch | 19747dcea196f1511d3035ef7c6fdb7a9bf3073a0a9d358397fc5752798a741d | 19747dcea196f1511d3035ef7c6fdb7a9bf3073a0a9d358397fc5752798a741d |
