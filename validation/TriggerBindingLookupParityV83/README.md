# Used lexical binding lookups

This follows the lexical lookup added for Condition/DataTrigger binding objects
in section 80. Unconditionally emitting its local function also emitted CS8321
for bindings with no resource-consuming options. That warning can break an
application which treats compiler warnings as errors after SDK migration.

The compiler now passes a unique internal NUL-delimited lookup marker through
binding emission, then checks the returned expression and newly generated statement
segment. A helper is declared only when the lookup was consumed. All markers are
replaced before final output. Valid XML cannot contain NUL and quoted user text
escapes controls, so resource-shaped strings do not falsely count as code usage.
Repeated references share a single function; nested comparisons have distinct
identifiers. Dictionary-only lookup output and actual lexical lookup order remain
unchanged. No warning suppression or artificial runtime delegate is introduced.

Fourteen focused compiler cases cover used/unused lookups, resource-like literals,
validation-rule-only resources, repeated references and marker removal. Six new
generated consumers cover attribute Binding, object Binding and object MultiBinding
under both trigger owners. Aggregate fixtures provide nonempty StringFormat to
satisfy their runtime definition contract without consuming resources. The entire
24-case generated-consumer class now treats CS8321 as a compiler error.

All 166 selected SDK cases pass in twelve groups on Linux x64. Compiler and SDK-test
strict builds report zero warnings/errors. See [receipts](../../docs/compatibility-receipts/lexical83/README.md).
This is a generated-code correction; remaining binding, trigger and full WPF API
parity gaps remain open.
