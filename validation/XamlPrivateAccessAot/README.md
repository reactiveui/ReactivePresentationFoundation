# XAML private-access type lookup

The focused fixture checks exact assembly and nested-type identity with the private-access reflection fallback disabled.
Register a type with `RPF.XamlPrivateAccessTypeRegistry.Register(typeof(T))` before elevated writer access needs it,
and set `RPF.XamlPrivateAccessReflectionFallbackEnabled` to `false` at publish time for registered-only lookup.
The ordinary default retains the existing WPF-compatible reflection behavior, including in a trimmed application unless
the application explicitly disables the switch at publish time. The fallback uses assembly reflection and is not safe to
assume compatible with trimming: named types and their required members may have been removed. Registration covers a type in its declaring assembly;
forwarded private-access types are not supported by this registered-only path. Preserving the type identity alone
does not preserve the private constructors, methods or properties needed for invocation.
Collectible registered types are held weakly and must remain alive while used. A live conflicting registration or
a retired collectible name cannot be replaced, preventing a later type from taking over an existing access name.
Noncanonical generic type-name spellings are not supported by this registered-only lookup.

The companion `XamlPrivateAccessManaged` fixture exercises actual writer authorization under registered-only
lookup, including an exact grant and rejected grants. Neither fixture establishes full writer Native AOT support.
