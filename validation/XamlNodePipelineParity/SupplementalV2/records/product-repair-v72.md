# Authoritative source repair v72

After root promotion, product sources in `src/RPF.System.Xaml` are authoritative. The original four drafts and their hashes remain historical and unchanged. `product-sources-v72.sha256` pins the repaired six-file cohort from repository root.

The former `XamlNodeBuffer.cs` is split into `XamlBufferNode.cs`, `XamlBufferWriter.cs`, and `XamlBufferReader.cs`. The abstract reader initializes a readonly schema-context field directly. Its protected state, payload selection, and line behavior are unchanged. The private writer append accepts its immutable node by `in` reference; the receiving delegate still takes a value.

Public list/queue writer getters now read explicit readonly fields, preserving canonical accessor metadata. Switch sections have braces; collection construction uses target typing; append and seek branches use early returns. The list index setter delegates to a private seek method and retains its bounds/disposal error order.

Narrow suppressions identify observed canonical exceptions (`NotImplementedException` for unknown writer nodes and `IndexOutOfRangeException` for invalid list indices), the canonical `XamlNodeQueue` type name, and equality for the internal transport-only struct, which is never compared, hashed, or boxed. Existing collection ownership suppressions are formatted across lines. No blanket analyzer setting changed.

All six source files satisfy the 200-character line bound by direct inspection. No product build or test was performed during this repair; root owns the next complete-module analyzer pass, actual-DLL parity, and per-file coverage acceptance. The frozen genuine callers and oracle observations are unchanged.
