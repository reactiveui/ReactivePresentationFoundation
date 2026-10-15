# Resource value hook example

`dotnet run --project validation/ResourceDictionaryValueHooks/Example -c Release -p:RpfRuntimeDirectory=/absolute/path/to/staged/runtime` runs a real derived dictionary and TextBlock DynamicResource consumer. Stage the six managed runtime families together first. The output must show Day palette followed by Night palette without changing the stored dictionary entry, at least two actual hook requests, `passed=True`, and exit 0. This is a portable API/lifecycle example; it does not open a native window or certify pixel output.

The C# example uses ordinary WPF APIs and the canonical protected override. No application migration is required for this hook. See `docs/resource-dictionary-value-hooks.md` for the current cache/invocation policy, the independent merged-collection binary ABI limitation and remaining native validation.
