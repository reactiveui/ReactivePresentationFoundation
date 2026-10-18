# Validation results

System.Windows.Controls.ValidationResult is a public, unsealed result container in PresentationFramework. Its constructor stores isValid and errorContent unchanged. A successful result may carry a payload; an unsuccessful result may have null content. Getter-only properties do not parse or normalize either argument.

ValidationResult.ValidResult returns one shared successful result with null content. A new ValidationResult(true, null) creates a separate object that compares equal to it.

Base equality compares validity and **payload reference identity**, without calling the payload's Equals. Equal-valued distinct strings or boxes can produce unequal results. Sharing a payload preserves equality when validity also matches.

The == and != operators delegate to Object.Equals: two nulls compare equal, one null compares unequal to a nonnull result, and the same-instance shortcut and virtual left-operand dispatch are preserved. Base equality accepts subclasses with matching stored state; overridden equality can change comparisons, including symmetry.

Hashing invokes the payload's virtual GetHashCode, although equality uses identity. The formula is IsValid.GetHashCode() XOR (ErrorContent ?? int.MinValue).GetHashCode(). Null contributes int.MinValue: unsuccessful/null hashes to int.MinValue, successful/null to int.MinValue XOR 1. Different payloads can collide, payload hash exceptions propagate, and mutable payload hashes can change a result's hash.

The pinned WPF 10.0.13 contract has nullable-oblivious signatures allowing null content. Actual private-cohort metadata passes exact genuine REF and RUNTIME comparison; eleven focused test methods and whole-file **14/14 executable lines, 8/8 branches** passed. Bounded observations also matched genuine managed implementation IL executed on Linux, comparing process-dependent hashes only through equal-hash relationships.

The [dated dossier](validation/validation-result-2026-10-18/README.md) records fresh bounded oracle replay, strict integrated build 3060 with zero warnings/errors and eleven passing integrated cases 3063. External main `490c2267` supplies ValidationRule and binding integration; this section does not validate that broader integration, error UI or controls. The pinned shared archive passed independent extraction review 3073; Publication is recorded in Git history. No Windows execution, native behavior or full WPF parity is established.
