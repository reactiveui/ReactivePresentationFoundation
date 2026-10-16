# Node pipeline draft handoff

The four complete C# product drafts are held in `../ProductDraft`: `XamlWriter.cs`, `XamlNodeList.cs`, `XamlNodeQueue.cs`, and internal `XamlNodeBuffer.cs`. They are not promoted to `src`. Validation props exclude drafts and retained guidance from default compile globs. No product build, existing test, product coverage, commit, or push was performed by this implementation slice.

The root should compose the drafts with the real immutable `artifacts/xaml-schema-composed-v61/actor` cohort and compile with the repository's normal analyzer settings. The real cohort supplies `XamlReader`, `XamlSubreader`, schema context, payload types, interfaces, and exceptions. No public base or schema placeholder is supplied by this slice. Root acceptance remains actual DLL metadata/parity plus at least 98% line and branch coverage **for each of all four new files from one unfiltered report**.

## Frozen callers

The unchanged v1 capsule contains 93 observations. This v2 capsule contains those same 93 observations and 26 additional observations, all from a genuine 10.0.12 execution of the caller compiled against the genuine 10.0.13 reference assembly. The original 93 values were compared structurally and are equal. The reference assembly was used only for compilation; no reference assembly was executed. Both fixture classes expose public `Run()` methods under `Rpf.Xaml.NodePipelineParity`.

Use the frozen `records/frozen-caller/OracleV2.dll.gz` and `.pdb.gz`, with their retained deps and runtime configuration, for actual-DLL parity and coverage. Extract into a new root-owned runner directory, supply the actual `System.Xaml.dll` and its actual dependencies, then execute the frozen caller. Compare the entire output to `records/oracle-10.0.12.json`. Do not rebuild the canonical caller against product sources. SHA-256 manifests and `oracle-runtime-identity.json` pin the caller, sources, genuine runtime, and public MIT guidance.

## Focused behavior and path map

| Implementation region | Fixture evidence |
| --- | --- |
| Writer constructor, current-node dispatch, unknown enum, null, getter failures and one-getter access | v1 `writer.node.*` |
| Base writer close, explicit disposal, derived disposal true/false, repeated disposal and thrown override | v1 `writer.dispose*` |
| All buffer writer methods, null and reference payloads, malformed sequences, closed writes and EOF once | v1 `{list,queue}.all.nodes`, `.null.nodes`, `.reference.identity`, `.invalid.order`, `.closed.write.*`, `.writer.close.twice` |
| Line consumer before/after closure | v1 `{list,queue}.lineinfo`; v2 `{list,queue}.closed.consumer.properties` |
| List construction, null/negative precedence, capacity, read-mode guard and clear writer ownership | v1 `list.ctor.*`, `.capacity.*`, `.empty.*`, `.clear.*` |
| Independent list reader positions and captured count | v1 `list.ownership`, `.index.*`, `.clear.reader`, `.clear.rewrite.stale.reader` |
| Index bounds, reset, seek, raw line indices, disposal error order and trailing lines | v1 `list.index.*`; v2 `list.closed.index.error.order`, `.index.trailing.lines` |
| Queue cache, count, EOF sentinel, empty reads, live append and reader/writer ownership | v1 `queue.empty.live`, `.counts`, `.append.after.empty.eof`, `.interleave`, `.reader.close.writer.live` |
| Initial/payload/EOF/closed properties and typed payload selection | v1 all drains and `{list,queue}.reader.close` |
| Queue line flags before/after reader creation, line-only EOF, retained EOF coordinates | v1 `{list,queue}.lineinfo*`, `queue.lineinfo.late`, `.lineinfo.empty`; v2 `.trailing.lines`, `queue.closed.reader.line.flag` |
| List EOF coordinate reset, line availability after clear | v1 `list.lineinfo.only`; v2 `list.trailing.lines`, `.clear.retains.line.flag` |
| Real inherited Skip and subtree integration, current source ownership, early subtree close | v2 `{list,queue}.skip.*`, `.subtree.*` |
| Real reader-to-writer node copying | v2 `{list,queue}.write.node.copy` |

V2 state tuples use the same 13 positions as v1. Drains are bounded to 32 reads. The inherited skip/subtree fixture contains nested object/member nodes, an existing-object node, and a trailing scalar. It reports canonical behavior even where that behavior is permissive or surprising; no validity checks are added to storage.

## Boundaries

All 119 observations ran on the genuine runtime without a native API block. No unsupported operation is masked by a stub, expected-failure substitution, or omitted observation. This buffer cohort does not implement XML, object readers/writers, XamlServices, or WPF native rendering. Public MIT guidance is retained with exact URLs, a license copy, and hashes. Private Microsoft IL was not inspected or copied. Consumer documentation is intentionally left for the root's post-acceptance documentation task.
