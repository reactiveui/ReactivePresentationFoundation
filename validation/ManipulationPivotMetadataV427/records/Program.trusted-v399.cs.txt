using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

return Gate.Run(args);

internal static class Gate
{
    internal const string WriterScopeHash = "f17a69141788c91854443de48b37c2a3ba89ee51273a654b68cd1c8bbf3fa83c";
    internal const string CanonicalPeHash = "fa0996b72be0c7f2359f4e44105cef4fc8254d65c1360bb9f53052440d5b9c55";
    // Root must extract the canonical JSON, inspect it, pin its SHA256, and rebuild.
    internal const string CanonicalJsonHash = "e6e13c99fb79b2b972edf729fac53876d9c041a4ee6109d5746e60d29a62aaab";
    const string MappingEngineVersion = "v315-declaring-type-context";
    const string TrustedEngineFileHash = "94494d02925f9883646ea9b779636e65fcdd6c07854626128f8d368cd1d78cab";
    const string MappingEngineHash = "a176dd4a5277dd9887d450e4f0ef2549d6feae2bb6959b295bb351dad6d0f019";
    const string FrozenInventoryHash = "2844dfdc7e7577044c0fccbc1e84a2bf229ecf840f1d00fb00656624bd9cec14";
    const string FrozenOwnerHash = "8b02dc6318dc0d2711d5a449de2ac41fa7f0353a1300dffe31bdd64b60cfa555";
    const string Profile = "inertia-behaviors";
    const string ScopeHash = WriterScopeHash;
    const string Owner = "System.Windows.Input.Manipulations";
    static readonly (string Type, int Rows)[] Inventory = [("System.Windows.Input.Manipulations.InertiaParameters2D", 0), ("System.Windows.Input.Manipulations.InertiaExpansionBehavior2D", 19), ("System.Windows.Input.Manipulations.InertiaRotationBehavior2D", 10), ("System.Windows.Input.Manipulations.InertiaTranslationBehavior2D", 13)];
    static readonly string[] ControlNames = [
        "assembly-name",
        "assembly-version",
        "assembly-token",
        "assembly-culture",
        "assembly-flags",
        "assembly-content-type",
        "assembly-public-key",
        "reference-name",
        "reference-version",
        "reference-culture",
        "reference-public-key-token",
        "reference-flags",
        "reference-content-type",
        "reference-type-name",
        "type-0-flags",
        "type-0-base-name",
        "type-0-raw-base-name",
        "type-0-arity",
        "type-0-interface",
        "type-0-raw-interface",
        "type-0-explicit-method",
        "type-0-interface-mapping",
        "type-0-readonly-attribute",
        "type-0-attribute",
        "type-0-raw-attribute-constructor",
        "type-0-extra-public-constructor",
        "type-0-extra-protected-constructor",
        "type-0-missing-row",
        "type-0-duplicate-row",
        "type-1-flags",
        "type-1-base-name",
        "type-1-raw-base-name",
        "type-1-arity",
        "type-1-interface",
        "type-1-raw-interface",
        "type-1-explicit-method",
        "type-1-interface-mapping",
        "type-1-readonly-attribute",
        "type-1-attribute",
        "type-1-raw-attribute-constructor",
        "type-1-extra-public-constructor",
        "type-1-extra-protected-constructor",
        "type-1-missing-row",
        "type-1-duplicate-row",
        "type-1-missing-method",
        "type-1-duplicate-method",
        "type-1-missing-property",
        "type-1-duplicate-property",
        "type-1-constructor-flags",
        "type-1-constructor-implementation",
        "type-1-constructor-calling-convention",
        "type-1-constructor-extra-parameter",
        "type-1-constructor-attribute",
        "type-1-raw-constructor-header",
        "type-1-raw-constructor-parameter-count",
        "type-1-raw-constructor-return",
        "type-1-raw-constructor-attribute-constructor",
        "property-1-DesiredDeceleration-name",
        "property-1-DesiredDeceleration-type",
        "property-1-DesiredDeceleration-flags",
        "property-1-DesiredDeceleration-getter-null",
        "property-1-DesiredDeceleration-setter-null",
        "property-1-DesiredDeceleration-getter-association",
        "property-1-DesiredDeceleration-setter-association",
        "property-1-DesiredDeceleration-attribute",
        "property-1-DesiredDeceleration-readonly-attribute",
        "property-1-DesiredDeceleration-nullability",
        "property-1-DesiredDeceleration-raw-name",
        "property-1-DesiredDeceleration-raw-type",
        "property-1-DesiredDeceleration-raw-header",
        "property-1-DesiredDeceleration-raw-attribute-constructor",
        "property-1-DesiredDeceleration-getter-name",
        "property-1-DesiredDeceleration-getter-flags",
        "property-1-DesiredDeceleration-getter-implementation",
        "property-1-DesiredDeceleration-getter-calling-convention",
        "property-1-DesiredDeceleration-getter-readonly-attribute",
        "property-1-DesiredDeceleration-getter-associated-readonly-attribute",
        "property-1-DesiredDeceleration-getter-attribute",
        "property-1-DesiredDeceleration-getter-return-type",
        "property-1-DesiredDeceleration-getter-return-name",
        "property-1-DesiredDeceleration-getter-return-flags",
        "property-1-DesiredDeceleration-getter-return-attribute",
        "property-1-DesiredDeceleration-getter-return-required-modifier",
        "property-1-DesiredDeceleration-getter-return-optional-modifier",
        "property-1-DesiredDeceleration-getter-return-nullability",
        "property-1-DesiredDeceleration-getter-extra-parameter",
        "property-1-DesiredDeceleration-raw-getter-name",
        "property-1-DesiredDeceleration-raw-getter-header",
        "property-1-DesiredDeceleration-raw-getter-return",
        "property-1-DesiredDeceleration-raw-getter-attribute-constructor",
        "property-1-DesiredDeceleration-setter-name",
        "property-1-DesiredDeceleration-setter-flags",
        "property-1-DesiredDeceleration-setter-implementation",
        "property-1-DesiredDeceleration-setter-calling-convention",
        "property-1-DesiredDeceleration-setter-readonly-attribute",
        "property-1-DesiredDeceleration-setter-associated-readonly-attribute",
        "property-1-DesiredDeceleration-setter-attribute",
        "property-1-DesiredDeceleration-setter-return-type",
        "property-1-DesiredDeceleration-setter-return-attribute",
        "property-1-DesiredDeceleration-setter-value-name",
        "property-1-DesiredDeceleration-setter-value-type",
        "property-1-DesiredDeceleration-setter-value-flags",
        "property-1-DesiredDeceleration-setter-value-default",
        "property-1-DesiredDeceleration-setter-value-has-default",
        "property-1-DesiredDeceleration-setter-value-nullability",
        "property-1-DesiredDeceleration-setter-value-attribute",
        "property-1-DesiredDeceleration-setter-value-params",
        "property-1-DesiredDeceleration-setter-value-array",
        "property-1-DesiredDeceleration-setter-value-required-modifier",
        "property-1-DesiredDeceleration-setter-value-optional-modifier",
        "property-1-DesiredDeceleration-raw-setter-name",
        "property-1-DesiredDeceleration-raw-setter-header",
        "property-1-DesiredDeceleration-raw-setter-parameter-count",
        "property-1-DesiredDeceleration-raw-setter-return",
        "property-1-DesiredDeceleration-raw-setter-parameter",
        "property-1-DesiredDeceleration-raw-setter-attribute-constructor",
        "property-1-DesiredDeceleration-raw-setter-parameter-attribute-constructor",
        "property-1-DesiredExpansionX-name",
        "property-1-DesiredExpansionX-type",
        "property-1-DesiredExpansionX-flags",
        "property-1-DesiredExpansionX-getter-null",
        "property-1-DesiredExpansionX-setter-null",
        "property-1-DesiredExpansionX-getter-association",
        "property-1-DesiredExpansionX-setter-association",
        "property-1-DesiredExpansionX-attribute",
        "property-1-DesiredExpansionX-readonly-attribute",
        "property-1-DesiredExpansionX-nullability",
        "property-1-DesiredExpansionX-raw-name",
        "property-1-DesiredExpansionX-raw-type",
        "property-1-DesiredExpansionX-raw-header",
        "property-1-DesiredExpansionX-raw-attribute-constructor",
        "property-1-DesiredExpansionX-getter-name",
        "property-1-DesiredExpansionX-getter-flags",
        "property-1-DesiredExpansionX-getter-implementation",
        "property-1-DesiredExpansionX-getter-calling-convention",
        "property-1-DesiredExpansionX-getter-readonly-attribute",
        "property-1-DesiredExpansionX-getter-associated-readonly-attribute",
        "property-1-DesiredExpansionX-getter-attribute",
        "property-1-DesiredExpansionX-getter-return-type",
        "property-1-DesiredExpansionX-getter-return-name",
        "property-1-DesiredExpansionX-getter-return-flags",
        "property-1-DesiredExpansionX-getter-return-attribute",
        "property-1-DesiredExpansionX-getter-return-required-modifier",
        "property-1-DesiredExpansionX-getter-return-optional-modifier",
        "property-1-DesiredExpansionX-getter-return-nullability",
        "property-1-DesiredExpansionX-getter-extra-parameter",
        "property-1-DesiredExpansionX-raw-getter-name",
        "property-1-DesiredExpansionX-raw-getter-header",
        "property-1-DesiredExpansionX-raw-getter-return",
        "property-1-DesiredExpansionX-raw-getter-attribute-constructor",
        "property-1-DesiredExpansionX-setter-name",
        "property-1-DesiredExpansionX-setter-flags",
        "property-1-DesiredExpansionX-setter-implementation",
        "property-1-DesiredExpansionX-setter-calling-convention",
        "property-1-DesiredExpansionX-setter-readonly-attribute",
        "property-1-DesiredExpansionX-setter-associated-readonly-attribute",
        "property-1-DesiredExpansionX-setter-attribute",
        "property-1-DesiredExpansionX-setter-return-type",
        "property-1-DesiredExpansionX-setter-return-attribute",
        "property-1-DesiredExpansionX-setter-value-name",
        "property-1-DesiredExpansionX-setter-value-type",
        "property-1-DesiredExpansionX-setter-value-flags",
        "property-1-DesiredExpansionX-setter-value-default",
        "property-1-DesiredExpansionX-setter-value-has-default",
        "property-1-DesiredExpansionX-setter-value-nullability",
        "property-1-DesiredExpansionX-setter-value-attribute",
        "property-1-DesiredExpansionX-setter-value-params",
        "property-1-DesiredExpansionX-setter-value-array",
        "property-1-DesiredExpansionX-setter-value-required-modifier",
        "property-1-DesiredExpansionX-setter-value-optional-modifier",
        "property-1-DesiredExpansionX-raw-setter-name",
        "property-1-DesiredExpansionX-raw-setter-header",
        "property-1-DesiredExpansionX-raw-setter-parameter-count",
        "property-1-DesiredExpansionX-raw-setter-return",
        "property-1-DesiredExpansionX-raw-setter-parameter",
        "property-1-DesiredExpansionX-raw-setter-attribute-constructor",
        "property-1-DesiredExpansionX-raw-setter-parameter-attribute-constructor",
        "property-1-DesiredExpansionY-name",
        "property-1-DesiredExpansionY-type",
        "property-1-DesiredExpansionY-flags",
        "property-1-DesiredExpansionY-getter-null",
        "property-1-DesiredExpansionY-setter-null",
        "property-1-DesiredExpansionY-getter-association",
        "property-1-DesiredExpansionY-setter-association",
        "property-1-DesiredExpansionY-attribute",
        "property-1-DesiredExpansionY-readonly-attribute",
        "property-1-DesiredExpansionY-nullability",
        "property-1-DesiredExpansionY-raw-name",
        "property-1-DesiredExpansionY-raw-type",
        "property-1-DesiredExpansionY-raw-header",
        "property-1-DesiredExpansionY-raw-attribute-constructor",
        "property-1-DesiredExpansionY-getter-name",
        "property-1-DesiredExpansionY-getter-flags",
        "property-1-DesiredExpansionY-getter-implementation",
        "property-1-DesiredExpansionY-getter-calling-convention",
        "property-1-DesiredExpansionY-getter-readonly-attribute",
        "property-1-DesiredExpansionY-getter-associated-readonly-attribute",
        "property-1-DesiredExpansionY-getter-attribute",
        "property-1-DesiredExpansionY-getter-return-type",
        "property-1-DesiredExpansionY-getter-return-name",
        "property-1-DesiredExpansionY-getter-return-flags",
        "property-1-DesiredExpansionY-getter-return-attribute",
        "property-1-DesiredExpansionY-getter-return-required-modifier",
        "property-1-DesiredExpansionY-getter-return-optional-modifier",
        "property-1-DesiredExpansionY-getter-return-nullability",
        "property-1-DesiredExpansionY-getter-extra-parameter",
        "property-1-DesiredExpansionY-raw-getter-name",
        "property-1-DesiredExpansionY-raw-getter-header",
        "property-1-DesiredExpansionY-raw-getter-return",
        "property-1-DesiredExpansionY-raw-getter-attribute-constructor",
        "property-1-DesiredExpansionY-setter-name",
        "property-1-DesiredExpansionY-setter-flags",
        "property-1-DesiredExpansionY-setter-implementation",
        "property-1-DesiredExpansionY-setter-calling-convention",
        "property-1-DesiredExpansionY-setter-readonly-attribute",
        "property-1-DesiredExpansionY-setter-associated-readonly-attribute",
        "property-1-DesiredExpansionY-setter-attribute",
        "property-1-DesiredExpansionY-setter-return-type",
        "property-1-DesiredExpansionY-setter-return-attribute",
        "property-1-DesiredExpansionY-setter-value-name",
        "property-1-DesiredExpansionY-setter-value-type",
        "property-1-DesiredExpansionY-setter-value-flags",
        "property-1-DesiredExpansionY-setter-value-default",
        "property-1-DesiredExpansionY-setter-value-has-default",
        "property-1-DesiredExpansionY-setter-value-nullability",
        "property-1-DesiredExpansionY-setter-value-attribute",
        "property-1-DesiredExpansionY-setter-value-params",
        "property-1-DesiredExpansionY-setter-value-array",
        "property-1-DesiredExpansionY-setter-value-required-modifier",
        "property-1-DesiredExpansionY-setter-value-optional-modifier",
        "property-1-DesiredExpansionY-raw-setter-name",
        "property-1-DesiredExpansionY-raw-setter-header",
        "property-1-DesiredExpansionY-raw-setter-parameter-count",
        "property-1-DesiredExpansionY-raw-setter-return",
        "property-1-DesiredExpansionY-raw-setter-parameter",
        "property-1-DesiredExpansionY-raw-setter-attribute-constructor",
        "property-1-DesiredExpansionY-raw-setter-parameter-attribute-constructor",
        "property-1-InitialRadius-name",
        "property-1-InitialRadius-type",
        "property-1-InitialRadius-flags",
        "property-1-InitialRadius-getter-null",
        "property-1-InitialRadius-setter-null",
        "property-1-InitialRadius-getter-association",
        "property-1-InitialRadius-setter-association",
        "property-1-InitialRadius-attribute",
        "property-1-InitialRadius-readonly-attribute",
        "property-1-InitialRadius-nullability",
        "property-1-InitialRadius-raw-name",
        "property-1-InitialRadius-raw-type",
        "property-1-InitialRadius-raw-header",
        "property-1-InitialRadius-raw-attribute-constructor",
        "property-1-InitialRadius-getter-name",
        "property-1-InitialRadius-getter-flags",
        "property-1-InitialRadius-getter-implementation",
        "property-1-InitialRadius-getter-calling-convention",
        "property-1-InitialRadius-getter-readonly-attribute",
        "property-1-InitialRadius-getter-associated-readonly-attribute",
        "property-1-InitialRadius-getter-attribute",
        "property-1-InitialRadius-getter-return-type",
        "property-1-InitialRadius-getter-return-name",
        "property-1-InitialRadius-getter-return-flags",
        "property-1-InitialRadius-getter-return-attribute",
        "property-1-InitialRadius-getter-return-required-modifier",
        "property-1-InitialRadius-getter-return-optional-modifier",
        "property-1-InitialRadius-getter-return-nullability",
        "property-1-InitialRadius-getter-extra-parameter",
        "property-1-InitialRadius-raw-getter-name",
        "property-1-InitialRadius-raw-getter-header",
        "property-1-InitialRadius-raw-getter-return",
        "property-1-InitialRadius-raw-getter-attribute-constructor",
        "property-1-InitialRadius-setter-name",
        "property-1-InitialRadius-setter-flags",
        "property-1-InitialRadius-setter-implementation",
        "property-1-InitialRadius-setter-calling-convention",
        "property-1-InitialRadius-setter-readonly-attribute",
        "property-1-InitialRadius-setter-associated-readonly-attribute",
        "property-1-InitialRadius-setter-attribute",
        "property-1-InitialRadius-setter-return-type",
        "property-1-InitialRadius-setter-return-attribute",
        "property-1-InitialRadius-setter-value-name",
        "property-1-InitialRadius-setter-value-type",
        "property-1-InitialRadius-setter-value-flags",
        "property-1-InitialRadius-setter-value-default",
        "property-1-InitialRadius-setter-value-has-default",
        "property-1-InitialRadius-setter-value-nullability",
        "property-1-InitialRadius-setter-value-attribute",
        "property-1-InitialRadius-setter-value-params",
        "property-1-InitialRadius-setter-value-array",
        "property-1-InitialRadius-setter-value-required-modifier",
        "property-1-InitialRadius-setter-value-optional-modifier",
        "property-1-InitialRadius-raw-setter-name",
        "property-1-InitialRadius-raw-setter-header",
        "property-1-InitialRadius-raw-setter-parameter-count",
        "property-1-InitialRadius-raw-setter-return",
        "property-1-InitialRadius-raw-setter-parameter",
        "property-1-InitialRadius-raw-setter-attribute-constructor",
        "property-1-InitialRadius-raw-setter-parameter-attribute-constructor",
        "property-1-InitialVelocityX-name",
        "property-1-InitialVelocityX-type",
        "property-1-InitialVelocityX-flags",
        "property-1-InitialVelocityX-getter-null",
        "property-1-InitialVelocityX-setter-null",
        "property-1-InitialVelocityX-getter-association",
        "property-1-InitialVelocityX-setter-association",
        "property-1-InitialVelocityX-attribute",
        "property-1-InitialVelocityX-readonly-attribute",
        "property-1-InitialVelocityX-nullability",
        "property-1-InitialVelocityX-raw-name",
        "property-1-InitialVelocityX-raw-type",
        "property-1-InitialVelocityX-raw-header",
        "property-1-InitialVelocityX-raw-attribute-constructor",
        "property-1-InitialVelocityX-getter-name",
        "property-1-InitialVelocityX-getter-flags",
        "property-1-InitialVelocityX-getter-implementation",
        "property-1-InitialVelocityX-getter-calling-convention",
        "property-1-InitialVelocityX-getter-readonly-attribute",
        "property-1-InitialVelocityX-getter-associated-readonly-attribute",
        "property-1-InitialVelocityX-getter-attribute",
        "property-1-InitialVelocityX-getter-return-type",
        "property-1-InitialVelocityX-getter-return-name",
        "property-1-InitialVelocityX-getter-return-flags",
        "property-1-InitialVelocityX-getter-return-attribute",
        "property-1-InitialVelocityX-getter-return-required-modifier",
        "property-1-InitialVelocityX-getter-return-optional-modifier",
        "property-1-InitialVelocityX-getter-return-nullability",
        "property-1-InitialVelocityX-getter-extra-parameter",
        "property-1-InitialVelocityX-raw-getter-name",
        "property-1-InitialVelocityX-raw-getter-header",
        "property-1-InitialVelocityX-raw-getter-return",
        "property-1-InitialVelocityX-raw-getter-attribute-constructor",
        "property-1-InitialVelocityX-setter-name",
        "property-1-InitialVelocityX-setter-flags",
        "property-1-InitialVelocityX-setter-implementation",
        "property-1-InitialVelocityX-setter-calling-convention",
        "property-1-InitialVelocityX-setter-readonly-attribute",
        "property-1-InitialVelocityX-setter-associated-readonly-attribute",
        "property-1-InitialVelocityX-setter-attribute",
        "property-1-InitialVelocityX-setter-return-type",
        "property-1-InitialVelocityX-setter-return-attribute",
        "property-1-InitialVelocityX-setter-value-name",
        "property-1-InitialVelocityX-setter-value-type",
        "property-1-InitialVelocityX-setter-value-flags",
        "property-1-InitialVelocityX-setter-value-default",
        "property-1-InitialVelocityX-setter-value-has-default",
        "property-1-InitialVelocityX-setter-value-nullability",
        "property-1-InitialVelocityX-setter-value-attribute",
        "property-1-InitialVelocityX-setter-value-params",
        "property-1-InitialVelocityX-setter-value-array",
        "property-1-InitialVelocityX-setter-value-required-modifier",
        "property-1-InitialVelocityX-setter-value-optional-modifier",
        "property-1-InitialVelocityX-raw-setter-name",
        "property-1-InitialVelocityX-raw-setter-header",
        "property-1-InitialVelocityX-raw-setter-parameter-count",
        "property-1-InitialVelocityX-raw-setter-return",
        "property-1-InitialVelocityX-raw-setter-parameter",
        "property-1-InitialVelocityX-raw-setter-attribute-constructor",
        "property-1-InitialVelocityX-raw-setter-parameter-attribute-constructor",
        "property-1-InitialVelocityY-name",
        "property-1-InitialVelocityY-type",
        "property-1-InitialVelocityY-flags",
        "property-1-InitialVelocityY-getter-null",
        "property-1-InitialVelocityY-setter-null",
        "property-1-InitialVelocityY-getter-association",
        "property-1-InitialVelocityY-setter-association",
        "property-1-InitialVelocityY-attribute",
        "property-1-InitialVelocityY-readonly-attribute",
        "property-1-InitialVelocityY-nullability",
        "property-1-InitialVelocityY-raw-name",
        "property-1-InitialVelocityY-raw-type",
        "property-1-InitialVelocityY-raw-header",
        "property-1-InitialVelocityY-raw-attribute-constructor",
        "property-1-InitialVelocityY-getter-name",
        "property-1-InitialVelocityY-getter-flags",
        "property-1-InitialVelocityY-getter-implementation",
        "property-1-InitialVelocityY-getter-calling-convention",
        "property-1-InitialVelocityY-getter-readonly-attribute",
        "property-1-InitialVelocityY-getter-associated-readonly-attribute",
        "property-1-InitialVelocityY-getter-attribute",
        "property-1-InitialVelocityY-getter-return-type",
        "property-1-InitialVelocityY-getter-return-name",
        "property-1-InitialVelocityY-getter-return-flags",
        "property-1-InitialVelocityY-getter-return-attribute",
        "property-1-InitialVelocityY-getter-return-required-modifier",
        "property-1-InitialVelocityY-getter-return-optional-modifier",
        "property-1-InitialVelocityY-getter-return-nullability",
        "property-1-InitialVelocityY-getter-extra-parameter",
        "property-1-InitialVelocityY-raw-getter-name",
        "property-1-InitialVelocityY-raw-getter-header",
        "property-1-InitialVelocityY-raw-getter-return",
        "property-1-InitialVelocityY-raw-getter-attribute-constructor",
        "property-1-InitialVelocityY-setter-name",
        "property-1-InitialVelocityY-setter-flags",
        "property-1-InitialVelocityY-setter-implementation",
        "property-1-InitialVelocityY-setter-calling-convention",
        "property-1-InitialVelocityY-setter-readonly-attribute",
        "property-1-InitialVelocityY-setter-associated-readonly-attribute",
        "property-1-InitialVelocityY-setter-attribute",
        "property-1-InitialVelocityY-setter-return-type",
        "property-1-InitialVelocityY-setter-return-attribute",
        "property-1-InitialVelocityY-setter-value-name",
        "property-1-InitialVelocityY-setter-value-type",
        "property-1-InitialVelocityY-setter-value-flags",
        "property-1-InitialVelocityY-setter-value-default",
        "property-1-InitialVelocityY-setter-value-has-default",
        "property-1-InitialVelocityY-setter-value-nullability",
        "property-1-InitialVelocityY-setter-value-attribute",
        "property-1-InitialVelocityY-setter-value-params",
        "property-1-InitialVelocityY-setter-value-array",
        "property-1-InitialVelocityY-setter-value-required-modifier",
        "property-1-InitialVelocityY-setter-value-optional-modifier",
        "property-1-InitialVelocityY-raw-setter-name",
        "property-1-InitialVelocityY-raw-setter-header",
        "property-1-InitialVelocityY-raw-setter-parameter-count",
        "property-1-InitialVelocityY-raw-setter-return",
        "property-1-InitialVelocityY-raw-setter-parameter",
        "property-1-InitialVelocityY-raw-setter-attribute-constructor",
        "property-1-InitialVelocityY-raw-setter-parameter-attribute-constructor",
        "type-2-flags",
        "type-2-base-name",
        "type-2-raw-base-name",
        "type-2-arity",
        "type-2-interface",
        "type-2-raw-interface",
        "type-2-explicit-method",
        "type-2-interface-mapping",
        "type-2-readonly-attribute",
        "type-2-attribute",
        "type-2-raw-attribute-constructor",
        "type-2-extra-public-constructor",
        "type-2-extra-protected-constructor",
        "type-2-missing-row",
        "type-2-duplicate-row",
        "type-2-missing-method",
        "type-2-duplicate-method",
        "type-2-missing-property",
        "type-2-duplicate-property",
        "type-2-constructor-flags",
        "type-2-constructor-implementation",
        "type-2-constructor-calling-convention",
        "type-2-constructor-extra-parameter",
        "type-2-constructor-attribute",
        "type-2-raw-constructor-header",
        "type-2-raw-constructor-parameter-count",
        "type-2-raw-constructor-return",
        "type-2-raw-constructor-attribute-constructor",
        "property-2-DesiredDeceleration-name",
        "property-2-DesiredDeceleration-type",
        "property-2-DesiredDeceleration-flags",
        "property-2-DesiredDeceleration-getter-null",
        "property-2-DesiredDeceleration-setter-null",
        "property-2-DesiredDeceleration-getter-association",
        "property-2-DesiredDeceleration-setter-association",
        "property-2-DesiredDeceleration-attribute",
        "property-2-DesiredDeceleration-readonly-attribute",
        "property-2-DesiredDeceleration-nullability",
        "property-2-DesiredDeceleration-raw-name",
        "property-2-DesiredDeceleration-raw-type",
        "property-2-DesiredDeceleration-raw-header",
        "property-2-DesiredDeceleration-raw-attribute-constructor",
        "property-2-DesiredDeceleration-getter-name",
        "property-2-DesiredDeceleration-getter-flags",
        "property-2-DesiredDeceleration-getter-implementation",
        "property-2-DesiredDeceleration-getter-calling-convention",
        "property-2-DesiredDeceleration-getter-readonly-attribute",
        "property-2-DesiredDeceleration-getter-associated-readonly-attribute",
        "property-2-DesiredDeceleration-getter-attribute",
        "property-2-DesiredDeceleration-getter-return-type",
        "property-2-DesiredDeceleration-getter-return-name",
        "property-2-DesiredDeceleration-getter-return-flags",
        "property-2-DesiredDeceleration-getter-return-attribute",
        "property-2-DesiredDeceleration-getter-return-required-modifier",
        "property-2-DesiredDeceleration-getter-return-optional-modifier",
        "property-2-DesiredDeceleration-getter-return-nullability",
        "property-2-DesiredDeceleration-getter-extra-parameter",
        "property-2-DesiredDeceleration-raw-getter-name",
        "property-2-DesiredDeceleration-raw-getter-header",
        "property-2-DesiredDeceleration-raw-getter-return",
        "property-2-DesiredDeceleration-raw-getter-attribute-constructor",
        "property-2-DesiredDeceleration-setter-name",
        "property-2-DesiredDeceleration-setter-flags",
        "property-2-DesiredDeceleration-setter-implementation",
        "property-2-DesiredDeceleration-setter-calling-convention",
        "property-2-DesiredDeceleration-setter-readonly-attribute",
        "property-2-DesiredDeceleration-setter-associated-readonly-attribute",
        "property-2-DesiredDeceleration-setter-attribute",
        "property-2-DesiredDeceleration-setter-return-type",
        "property-2-DesiredDeceleration-setter-return-attribute",
        "property-2-DesiredDeceleration-setter-value-name",
        "property-2-DesiredDeceleration-setter-value-type",
        "property-2-DesiredDeceleration-setter-value-flags",
        "property-2-DesiredDeceleration-setter-value-default",
        "property-2-DesiredDeceleration-setter-value-has-default",
        "property-2-DesiredDeceleration-setter-value-nullability",
        "property-2-DesiredDeceleration-setter-value-attribute",
        "property-2-DesiredDeceleration-setter-value-params",
        "property-2-DesiredDeceleration-setter-value-array",
        "property-2-DesiredDeceleration-setter-value-required-modifier",
        "property-2-DesiredDeceleration-setter-value-optional-modifier",
        "property-2-DesiredDeceleration-raw-setter-name",
        "property-2-DesiredDeceleration-raw-setter-header",
        "property-2-DesiredDeceleration-raw-setter-parameter-count",
        "property-2-DesiredDeceleration-raw-setter-return",
        "property-2-DesiredDeceleration-raw-setter-parameter",
        "property-2-DesiredDeceleration-raw-setter-attribute-constructor",
        "property-2-DesiredDeceleration-raw-setter-parameter-attribute-constructor",
        "property-2-DesiredRotation-name",
        "property-2-DesiredRotation-type",
        "property-2-DesiredRotation-flags",
        "property-2-DesiredRotation-getter-null",
        "property-2-DesiredRotation-setter-null",
        "property-2-DesiredRotation-getter-association",
        "property-2-DesiredRotation-setter-association",
        "property-2-DesiredRotation-attribute",
        "property-2-DesiredRotation-readonly-attribute",
        "property-2-DesiredRotation-nullability",
        "property-2-DesiredRotation-raw-name",
        "property-2-DesiredRotation-raw-type",
        "property-2-DesiredRotation-raw-header",
        "property-2-DesiredRotation-raw-attribute-constructor",
        "property-2-DesiredRotation-getter-name",
        "property-2-DesiredRotation-getter-flags",
        "property-2-DesiredRotation-getter-implementation",
        "property-2-DesiredRotation-getter-calling-convention",
        "property-2-DesiredRotation-getter-readonly-attribute",
        "property-2-DesiredRotation-getter-associated-readonly-attribute",
        "property-2-DesiredRotation-getter-attribute",
        "property-2-DesiredRotation-getter-return-type",
        "property-2-DesiredRotation-getter-return-name",
        "property-2-DesiredRotation-getter-return-flags",
        "property-2-DesiredRotation-getter-return-attribute",
        "property-2-DesiredRotation-getter-return-required-modifier",
        "property-2-DesiredRotation-getter-return-optional-modifier",
        "property-2-DesiredRotation-getter-return-nullability",
        "property-2-DesiredRotation-getter-extra-parameter",
        "property-2-DesiredRotation-raw-getter-name",
        "property-2-DesiredRotation-raw-getter-header",
        "property-2-DesiredRotation-raw-getter-return",
        "property-2-DesiredRotation-raw-getter-attribute-constructor",
        "property-2-DesiredRotation-setter-name",
        "property-2-DesiredRotation-setter-flags",
        "property-2-DesiredRotation-setter-implementation",
        "property-2-DesiredRotation-setter-calling-convention",
        "property-2-DesiredRotation-setter-readonly-attribute",
        "property-2-DesiredRotation-setter-associated-readonly-attribute",
        "property-2-DesiredRotation-setter-attribute",
        "property-2-DesiredRotation-setter-return-type",
        "property-2-DesiredRotation-setter-return-attribute",
        "property-2-DesiredRotation-setter-value-name",
        "property-2-DesiredRotation-setter-value-type",
        "property-2-DesiredRotation-setter-value-flags",
        "property-2-DesiredRotation-setter-value-default",
        "property-2-DesiredRotation-setter-value-has-default",
        "property-2-DesiredRotation-setter-value-nullability",
        "property-2-DesiredRotation-setter-value-attribute",
        "property-2-DesiredRotation-setter-value-params",
        "property-2-DesiredRotation-setter-value-array",
        "property-2-DesiredRotation-setter-value-required-modifier",
        "property-2-DesiredRotation-setter-value-optional-modifier",
        "property-2-DesiredRotation-raw-setter-name",
        "property-2-DesiredRotation-raw-setter-header",
        "property-2-DesiredRotation-raw-setter-parameter-count",
        "property-2-DesiredRotation-raw-setter-return",
        "property-2-DesiredRotation-raw-setter-parameter",
        "property-2-DesiredRotation-raw-setter-attribute-constructor",
        "property-2-DesiredRotation-raw-setter-parameter-attribute-constructor",
        "property-2-InitialVelocity-name",
        "property-2-InitialVelocity-type",
        "property-2-InitialVelocity-flags",
        "property-2-InitialVelocity-getter-null",
        "property-2-InitialVelocity-setter-null",
        "property-2-InitialVelocity-getter-association",
        "property-2-InitialVelocity-setter-association",
        "property-2-InitialVelocity-attribute",
        "property-2-InitialVelocity-readonly-attribute",
        "property-2-InitialVelocity-nullability",
        "property-2-InitialVelocity-raw-name",
        "property-2-InitialVelocity-raw-type",
        "property-2-InitialVelocity-raw-header",
        "property-2-InitialVelocity-raw-attribute-constructor",
        "property-2-InitialVelocity-getter-name",
        "property-2-InitialVelocity-getter-flags",
        "property-2-InitialVelocity-getter-implementation",
        "property-2-InitialVelocity-getter-calling-convention",
        "property-2-InitialVelocity-getter-readonly-attribute",
        "property-2-InitialVelocity-getter-associated-readonly-attribute",
        "property-2-InitialVelocity-getter-attribute",
        "property-2-InitialVelocity-getter-return-type",
        "property-2-InitialVelocity-getter-return-name",
        "property-2-InitialVelocity-getter-return-flags",
        "property-2-InitialVelocity-getter-return-attribute",
        "property-2-InitialVelocity-getter-return-required-modifier",
        "property-2-InitialVelocity-getter-return-optional-modifier",
        "property-2-InitialVelocity-getter-return-nullability",
        "property-2-InitialVelocity-getter-extra-parameter",
        "property-2-InitialVelocity-raw-getter-name",
        "property-2-InitialVelocity-raw-getter-header",
        "property-2-InitialVelocity-raw-getter-return",
        "property-2-InitialVelocity-raw-getter-attribute-constructor",
        "property-2-InitialVelocity-setter-name",
        "property-2-InitialVelocity-setter-flags",
        "property-2-InitialVelocity-setter-implementation",
        "property-2-InitialVelocity-setter-calling-convention",
        "property-2-InitialVelocity-setter-readonly-attribute",
        "property-2-InitialVelocity-setter-associated-readonly-attribute",
        "property-2-InitialVelocity-setter-attribute",
        "property-2-InitialVelocity-setter-return-type",
        "property-2-InitialVelocity-setter-return-attribute",
        "property-2-InitialVelocity-setter-value-name",
        "property-2-InitialVelocity-setter-value-type",
        "property-2-InitialVelocity-setter-value-flags",
        "property-2-InitialVelocity-setter-value-default",
        "property-2-InitialVelocity-setter-value-has-default",
        "property-2-InitialVelocity-setter-value-nullability",
        "property-2-InitialVelocity-setter-value-attribute",
        "property-2-InitialVelocity-setter-value-params",
        "property-2-InitialVelocity-setter-value-array",
        "property-2-InitialVelocity-setter-value-required-modifier",
        "property-2-InitialVelocity-setter-value-optional-modifier",
        "property-2-InitialVelocity-raw-setter-name",
        "property-2-InitialVelocity-raw-setter-header",
        "property-2-InitialVelocity-raw-setter-parameter-count",
        "property-2-InitialVelocity-raw-setter-return",
        "property-2-InitialVelocity-raw-setter-parameter",
        "property-2-InitialVelocity-raw-setter-attribute-constructor",
        "property-2-InitialVelocity-raw-setter-parameter-attribute-constructor",
        "type-3-flags",
        "type-3-base-name",
        "type-3-raw-base-name",
        "type-3-arity",
        "type-3-interface",
        "type-3-raw-interface",
        "type-3-explicit-method",
        "type-3-interface-mapping",
        "type-3-readonly-attribute",
        "type-3-attribute",
        "type-3-raw-attribute-constructor",
        "type-3-extra-public-constructor",
        "type-3-extra-protected-constructor",
        "type-3-missing-row",
        "type-3-duplicate-row",
        "type-3-missing-method",
        "type-3-duplicate-method",
        "type-3-missing-property",
        "type-3-duplicate-property",
        "type-3-constructor-flags",
        "type-3-constructor-implementation",
        "type-3-constructor-calling-convention",
        "type-3-constructor-extra-parameter",
        "type-3-constructor-attribute",
        "type-3-raw-constructor-header",
        "type-3-raw-constructor-parameter-count",
        "type-3-raw-constructor-return",
        "type-3-raw-constructor-attribute-constructor",
        "property-3-DesiredDeceleration-name",
        "property-3-DesiredDeceleration-type",
        "property-3-DesiredDeceleration-flags",
        "property-3-DesiredDeceleration-getter-null",
        "property-3-DesiredDeceleration-setter-null",
        "property-3-DesiredDeceleration-getter-association",
        "property-3-DesiredDeceleration-setter-association",
        "property-3-DesiredDeceleration-attribute",
        "property-3-DesiredDeceleration-readonly-attribute",
        "property-3-DesiredDeceleration-nullability",
        "property-3-DesiredDeceleration-raw-name",
        "property-3-DesiredDeceleration-raw-type",
        "property-3-DesiredDeceleration-raw-header",
        "property-3-DesiredDeceleration-raw-attribute-constructor",
        "property-3-DesiredDeceleration-getter-name",
        "property-3-DesiredDeceleration-getter-flags",
        "property-3-DesiredDeceleration-getter-implementation",
        "property-3-DesiredDeceleration-getter-calling-convention",
        "property-3-DesiredDeceleration-getter-readonly-attribute",
        "property-3-DesiredDeceleration-getter-associated-readonly-attribute",
        "property-3-DesiredDeceleration-getter-attribute",
        "property-3-DesiredDeceleration-getter-return-type",
        "property-3-DesiredDeceleration-getter-return-name",
        "property-3-DesiredDeceleration-getter-return-flags",
        "property-3-DesiredDeceleration-getter-return-attribute",
        "property-3-DesiredDeceleration-getter-return-required-modifier",
        "property-3-DesiredDeceleration-getter-return-optional-modifier",
        "property-3-DesiredDeceleration-getter-return-nullability",
        "property-3-DesiredDeceleration-getter-extra-parameter",
        "property-3-DesiredDeceleration-raw-getter-name",
        "property-3-DesiredDeceleration-raw-getter-header",
        "property-3-DesiredDeceleration-raw-getter-return",
        "property-3-DesiredDeceleration-raw-getter-attribute-constructor",
        "property-3-DesiredDeceleration-setter-name",
        "property-3-DesiredDeceleration-setter-flags",
        "property-3-DesiredDeceleration-setter-implementation",
        "property-3-DesiredDeceleration-setter-calling-convention",
        "property-3-DesiredDeceleration-setter-readonly-attribute",
        "property-3-DesiredDeceleration-setter-associated-readonly-attribute",
        "property-3-DesiredDeceleration-setter-attribute",
        "property-3-DesiredDeceleration-setter-return-type",
        "property-3-DesiredDeceleration-setter-return-attribute",
        "property-3-DesiredDeceleration-setter-value-name",
        "property-3-DesiredDeceleration-setter-value-type",
        "property-3-DesiredDeceleration-setter-value-flags",
        "property-3-DesiredDeceleration-setter-value-default",
        "property-3-DesiredDeceleration-setter-value-has-default",
        "property-3-DesiredDeceleration-setter-value-nullability",
        "property-3-DesiredDeceleration-setter-value-attribute",
        "property-3-DesiredDeceleration-setter-value-params",
        "property-3-DesiredDeceleration-setter-value-array",
        "property-3-DesiredDeceleration-setter-value-required-modifier",
        "property-3-DesiredDeceleration-setter-value-optional-modifier",
        "property-3-DesiredDeceleration-raw-setter-name",
        "property-3-DesiredDeceleration-raw-setter-header",
        "property-3-DesiredDeceleration-raw-setter-parameter-count",
        "property-3-DesiredDeceleration-raw-setter-return",
        "property-3-DesiredDeceleration-raw-setter-parameter",
        "property-3-DesiredDeceleration-raw-setter-attribute-constructor",
        "property-3-DesiredDeceleration-raw-setter-parameter-attribute-constructor",
        "property-3-DesiredDisplacement-name",
        "property-3-DesiredDisplacement-type",
        "property-3-DesiredDisplacement-flags",
        "property-3-DesiredDisplacement-getter-null",
        "property-3-DesiredDisplacement-setter-null",
        "property-3-DesiredDisplacement-getter-association",
        "property-3-DesiredDisplacement-setter-association",
        "property-3-DesiredDisplacement-attribute",
        "property-3-DesiredDisplacement-readonly-attribute",
        "property-3-DesiredDisplacement-nullability",
        "property-3-DesiredDisplacement-raw-name",
        "property-3-DesiredDisplacement-raw-type",
        "property-3-DesiredDisplacement-raw-header",
        "property-3-DesiredDisplacement-raw-attribute-constructor",
        "property-3-DesiredDisplacement-getter-name",
        "property-3-DesiredDisplacement-getter-flags",
        "property-3-DesiredDisplacement-getter-implementation",
        "property-3-DesiredDisplacement-getter-calling-convention",
        "property-3-DesiredDisplacement-getter-readonly-attribute",
        "property-3-DesiredDisplacement-getter-associated-readonly-attribute",
        "property-3-DesiredDisplacement-getter-attribute",
        "property-3-DesiredDisplacement-getter-return-type",
        "property-3-DesiredDisplacement-getter-return-name",
        "property-3-DesiredDisplacement-getter-return-flags",
        "property-3-DesiredDisplacement-getter-return-attribute",
        "property-3-DesiredDisplacement-getter-return-required-modifier",
        "property-3-DesiredDisplacement-getter-return-optional-modifier",
        "property-3-DesiredDisplacement-getter-return-nullability",
        "property-3-DesiredDisplacement-getter-extra-parameter",
        "property-3-DesiredDisplacement-raw-getter-name",
        "property-3-DesiredDisplacement-raw-getter-header",
        "property-3-DesiredDisplacement-raw-getter-return",
        "property-3-DesiredDisplacement-raw-getter-attribute-constructor",
        "property-3-DesiredDisplacement-setter-name",
        "property-3-DesiredDisplacement-setter-flags",
        "property-3-DesiredDisplacement-setter-implementation",
        "property-3-DesiredDisplacement-setter-calling-convention",
        "property-3-DesiredDisplacement-setter-readonly-attribute",
        "property-3-DesiredDisplacement-setter-associated-readonly-attribute",
        "property-3-DesiredDisplacement-setter-attribute",
        "property-3-DesiredDisplacement-setter-return-type",
        "property-3-DesiredDisplacement-setter-return-attribute",
        "property-3-DesiredDisplacement-setter-value-name",
        "property-3-DesiredDisplacement-setter-value-type",
        "property-3-DesiredDisplacement-setter-value-flags",
        "property-3-DesiredDisplacement-setter-value-default",
        "property-3-DesiredDisplacement-setter-value-has-default",
        "property-3-DesiredDisplacement-setter-value-nullability",
        "property-3-DesiredDisplacement-setter-value-attribute",
        "property-3-DesiredDisplacement-setter-value-params",
        "property-3-DesiredDisplacement-setter-value-array",
        "property-3-DesiredDisplacement-setter-value-required-modifier",
        "property-3-DesiredDisplacement-setter-value-optional-modifier",
        "property-3-DesiredDisplacement-raw-setter-name",
        "property-3-DesiredDisplacement-raw-setter-header",
        "property-3-DesiredDisplacement-raw-setter-parameter-count",
        "property-3-DesiredDisplacement-raw-setter-return",
        "property-3-DesiredDisplacement-raw-setter-parameter",
        "property-3-DesiredDisplacement-raw-setter-attribute-constructor",
        "property-3-DesiredDisplacement-raw-setter-parameter-attribute-constructor",
        "property-3-InitialVelocityX-name",
        "property-3-InitialVelocityX-type",
        "property-3-InitialVelocityX-flags",
        "property-3-InitialVelocityX-getter-null",
        "property-3-InitialVelocityX-setter-null",
        "property-3-InitialVelocityX-getter-association",
        "property-3-InitialVelocityX-setter-association",
        "property-3-InitialVelocityX-attribute",
        "property-3-InitialVelocityX-readonly-attribute",
        "property-3-InitialVelocityX-nullability",
        "property-3-InitialVelocityX-raw-name",
        "property-3-InitialVelocityX-raw-type",
        "property-3-InitialVelocityX-raw-header",
        "property-3-InitialVelocityX-raw-attribute-constructor",
        "property-3-InitialVelocityX-getter-name",
        "property-3-InitialVelocityX-getter-flags",
        "property-3-InitialVelocityX-getter-implementation",
        "property-3-InitialVelocityX-getter-calling-convention",
        "property-3-InitialVelocityX-getter-readonly-attribute",
        "property-3-InitialVelocityX-getter-associated-readonly-attribute",
        "property-3-InitialVelocityX-getter-attribute",
        "property-3-InitialVelocityX-getter-return-type",
        "property-3-InitialVelocityX-getter-return-name",
        "property-3-InitialVelocityX-getter-return-flags",
        "property-3-InitialVelocityX-getter-return-attribute",
        "property-3-InitialVelocityX-getter-return-required-modifier",
        "property-3-InitialVelocityX-getter-return-optional-modifier",
        "property-3-InitialVelocityX-getter-return-nullability",
        "property-3-InitialVelocityX-getter-extra-parameter",
        "property-3-InitialVelocityX-raw-getter-name",
        "property-3-InitialVelocityX-raw-getter-header",
        "property-3-InitialVelocityX-raw-getter-return",
        "property-3-InitialVelocityX-raw-getter-attribute-constructor",
        "property-3-InitialVelocityX-setter-name",
        "property-3-InitialVelocityX-setter-flags",
        "property-3-InitialVelocityX-setter-implementation",
        "property-3-InitialVelocityX-setter-calling-convention",
        "property-3-InitialVelocityX-setter-readonly-attribute",
        "property-3-InitialVelocityX-setter-associated-readonly-attribute",
        "property-3-InitialVelocityX-setter-attribute",
        "property-3-InitialVelocityX-setter-return-type",
        "property-3-InitialVelocityX-setter-return-attribute",
        "property-3-InitialVelocityX-setter-value-name",
        "property-3-InitialVelocityX-setter-value-type",
        "property-3-InitialVelocityX-setter-value-flags",
        "property-3-InitialVelocityX-setter-value-default",
        "property-3-InitialVelocityX-setter-value-has-default",
        "property-3-InitialVelocityX-setter-value-nullability",
        "property-3-InitialVelocityX-setter-value-attribute",
        "property-3-InitialVelocityX-setter-value-params",
        "property-3-InitialVelocityX-setter-value-array",
        "property-3-InitialVelocityX-setter-value-required-modifier",
        "property-3-InitialVelocityX-setter-value-optional-modifier",
        "property-3-InitialVelocityX-raw-setter-name",
        "property-3-InitialVelocityX-raw-setter-header",
        "property-3-InitialVelocityX-raw-setter-parameter-count",
        "property-3-InitialVelocityX-raw-setter-return",
        "property-3-InitialVelocityX-raw-setter-parameter",
        "property-3-InitialVelocityX-raw-setter-attribute-constructor",
        "property-3-InitialVelocityX-raw-setter-parameter-attribute-constructor",
        "property-3-InitialVelocityY-name",
        "property-3-InitialVelocityY-type",
        "property-3-InitialVelocityY-flags",
        "property-3-InitialVelocityY-getter-null",
        "property-3-InitialVelocityY-setter-null",
        "property-3-InitialVelocityY-getter-association",
        "property-3-InitialVelocityY-setter-association",
        "property-3-InitialVelocityY-attribute",
        "property-3-InitialVelocityY-readonly-attribute",
        "property-3-InitialVelocityY-nullability",
        "property-3-InitialVelocityY-raw-name",
        "property-3-InitialVelocityY-raw-type",
        "property-3-InitialVelocityY-raw-header",
        "property-3-InitialVelocityY-raw-attribute-constructor",
        "property-3-InitialVelocityY-getter-name",
        "property-3-InitialVelocityY-getter-flags",
        "property-3-InitialVelocityY-getter-implementation",
        "property-3-InitialVelocityY-getter-calling-convention",
        "property-3-InitialVelocityY-getter-readonly-attribute",
        "property-3-InitialVelocityY-getter-associated-readonly-attribute",
        "property-3-InitialVelocityY-getter-attribute",
        "property-3-InitialVelocityY-getter-return-type",
        "property-3-InitialVelocityY-getter-return-name",
        "property-3-InitialVelocityY-getter-return-flags",
        "property-3-InitialVelocityY-getter-return-attribute",
        "property-3-InitialVelocityY-getter-return-required-modifier",
        "property-3-InitialVelocityY-getter-return-optional-modifier",
        "property-3-InitialVelocityY-getter-return-nullability",
        "property-3-InitialVelocityY-getter-extra-parameter",
        "property-3-InitialVelocityY-raw-getter-name",
        "property-3-InitialVelocityY-raw-getter-header",
        "property-3-InitialVelocityY-raw-getter-return",
        "property-3-InitialVelocityY-raw-getter-attribute-constructor",
        "property-3-InitialVelocityY-setter-name",
        "property-3-InitialVelocityY-setter-flags",
        "property-3-InitialVelocityY-setter-implementation",
        "property-3-InitialVelocityY-setter-calling-convention",
        "property-3-InitialVelocityY-setter-readonly-attribute",
        "property-3-InitialVelocityY-setter-associated-readonly-attribute",
        "property-3-InitialVelocityY-setter-attribute",
        "property-3-InitialVelocityY-setter-return-type",
        "property-3-InitialVelocityY-setter-return-attribute",
        "property-3-InitialVelocityY-setter-value-name",
        "property-3-InitialVelocityY-setter-value-type",
        "property-3-InitialVelocityY-setter-value-flags",
        "property-3-InitialVelocityY-setter-value-default",
        "property-3-InitialVelocityY-setter-value-has-default",
        "property-3-InitialVelocityY-setter-value-nullability",
        "property-3-InitialVelocityY-setter-value-attribute",
        "property-3-InitialVelocityY-setter-value-params",
        "property-3-InitialVelocityY-setter-value-array",
        "property-3-InitialVelocityY-setter-value-required-modifier",
        "property-3-InitialVelocityY-setter-value-optional-modifier",
        "property-3-InitialVelocityY-raw-setter-name",
        "property-3-InitialVelocityY-raw-setter-header",
        "property-3-InitialVelocityY-raw-setter-parameter-count",
        "property-3-InitialVelocityY-raw-setter-return",
        "property-3-InitialVelocityY-raw-setter-parameter",
        "property-3-InitialVelocityY-raw-setter-attribute-constructor",
        "property-3-InitialVelocityY-raw-setter-parameter-attribute-constructor"
    ];
    static readonly string[][] PropertyNames = [[], ["DesiredDeceleration", "DesiredExpansionX", "DesiredExpansionY", "InitialRadius", "InitialVelocityX", "InitialVelocityY"], ["DesiredDeceleration", "DesiredRotation", "InitialVelocity"], ["DesiredDeceleration", "DesiredDisplacement", "InitialVelocityX", "InitialVelocityY"]];
    internal static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    internal const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
    static readonly NullabilityInfoContext Nullable = new();
    internal static MetadataLoadContext Context = null!;
    static string[] Names = [];
    internal static JsonNode Node(object value) => JsonSerializer.SerializeToNode(value)!;
    static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    internal static int Run(string[] args)
    {
        try
        {
            if (args.Length >= 2 && args[0] == "--profile" && args[1] == Profile) args = args[2..];
            var scope = "validation/InertiaBehaviorMetadataV399/profiles/inertia-behaviors.scope.json";
            var copied = "validation/InertiaBehaviorMetadataV399/records/profiles/inertia-behaviors.scope.json";
            if (Hash(scope) != ScopeHash || Hash(copied) != ScopeHash) throw new InvalidDataException("Authoritative/copied scope SHA256 mismatch.");
            var definition = JsonNode.Parse(File.ReadAllText(scope))!;
            Names = definition["types"]!.AsArray().Select(n => n!["type"]!.GetValue<string>()).ToArray();
            if (!Names.SequenceEqual(Inventory.Select(t => t.Type)) || Names.Distinct(StringComparer.Ordinal).Count() != Inventory.Length || !definition["types"]!.AsArray().Select(n => n!["rows"]!.GetValue<int>()).SequenceEqual(Inventory.Select(t => t.Rows)) || definition["owner"]!.GetValue<string>() != Owner || definition["profile"]!.GetValue<string>() != Profile || definition["typeCount"]!.GetValue<int>() != Inventory.Length || definition["rowCount"]!.GetValue<int>() != Inventory.Sum(t => t.Rows)) throw new InvalidDataException("Scope must match the exact immutable profile inventory.");
            if (args.Length == 2 && args[0] == "--verify-preparation") return VerifyPreparation(args[1]);
            if (args.Length > 0 && args[0] is "--compare" or "--compare-source") { if (args.Length != 3) throw new InvalidDataException("Compare requires exactly canonical and candidate JSON paths."); return Compare(args); }
            if (args.Length > 0 && args[0] == "--negative-fixtures") { if (args.Length != 3) throw new InvalidDataException("Negative fixtures require exactly canonical JSON and destination paths."); return NegativeFixtures(args[1], args[2]); }
            if (args.Length > 1 || (args.Length == 1 && args[0].StartsWith("--", StringComparison.Ordinal))) throw new InvalidDataException("Extract accepts at most one candidate DLL path after the immutable profile.");
            var desktop = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
            var core = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
            var file = args.Length == 0 ? Path.GetFullPath("validation/ApiBaselineV134/capture/references/System.Windows.Input.Manipulations.dll") : Path.GetFullPath(args[0]);
            if (args.Length == 0 && Hash(file) != CanonicalPeHash) throw new InvalidDataException("Canonical System.Windows.Input.Manipulations PE SHA256 mismatch.");
            var paths = Directory.GetFiles(Path.GetDirectoryName(file)!, "*.dll").Concat(Directory.GetFiles(core, "*.dll")).Concat(Directory.GetFiles(desktop, "*.dll")).GroupBy(Path.GetFileName).Select(group => group.First());
            using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
            Context = context;
            var assembly = context.LoadFromAssemblyPath(file);
            using var pe = new PEReader(File.OpenRead(file), PEStreamOptions.PrefetchMetadata);
            var reader = pe.GetMetadataReader();
            var mappings = new MappingReader(reader, assembly);
            var output = Node(new { format = "canonical-inertia-behaviors-metadata-v399", profile = Profile, file, sha256 = Hash(file), scopeSha256 = ScopeHash, declaredAssembly = AssemblyId(assembly.GetName()), declaredPublicKey = Convert.ToHexStringLower(assembly.GetName().GetPublicKey() ?? []), rows = Names.Select(n => Row(assembly.GetType(n, true)!, mappings)).ToArray(), scope = $"Exactly {Inventory.Length} scoped inertia parameter types, {Inventory.Sum(t => t.Rows)} declared public/protected member rows plus explicit interface contracts; PE metadata tables only, no IL/body inspection or Microsoft code execution." });
            Validate(output);
            Console.WriteLine(output.ToJsonString(Json));
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 2; }
    }
    static object Row(Type type, MappingReader mappings) => new
    {
        type = type.FullName!, owner = AssemblyId(type.Assembly.GetName()), identity = TypeId(type), type.Attributes,
        baseType = type.BaseType is null ? null : TypeId(type.BaseType), interfaces = type.GetInterfaces().Select(TypeId).OrderBy(n => n.ToJsonString(), StringComparer.Ordinal).ToArray(),
        attributes = Attributes(type.GetCustomAttributesData()), genericParameters = GenericParameters(type.GetGenericArguments()),
        constructors = type.GetConstructors(All).Where(Accessible).Select(Method).ToArray(), methods = type.GetMethods(All).Where(Accessible).Select(Method).ToArray(),
        explicitMethods = type.GetMethods(All).Where(m => m.IsPrivate && m.IsVirtual && m.IsFinal).Select(Method).ToArray(),
        interfaceMappings = mappings.For(type), metadataSignatures = mappings.Signatures(type),
        events = type.GetEvents(All).Where(e => new[] { e.GetAddMethod(true), e.GetRemoveMethod(true), e.GetRaiseMethod(true) }.Any(m => m is not null && Accessible(m))).Select(e => new { e.Name, type = e.EventHandlerType is null ? null : TypeId(e.EventHandlerType), e.Attributes, add = Association(e.GetAddMethod(true)), remove = Association(e.GetRemoveMethod(true)), raise = Association(e.GetRaiseMethod(true)), other = e.GetOtherMethods(true).Select(Method).ToArray(), attributes = Attributes(e.GetCustomAttributesData()) }).ToArray(),
        properties = type.GetProperties(All).Where(p => p.GetAccessors(true).Any(Accessible)).Select(p => new { p.Name, type = TypeId(p.PropertyType), p.Attributes, requiredModifiers = p.GetRequiredCustomModifiers().Select(TypeId).ToArray(), optionalModifiers = p.GetOptionalCustomModifiers().Select(TypeId).ToArray(), indexParameters = p.GetIndexParameters().Select(Parameter).ToArray(), getter = Association(p.GetGetMethod(true)), setter = Association(p.GetSetMethod(true)), attributes = Attributes(p.GetCustomAttributesData()), nullable = Describe(Nullable.Create(p)) }).ToArray(),
        fields = type.GetFields(All).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly || f.IsFamilyAndAssembly).Select(f => new { f.Name, type = TypeId(f.FieldType), f.Attributes, constant = f.IsLiteral ? Constant(f.GetRawConstantValue()) : null, requiredModifiers = f.GetRequiredCustomModifiers().Select(TypeId).ToArray(), optionalModifiers = f.GetOptionalCustomModifiers().Select(TypeId).ToArray(), nullable = Describe(Nullable.Create(f)), attributes = Attributes(f.GetCustomAttributesData()) }).ToArray(),
    };
    internal static bool Accessible(MethodBase m) => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly || m.IsFamilyAndAssembly;
    internal static object AssemblyId(AssemblyName name) => new { name = name.Name, version = name.Version?.ToString(), culture = name.CultureName ?? "", publicKeyToken = Convert.ToHexStringLower(name.GetPublicKeyToken() ?? []), flags = (int)name.Flags, contentType = (int)name.ContentType };
    internal static JsonNode TypeId(Type type)
    {
        if (type.IsGenericParameter) return Node(new { kind = "genericParameter", position = type.GenericParameterPosition, owner = type.DeclaringMethod is MethodBase method ? MethodOwner(method) : (object)new { kind = "type", type = Named(type.DeclaringType!) } });
        if (type.IsArray) return Node(new { kind = "array", rank = type.GetArrayRank(), szArray = type.IsSZArray, element = TypeId(type.GetElementType()!) });
        if (type.IsByRef || type.IsPointer) return Node(new { kind = type.IsByRef ? "byref" : "pointer", element = TypeId(type.GetElementType()!) });
        if (type.IsGenericType && !type.IsGenericTypeDefinition) return Node(new { kind = "generic", definition = Named(type.GetGenericTypeDefinition()), arguments = type.GetGenericArguments().Select(TypeId).ToArray() });
        return Named(type);
    }
    internal static JsonNode Named(Type type) => Node(new { kind = "named", name = type.FullName ?? throw new InvalidDataException("Unnameable type: " + type), assembly = AssemblyId(type.Assembly.GetName()) });
    // Parameter shapes deliberately omit generic owners to terminate the owner's overload identity.
    internal static object Shape(Type t) => t.IsGenericParameter ? new { kind = t.DeclaringMethod is null ? "typeParameter" : "methodParameter", position = t.GenericParameterPosition } : t.HasElementType ? new { kind = t.IsArray ? "array" : t.IsByRef ? "byref" : "pointer", rank = t.IsArray ? t.GetArrayRank() : 0, szArray = t.IsSZArray, element = Shape(t.GetElementType()!) } : t.IsGenericType && !t.IsGenericTypeDefinition ? new { kind = "generic", definition = Named(t.GetGenericTypeDefinition()), arguments = t.GetGenericArguments().Select(Shape).ToArray() } : Named(t);
    static object MethodOwner(MethodBase m) => new { kind = "method", declaringType = Named(m.DeclaringType!), m.Name, arity = m.IsGenericMethod ? m.GetGenericArguments().Length : 0, callingConvention = (int)m.CallingConvention, parameters = m.GetParameters().Select(p => Shape(p.ParameterType)).ToArray(), returns = m is MethodInfo info ? Shape(info.ReturnType) : null };
    internal static object Method(MethodBase m) => new { m.Name, m.Attributes, implementation = m.MethodImplementationFlags, callingConvention = m.CallingConvention, returns = m is MethodInfo info ? Parameter(info.ReturnParameter) : null, parameters = m.GetParameters().Select(Parameter).ToArray(), genericParameters = m.IsGenericMethod ? GenericParameters(m.GetGenericArguments()) : [], attributes = Attributes(m.GetCustomAttributesData()) };
    static object? Association(MethodInfo? m) => m is null ? null : new { declaringType = TypeId(m.DeclaringType!), method = Method(m) };
    static object Parameter(ParameterInfo p) => new { p.Position, p.Name, type = TypeId(p.ParameterType), p.Attributes, p.HasDefaultValue, defaultValue = p.HasDefaultValue ? Constant(p.RawDefaultValue) : null, requiredModifiers = p.GetRequiredCustomModifiers().Select(TypeId).ToArray(), optionalModifiers = p.GetOptionalCustomModifiers().Select(TypeId).ToArray(), nullable = Describe(Nullable.Create(p)), attributes = Attributes(p.GetCustomAttributesData()) };
    static object? Constant(object? value) => value is DBNull ? new { sentinel = "DBNull" } : value is Missing ? new { sentinel = "Missing" } : value;
    static object[] GenericParameters(Type[] values) => values.Where(v => v.IsGenericParameter).Select(v => (object)new { identity = TypeId(v), v.Name, v.GenericParameterPosition, v.GenericParameterAttributes, constraints = v.GetGenericParameterConstraints().Select(TypeId).OrderBy(n => n.ToJsonString(), StringComparer.Ordinal).ToArray(), attributes = Attributes(v.GetCustomAttributesData()) }).ToArray();
    static object Describe(NullabilityInfo n) => new { read = n.ReadState.ToString(), write = n.WriteState.ToString(), element = n.ElementType is null ? null : Describe(n.ElementType), generic = n.GenericTypeArguments.Select(Describe).ToArray() };
    static object[] Attributes(IList<CustomAttributeData> values) => values.Select(v => (object)new { type = TypeId(v.AttributeType), signature = v.Constructor.ToString(), constructor = v.ConstructorArguments.Select(Argument).ToArray(), named = v.NamedArguments.Select(a => new { a.MemberName, a.IsField, value = Argument(a.TypedValue) }).ToArray() }).ToArray();
    static object Argument(CustomAttributeTypedArgument v) => new { type = TypeId(v.ArgumentType), value = v.Value switch { Type t => TypeId(t), IList<CustomAttributeTypedArgument> a => (object)a.Select(Argument).ToArray(), _ => Constant(v.Value) } };
    static void Validate(JsonNode document)
    {
        if (document["format"]?.GetValue<string>() != "canonical-inertia-behaviors-metadata-v399" || document["scopeSha256"]?.GetValue<string>() != ScopeHash || document["profile"]?.GetValue<string>() != Profile) throw new InvalidDataException("Wrong format or scope provenance.");
        var rows = document["rows"]!.AsArray();
        var actualNames = rows.Select(r => r!["type"]!.GetValue<string>()).ToArray();
        if (rows.Count != Inventory.Length || actualNames.Distinct(StringComparer.Ordinal).Count() != Inventory.Length || !actualNames.Order(StringComparer.Ordinal).SequenceEqual(Names.Order(StringComparer.Ordinal))) throw new InvalidDataException("Output requires the exact authoritative profile unique scoped type identities.");
        foreach (var row in rows)
        {
            var inventory = Inventory.Single(t => t.Type == row!["type"]!.GetValue<string>());
            var memberRows = new[] { "constructors", "methods", "properties", "events", "fields" }.Sum(key => row![key]!.AsArray().Count);
            if (memberRows != inventory.Rows) throw new InvalidDataException("Declared member row count differs from immutable profile inventory: " + inventory.Type);
            if (!JsonNode.DeepEquals(row!["owner"], document["declaredAssembly"]) || !JsonNode.DeepEquals(row["identity"]?["assembly"], document["declaredAssembly"]) || row["identity"]?["name"]?.GetValue<string>() != row["type"]?.GetValue<string>()) throw new InvalidDataException("Row owner/identity must equal the declared assembly and scoped type name.");
        }
    }
    static int Compare(string[] args)
    {
        if (Hash(args[1]) != CanonicalJsonHash) throw new InvalidDataException("Expected metadata must be the pinned canonical 10.0.13 JSON.");
        var expected = JsonNode.Parse(File.ReadAllText(args[1]))!;
        var actual = JsonNode.Parse(File.ReadAllText(args[2]))!;
        Validate(expected); Validate(actual);
        bool exempt = false;
        Normalize(expected["rows"]!); Normalize(actual["rows"]!);
        var differences = new List<object>();
        Diff(expected["rows"], actual["rows"], "$.rows", differences);
        Diff(expected["declaredPublicKey"], actual["declaredPublicKey"], "$.declaredPublicKey", differences);
        Console.WriteLine(Node(new { mode = args[0], result = differences.Count == 0 ? "PASS" : "FAIL", sourceDeclaredOwnerExempt = exempt, differences }).ToJsonString(Json));
        return differences.Count == 0 ? 0 : 1;
    }
    static void RewriteOwner(JsonNode node, JsonNode source, JsonNode expected)
    {
        if (node is JsonObject obj) foreach (var pair in obj.ToArray()) { if (pair.Value is null) continue; if (pair.Key is "owner" or "assembly" && JsonNode.DeepEquals(pair.Value, source)) obj[pair.Key] = expected.DeepClone(); else RewriteOwner(pair.Value, source, expected); }
        else if (node is JsonArray array) foreach (var value in array) if (value is not null) RewriteOwner(value, source, expected);
    }
    static void Normalize(JsonNode node)
    {
        if (node is JsonObject obj) foreach (var pair in obj.ToArray()) { if (pair.Value is null) continue; Normalize(pair.Value); if (pair.Key is "rows" or "methods" or "constructors" or "properties" or "fields" or "explicitMethods" or "events" or "interfaceMappings" or "interfaces" or "constraints" or "other") obj[pair.Key] = new JsonArray(pair.Value.AsArray().Select(v => v?.DeepClone()).OrderBy(v => v?.ToJsonString() ?? "null", StringComparer.Ordinal).ToArray()); }
        else if (node is JsonArray array) foreach (var child in array) if (child is not null) Normalize(child);
    }
    static void Diff(JsonNode? expected, JsonNode? actual, string path, List<object> differences)
    {
        if (JsonNode.DeepEquals(expected, actual)) return;
        if (expected is JsonObject e && actual is JsonObject a) { foreach (var key in e.Select(p => p.Key).Union(a.Select(p => p.Key)).Order(StringComparer.Ordinal)) { if (!e.ContainsKey(key) || !a.ContainsKey(key)) differences.Add(new { path = path + "." + key, expectedPresent = e.ContainsKey(key), actualPresent = a.ContainsKey(key), expected = e[key]?.DeepClone(), actual = a[key]?.DeepClone() }); else Diff(e[key], a[key], path + "." + key, differences); } }
        else if (expected is JsonArray ea && actual is JsonArray aa) { if (ea.Count != aa.Count) differences.Add(new { path, expectedCount = ea.Count, actualCount = aa.Count }); for (int i = 0; i < Math.Min(ea.Count, aa.Count); i++) Diff(ea[i], aa[i], path + "[" + i + "]", differences); }
        else differences.Add(new { path, expected = expected?.DeepClone(), actual = actual?.DeepClone() });
    }
    static string PathOf(JsonNode root, JsonNode target)
    {
        string? Find(JsonNode? node, string path)
        {
            if (ReferenceEquals(node, target)) return path;
            if (node is JsonObject obj) foreach (var pair in obj) { var found = Find(pair.Value, path + "." + pair.Key); if (found is not null) return found; }
            if (node is JsonArray array) for (int i = 0; i < array.Count; i++) { var found = Find(array[i], path + "[" + i + "]"); if (found is not null) return found; }
            return null;
        }
        return Find(root, "$") ?? throw new InvalidDataException("Mutation target not found.");
    }
    static JsonNode Row(JsonNode document, int row) => document["rows"]![row]!;
    static JsonNode Property(JsonNode document, int row, string name) => Row(document, row)["properties"]!.AsArray().Single(p => p!["Name"]!.GetValue<string>() == name)!;
    static JsonNode Method(JsonNode document, int row, string name) => Row(document, row)["methods"]!.AsArray().Single(m => m!["Name"]!.GetValue<string>() == name)!;
    static JsonNode Ctor(JsonNode document, int row) => Row(document, row)["constructors"]!.AsArray().Single()!;
    static JsonNode RawMember(JsonNode document, int row, string collection, string name) => Row(document, row)["metadataSignatures"]![collection]!.AsArray().Single(m => m!["name"]!.GetValue<string>() == name)!;
    static JsonNode Attribute(JsonNode document, string name) => Node(new { type = new { kind = "named", name, assembly = Row(document, 0)["baseType"]!["assembly"]!.DeepClone() }, signature = "Void .ctor()", constructor = Array.Empty<object>(), named = Array.Empty<object>() });
    static bool IsReadonly(JsonNode? attribute) => attribute?["type"]?["name"]?.GetValue<string>() == "System.Runtime.CompilerServices.IsReadOnlyAttribute";
    static bool StructuralMemberControl(string name) => name.StartsWith("type-", StringComparison.Ordinal) && new[] { "-missing-method", "-duplicate-method", "-missing-property", "-duplicate-property", "-extra-public-constructor", "-extra-protected-constructor" }.Any(suffix => name.EndsWith(suffix, StringComparison.Ordinal));
    static string Mutate(JsonNode changed, string name)
    {
        string Change(JsonNode target, string key, object? value)
        {
            var path = PathOf(changed, target) + "." + key;
            target[key] = value is null ? null : Node(value);
            return path;
        }
        string Flags(JsonNode target, int bit = 16) => Change(target, "Attributes", target["Attributes"]!.GetValue<int>() ^ bit);
        string Append(JsonNode array, JsonNode value) { var path = PathOf(changed, array); array.AsArray().Add(value); return path; }
        string Remove(JsonNode array) { var path = PathOf(changed, array); array.AsArray().RemoveAt(0); return path; }
        string ToggleReadonly(JsonNode target)
        {
            var attributes = target["attributes"]!.AsArray();
            var path = PathOf(changed, attributes);
            var existing = attributes.SingleOrDefault(IsReadonly);
            if (existing is null) attributes.Add(Attribute(changed, "System.Runtime.CompilerServices.IsReadOnlyAttribute"));
            else attributes.Remove(existing);
            return path;
        }
        JsonNode FixtureInterface(int index) => Node(new { kind = "named", name = "MUTATED.Interface", assembly = Row(changed, index)["owner"]!.DeepClone() });
        JsonNode FixtureParameter() => Method(changed, 1, "set_DesiredDeceleration")["parameters"]![0]!.DeepClone();
        JsonNode RawAttribute() => Node(new { name = ".ctor", declaringType = Attribute(changed, "MUTATED.Attribute")["type"]!.DeepClone() });
        if (name.StartsWith("reference-", StringComparison.Ordinal))
        {
            var reference = FindReference(changed) ?? throw new InvalidDataException("Canonical metadata requires genuine raw AssemblyRef signatures.");
            return name switch {
                "reference-name" => Change(reference, "name", "MUTATED.Dependency"),
                "reference-version" => Change(reference, "version", "9.9.9.9"),
                "reference-culture" => Change(reference, "culture", "fr-FR"),
                "reference-public-key-token" => Change(reference, "publicKeyToken", "0011223344556677"),
                "reference-flags" => Change(reference, "flags", reference["flags"]!.GetValue<int>() ^ 256),
                "reference-content-type" => Change(reference, "contentType", reference["contentType"]!.GetValue<int>() ^ 1),
                "reference-type-name" => Change(reference.Parent!, "referenceName", "MUTATED.ExternalType"),
                _ => throw new InvalidDataException("Unknown reference control.") };
        }
        if (name == "assembly-public-key") return Change(changed, "declaredPublicKey", "0011223344556677");
        if (name.StartsWith("assembly-", StringComparison.Ordinal))
        {
            var declared = changed["declaredAssembly"]!.DeepClone(); var replacement = declared.DeepClone();
            switch (name) {
                case "assembly-name": replacement["name"] = "MUTATED.Owner"; break;
                case "assembly-version": replacement["version"] = "9.9.9.9"; break;
                case "assembly-token": replacement["publicKeyToken"] = "0011223344556677"; break;
                case "assembly-culture": replacement["culture"] = "fr-FR"; break;
                case "assembly-flags": replacement["flags"] = declared["flags"]!.GetValue<int>() ^ 256; break;
                case "assembly-content-type": replacement["contentType"] = declared["contentType"]!.GetValue<int>() ^ 1; break;
                default: throw new InvalidDataException("Unknown owner control."); }
            RewriteOwner(changed["rows"]!, declared, replacement); changed["declaredAssembly"] = replacement; return "";
        }
        var parts = name.Split('-');
        var r = int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
        var row = Row(changed, r);
        if (parts[0] == "type")
        {
            var operation = string.Join('-', parts[2..]);
            if (operation is "extra-public-constructor" or "extra-protected-constructor")
            {
                var added = Ctor(changed, 1).DeepClone();
                added["Attributes"] = (added["Attributes"]!.GetValue<int>() & ~7) | (operation == "extra-public-constructor" ? 6 : 4);
                return Append(row["constructors"]!, added);
            }
            return operation switch {
                "flags" => Flags(row, r == 0 ? 128 : 256),
                "base-name" => Change(row["baseType"]!, "name", "MUTATED.Base"),
                "raw-base-name" => Change(row["metadataSignatures"]!["baseType"]!, "name", "MUTATED.Base"),
                "arity" => Append(row["genericParameters"]!, Node(new { Name = "MUTATED", GenericParameterPosition = 0 })),
                "interface" => Append(row["interfaces"]!, FixtureInterface(r)),
                "raw-interface" => Append(row["metadataSignatures"]!["interfaces"]!, FixtureInterface(r)),
                "explicit-method" => Append(row["explicitMethods"]!, Method(changed, 1, "get_DesiredDeceleration").DeepClone()),
                "interface-mapping" => Append(row["interfaceMappings"]!, Node(new { kind = "MUTATED", declaration = FixtureInterface(r) })),
                "readonly-attribute" => ToggleReadonly(row),
                "attribute" => Append(row["attributes"]!, Attribute(changed, "MUTATED.TypeAttribute")),
                "raw-attribute-constructor" => Append(row["metadataSignatures"]!["attributeConstructors"]!, RawAttribute()),
                "missing-row" => RemoveAt(changed["rows"]!, r),
                "duplicate-row" => Append(changed["rows"]!, row.DeepClone()),
                "missing-method" => Remove(row["methods"]!),
                "duplicate-method" => Append(row["methods"]!, row["methods"]![0]!.DeepClone()),
                "missing-property" => Remove(row["properties"]!),
                "duplicate-property" => Append(row["properties"]!, row["properties"]![0]!.DeepClone()),
                "constructor-flags" => Flags(Ctor(changed, r)),
                "constructor-implementation" => Change(Ctor(changed, r), "implementation", Ctor(changed, r)["implementation"]!.GetValue<int>() ^ 8),
                "constructor-calling-convention" => Change(Ctor(changed, r), "callingConvention", Ctor(changed, r)["callingConvention"]!.GetValue<int>() ^ 2),
                "constructor-extra-parameter" => Append(Ctor(changed, r)["parameters"]!, FixtureParameter()),
                "constructor-attribute" => Append(Ctor(changed, r)["attributes"]!, Attribute(changed, "MUTATED.ConstructorAttribute")),
                "raw-constructor-header" => Change(RawMember(changed, r, "methods", ".ctor")["signature"]!, "header", 0),
                "raw-constructor-parameter-count" => Change(RawMember(changed, r, "methods", ".ctor")["signature"]!, "RequiredParameterCount", 1),
                "raw-constructor-return" => Change(RawMember(changed, r, "methods", ".ctor")["signature"]!["returns"]!, "name", "System.Single"),
                "raw-constructor-attribute-constructor" => Append(RawMember(changed, r, "methods", ".ctor")["attributeConstructors"]!, RawAttribute()),
                _ => throw new InvalidDataException("Unknown type control: " + name) };
        }
        if (parts[0] != "property") throw new InvalidDataException("Unknown control: " + name);
        var prop = parts[2];
        var p = Property(changed, r, prop);
        var getter = Method(changed, r, "get_" + prop);
        var setter = Method(changed, r, "set_" + prop);
        var parameter = setter["parameters"]![0]!;
        var rawGetter = RawMember(changed, r, "methods", "get_" + prop);
        var rawSetter = RawMember(changed, r, "methods", "set_" + prop);
        var rawProperty = RawMember(changed, r, "properties", prop);
        return string.Join('-', parts[3..]) switch {
            "name" => Change(p, "Name", "MUTATED"),
            "type" => Change(p["type"]!, "name", "System.Double"),
            "flags" => Flags(p, 512),
            "getter-null" => Change(p, "getter", null),
            "setter-null" => Change(p, "setter", null),
            "getter-association" => Change(p["getter"]!["method"]!, "Name", "MUTATED.getter"),
            "setter-association" => Change(p["setter"]!["method"]!, "Name", "MUTATED.setter"),
            "attribute" => Append(p["attributes"]!, Attribute(changed, "MUTATED.PropertyAttribute")),
            "readonly-attribute" => ToggleReadonly(p),
            "nullability" => Change(p["nullable"]!, "read", "Nullable"),
            "raw-name" => Change(rawProperty, "name", "MUTATED"),
            "raw-type" => Change(rawProperty["signature"]!["returns"]!, "name", "System.Double"),
            "raw-header" => Change(rawProperty["signature"]!, "header", rawProperty["signature"]!["header"]!.GetValue<int>() ^ 32),
            "raw-attribute-constructor" => Append(rawProperty["attributeConstructors"]!, RawAttribute()),
            "getter-name" => Change(getter, "Name", "MUTATED"),
            "getter-flags" => Flags(getter, 32),
            "getter-implementation" => Change(getter, "implementation", getter["implementation"]!.GetValue<int>() ^ 8),
            "getter-calling-convention" => Change(getter, "callingConvention", getter["callingConvention"]!.GetValue<int>() ^ 2),
            "getter-readonly-attribute" => ToggleReadonly(getter),
            "getter-associated-readonly-attribute" => ToggleReadonly(p["getter"]!["method"]!),
            "getter-attribute" => Append(getter["attributes"]!, Attribute(changed, "MUTATED.GetterAttribute")),
            "getter-return-type" => Change(getter["returns"]!["type"]!, "name", "System.Double"),
            "getter-return-name" => Change(getter["returns"]!, "Name", "MUTATED"),
            "getter-return-flags" => Flags(getter["returns"]!),
            "getter-return-attribute" => Append(getter["returns"]!["attributes"]!, Attribute(changed, "MUTATED.ReturnAttribute")),
            "getter-return-required-modifier" => Append(getter["returns"]!["requiredModifiers"]!, row["identity"]!.DeepClone()),
            "getter-return-optional-modifier" => Append(getter["returns"]!["optionalModifiers"]!, row["identity"]!.DeepClone()),
            "getter-return-nullability" => Change(getter["returns"]!["nullable"]!, "read", "Nullable"),
            "getter-extra-parameter" => Append(getter["parameters"]!, FixtureParameter()),
            "raw-getter-name" => Change(rawGetter, "name", "MUTATED"),
            "raw-getter-header" => Change(rawGetter["signature"]!, "header", rawGetter["signature"]!["header"]!.GetValue<int>() ^ 32),
            "raw-getter-return" => Change(rawGetter["signature"]!["returns"]!, "name", "System.Double"),
            "raw-getter-attribute-constructor" => Append(rawGetter["attributeConstructors"]!, RawAttribute()),
            "setter-name" => Change(setter, "Name", "MUTATED"),
            "setter-flags" => Flags(setter, 32),
            "setter-implementation" => Change(setter, "implementation", setter["implementation"]!.GetValue<int>() ^ 8),
            "setter-calling-convention" => Change(setter, "callingConvention", setter["callingConvention"]!.GetValue<int>() ^ 2),
            "setter-readonly-attribute" => ToggleReadonly(setter),
            "setter-associated-readonly-attribute" => ToggleReadonly(p["setter"]!["method"]!),
            "setter-attribute" => Append(setter["attributes"]!, Attribute(changed, "MUTATED.SetterAttribute")),
            "setter-return-type" => Change(setter["returns"]!["type"]!, "name", "System.Single"),
            "setter-return-attribute" => Append(setter["returns"]!["attributes"]!, Attribute(changed, "MUTATED.ReturnAttribute")),
            "setter-value-name" => Change(parameter, "Name", "MUTATED"),
            "setter-value-type" => Change(parameter["type"]!, "name", "System.Double"),
            "setter-value-flags" => Flags(parameter),
            "setter-value-default" => Change(parameter, "defaultValue", 7),
            "setter-value-has-default" => Change(parameter, "HasDefaultValue", true),
            "setter-value-nullability" => Change(parameter["nullable"]!, "read", "Nullable"),
            "setter-value-attribute" => Append(parameter["attributes"]!, Attribute(changed, "MUTATED.ParameterAttribute")),
            "setter-value-params" => Append(parameter["attributes"]!, Attribute(changed, "System.ParamArrayAttribute")),
            "setter-value-array" => Change(parameter, "type", new { kind = "array", rank = 1, szArray = true, element = parameter["type"]!.DeepClone() }),
            "setter-value-required-modifier" => Append(parameter["requiredModifiers"]!, row["identity"]!.DeepClone()),
            "setter-value-optional-modifier" => Append(parameter["optionalModifiers"]!, row["identity"]!.DeepClone()),
            "raw-setter-name" => Change(rawSetter, "name", "MUTATED"),
            "raw-setter-header" => Change(rawSetter["signature"]!, "header", rawSetter["signature"]!["header"]!.GetValue<int>() ^ 32),
            "raw-setter-parameter-count" => Change(rawSetter["signature"]!, "RequiredParameterCount", 0),
            "raw-setter-return" => Change(rawSetter["signature"]!["returns"]!, "name", "System.Single"),
            "raw-setter-parameter" => Change(rawSetter["signature"]!["parameters"]![0]!, "name", "System.Double"),
            "raw-setter-attribute-constructor" => Append(rawSetter["attributeConstructors"]!, RawAttribute()),
            "raw-setter-parameter-attribute-constructor" => Append(rawSetter["parameterAttributes"]!.AsArray().Single(a => a!["SequenceNumber"]!.GetValue<int>() == 1)!["attributeConstructors"]!, RawAttribute()),
            _ => throw new InvalidDataException("Unknown property control: " + name) };
        string RemoveAt(JsonNode array, int index) { var path = PathOf(changed, array); array.AsArray().RemoveAt(index); return path; }
    }
    static void ValidateMappingContexts(JsonNode document)
    {
        var owner = document["declaredAssembly"]!;
        if (owner["name"]!.GetValue<string>() != Owner || owner["version"]!.GetValue<string>() != "10.0.0.0" || owner["culture"]!.GetValue<string>() != "" || owner["publicKeyToken"]!.GetValue<string>() != "b77a5c561934e089" || owner["flags"]!.GetValue<int>() != 1 || owner["contentType"]!.GetValue<int>() != 0 || document["declaredPublicKey"]!.GetValue<string>() != "00000000000000000400000000000000") throw new InvalidDataException("Canonical manipulations owner identity differs.");
        for (var r = 0; r < Inventory.Length; r++)
        {
            var row = Row(document, r);
            if (row["type"]!.GetValue<string>() != Inventory[r].Type || row["Attributes"]!.GetValue<int>() != (int)(TypeAttributes.Public | TypeAttributes.BeforeFieldInit | (r == 0 ? TypeAttributes.Abstract : TypeAttributes.Sealed))) throw new InvalidDataException("Canonical inertia type ordering/flags differ.");
            if (r == 0 ? row["baseType"]!["name"]!.GetValue<string>() != "System.Object" : !JsonNode.DeepEquals(row["baseType"], Row(document, 0)["identity"])) throw new InvalidDataException("Canonical inertia base identity differs.");
            foreach (var key in new[] { "genericParameters", "interfaces", "explicitMethods", "interfaceMappings", "fields", "events" }) if (row[key]!.AsArray().Count != 0) throw new InvalidDataException("Canonical inertia contract requires no " + key);
            if (row["metadataSignatures"]!["interfaces"]!.AsArray().Count != 0 || row["metadataSignatures"]!["genericParameters"]!.AsArray().Count != 0) throw new InvalidDataException("Canonical raw interface/generic contexts differ.");
            var properties = PropertyNames[r];
            if (row["constructors"]!.AsArray().Count != (r == 0 ? 0 : 1) || row["methods"]!.AsArray().Count != 2 * properties.Length || row["properties"]!.AsArray().Count != properties.Length || !row["properties"]!.AsArray().Select(p => p!["Name"]!.GetValue<string>()).Order(StringComparer.Ordinal).SequenceEqual(properties.Order(StringComparer.Ordinal))) throw new InvalidDataException("Canonical inertia constructor/accessor/property shape differs; no public/protected base constructor is allowed.");
            if (r > 0)
            {
                var ctor = Ctor(document, r);
                if (ctor["Name"]!.GetValue<string>() != ".ctor" || ctor["Attributes"]!.GetValue<int>() != (int)(MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName) || ctor["parameters"]!.AsArray().Count != 0 || ctor["genericParameters"]!.AsArray().Count != 0 || ctor["returns"] is not null) throw new InvalidDataException("Canonical behaviors require exactly a public parameterless constructor with exact constructor attributes.");
            }
            foreach (var prop in properties)
            {
                var property = Property(document, r, prop);
                if (property["type"]!["name"]!.GetValue<string>() != "System.Single" || property["Attributes"]!.GetValue<int>() != 0 || property["indexParameters"]!.AsArray().Count != 0) throw new InvalidDataException("Canonical properties are non-indexed read/write float properties with no metadata flags.");
                foreach (var operation in new[] { "getter", "setter" })
                {
                    var setter = operation == "setter";
                    var method = Method(document, r, (setter ? "set_" : "get_") + prop);
                    if (method["Attributes"]!.GetValue<int>() != (int)(MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName) || method["genericParameters"]!.AsArray().Count != 0 || method["parameters"]!.AsArray().Count != (setter ? 1 : 0) || method["returns"]!["type"]!["name"]!.GetValue<string>() != (setter ? "System.Void" : "System.Single") || !JsonNode.DeepEquals(property[operation]?["method"], method) || !JsonNode.DeepEquals(property[operation]?["declaringType"], row["identity"])) throw new InvalidDataException("Canonical accessor names, flags, float returns and complete associations differ.");
                    if (setter)
                    {
                        var parameter = method["parameters"]![0]!;
                        if (parameter["Name"]!.GetValue<string>() != "value" || parameter["type"]!["name"]!.GetValue<string>() != "System.Single" || parameter["Attributes"]!.GetValue<int>() != 0 || parameter["HasDefaultValue"]!.GetValue<bool>() || parameter["defaultValue"] is not null || parameter["attributes"]!.AsArray().Count != 0) throw new InvalidDataException("Canonical setters require one ordinary float value parameter, no defaults/params/flags.");
                    }
                }
            }
        }
        if (FindReference(document) is null) throw new InvalidDataException("Canonical raw AssemblyRef identities are required; no guessed fallback.");
    }
    static int NegativeFixtures(string file, string destination)
    {
        if (Hash(file) != CanonicalJsonHash) throw new InvalidDataException("Controls require the pinned canonical 10.0.13 JSON.");
        if (Directory.Exists(destination) || File.Exists(destination)) throw new InvalidDataException("Control destination must not exist.");
        Directory.CreateDirectory(destination);
        var baseline = JsonNode.Parse(File.ReadAllText(file))!;
        Validate(baseline);
        ValidateMappingContexts(baseline);
        if (baseline["declaredAssembly"]!["name"]!.GetValue<string>() != Owner || FindReference(baseline) is null) throw new InvalidDataException("Pinned canonical metadata requires the System.Windows.Input.Manipulations owner and genuine raw AssemblyRef identities.");
        var receipts = new List<object>();
        foreach (var name in ControlNames)
        {
            var changed = baseline.DeepClone();
            var expectedPath = Mutate(changed, name);
            var probeDifferences = new List<object>(); Diff(baseline, changed, "$", probeDifferences);
            var probes = Node(probeDifferences).AsArray();
            if (probes.Count == 0) throw new InvalidDataException(name + ": control must mutate canonical metadata.");
            if (expectedPath.Length > 0 && probes.Any(probe => {
                var path = probe!["path"]!.GetValue<string>();
                return path != expectedPath && !path.StartsWith(expectedPath + ".", StringComparison.Ordinal) && !path.StartsWith(expectedPath + "[", StringComparison.Ordinal);
            })) throw new InvalidDataException(name + ": changed metadata outside the exact intended mutation subtree.");
            if (name.StartsWith("assembly-", StringComparison.Ordinal) && name != "assembly-public-key")
            {
                var key = name switch { "assembly-name" => "name", "assembly-version" => "version", "assembly-token" => "publicKeyToken", "assembly-culture" => "culture", "assembly-flags" => "flags", "assembly-content-type" => "contentType", _ => throw new InvalidDataException("Unknown owner control.") };
                foreach (var probe in probes)
                {
                    var path = probe!["path"]!.GetValue<string>();
                    if (!path.EndsWith("." + key, StringComparison.Ordinal) || !JsonNode.DeepEquals(probe["expected"], baseline["declaredAssembly"]![key]) || !JsonNode.DeepEquals(probe["actual"], changed["declaredAssembly"]![key])) throw new InvalidDataException("Coherent owner mutation changed an unrelated path.");
                }
                if (probes.Count == 0 || !probes.Any(p => p!["path"]!.GetValue<string>() == "$.declaredAssembly." + key)) throw new InvalidDataException("Coherent owner mutation omitted declared identity.");
            }
            var output = Path.Combine(destination, name + ".json"); File.WriteAllText(output, changed.ToJsonString(Json));
            foreach (var mode in new[] { "--compare", "--compare-source" })
            {
                var result = RejectControl(mode, file, output, name);
                receipts.Add(new { fixture = name, mode, baseline = "pinned canonical; genuine raw references only", result = "EXPECTED_REJECTION_PASS", soleExpectedMutationPath = expectedPath.Length == 0 ? null : expectedPath, mutationPaths = probes.Select(p => p!["path"]!.GetValue<string>()).ToArray(), exitCode = result });
            }
            Console.WriteLine(name + ": exact intended mutation and both-mode rejection PASS");
        }
        var source = baseline.DeepClone();
        var declaredOwner = source["declaredAssembly"]!.DeepClone();
        var sourceOwner = declaredOwner.DeepClone(); sourceOwner["name"] = "SourceContractProbe";
        RewriteOwner(source["rows"]!, declaredOwner, sourceOwner); source["declaredAssembly"] = sourceOwner;
        var sourceFile = Path.Combine(destination, "source-owner.json"); File.WriteAllText(sourceFile, source.ToJsonString(Json));
        if (Compare(["--compare-source", file, sourceFile]) != 1 || Compare(["--compare", file, sourceFile]) != 1) throw new InvalidDataException("Foreign source owner rejection failed.");
        File.WriteAllText(Path.Combine(destination, "control-receipt.json"), Node(new { profile = Profile, result = "PASS", negativeControlCount = ControlNames.Length, controlNames = ControlNames, controls = receipts, foreignOwnerFixture = "source-owner.json", sourceOwnerBoundary = "Both modes reject foreign owner identities; no owner exemptions. Same-name owner version and genuine raw AssemblyRef mutations reject in both modes." }).ToJsonString(Json));
        return 0;
    }
    static int RejectControl(string mode, string baseline, string candidate, string name)
    {
        try
        {
            var result = Compare([mode, baseline, candidate]);
            if (result != 1) throw new InvalidDataException("Mutation escaped: " + name + mode);
            return result;
        }
        catch (InvalidDataException e)
        {
            var expected = name.EndsWith("-missing-row", StringComparison.Ordinal) || name.EndsWith("-duplicate-row", StringComparison.Ordinal) ? "Output requires the exact authoritative profile unique scoped type identities." :
                StructuralMemberControl(name) ? "Declared member row count differs from immutable profile inventory: " + Inventory[int.Parse(name.Split('-')[1], System.Globalization.CultureInfo.InvariantCulture)].Type : null;
            if (expected is null || e.Message != expected) throw;
            return 2;
        }
    }
    static JsonNode? FindReference(JsonNode node)
    {
        if (node is JsonObject obj)
        {
            if (obj["referenceAssembly"] is JsonNode reference) return reference;
            foreach (var pair in obj) if (pair.Value is not null && FindReference(pair.Value) is JsonNode found) return found;
        }
        else if (node is JsonArray array) foreach (var value in array) if (value is not null && FindReference(value) is JsonNode found) return found;
        return null;
    }
    static int VerifyPreparation(string destination)
    {
        if (string.Equals(CanonicalJsonHash, "PENDING", StringComparison.Ordinal)) throw new InvalidDataException("HOLD: root must extract, inspect, pin canonical JSON SHA256 and rebuild before preparation verification.");
        destination = Path.GetFullPath(destination);
        if (Directory.Exists(destination) || File.Exists(destination)) throw new InvalidDataException("Preparation destination must not exist.");
        Directory.CreateDirectory(destination);
        var records = "validation/InertiaBehaviorMetadataV399/records/";
        var trustedSnapshot = records + "Program.trusted-v375.cs.txt";
        if (Hash(trustedSnapshot) != TrustedEngineFileHash || Hash("validation/ManipulatorMetadataV375/Program.cs") != TrustedEngineFileHash || Hash("validation/ManipulationsCohortV371/Contract/deferred-inertia-reference.jsonl") != FrozenInventoryHash || Hash(records + "frozen-declaration-inventory.jsonl") != FrozenInventoryHash || Hash("validation/ManipulationsCohortV371/Contract/owner-reference.json") != FrozenOwnerHash || Hash(records + "frozen-owner-reference.json") != FrozenOwnerHash)
            throw new InvalidDataException("Pinned trusted engine or frozen inventory changed.");
        var originalEngine = File.ReadAllText(trustedSnapshot);
        var ownEngine = File.ReadAllText("validation/InertiaBehaviorMetadataV399/Program.cs");
        string Section(string source, string start, string? end)
        {
            int begin = source.IndexOf(start, StringComparison.Ordinal);
            int finish = end is null ? source.Length : source.IndexOf(end, begin + start.Length, StringComparison.Ordinal);
            if (begin < 0 || finish < begin) throw new InvalidDataException("Engine boundary missing.");
            return source[begin..finish];
        }
        string SectionHash(string section) => Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(section)));
        var preservation = new List<object>();
        foreach (var (label, start, end) in new (string, string, string?)[] {
            ("serialization", "    static object Row(", "    static void Validate("),
            ("normalization-and-diff", "    static void Normalize(", "    static string PathOf("),
            ("pe-signatures-and-interface-mapping", "\n// Reads ECMA-335", null) })
        {
            var original = Section(originalEngine, start, end);
            var own = Section(ownEngine, start, end);
            if (original != own || (label == "pe-signatures-and-interface-mapping" && SectionHash(own) != MappingEngineHash)) throw new InvalidDataException("Trusted engine section changed: " + label);
            preservation.Add(new { label, sourceSha256 = SectionHash(original), cloneSha256 = SectionHash(own), byteIdentical = true });
        }
        File.WriteAllText(Path.Combine(destination, "engine-preservation.json"), Node(new { original = "validation/ManipulatorMetadataV375/Program.cs", clone = "validation/InertiaBehaviorMetadataV399/Program.cs", engineVersion = MappingEngineVersion, trustedSourceSha256 = TrustedEngineFileHash, frozenInventorySha256 = FrozenInventoryHash, sections = preservation, intentionalChanges = "Immutable four-type forty-two-row scope, cohort controls and preparation runner; all three trusted engine sections unchanged; no owner exemptions." }).ToJsonString(Json));
        var invocations = new List<object>();
        int Invoke(string label, params string[] arguments)
        {
            var start = new System.Diagnostics.ProcessStartInfo("/workspace/toolchains/dotnet/dotnet") { RedirectStandardOutput = true, RedirectStandardError = true };
            start.ArgumentList.Add(typeof(Gate).Assembly.Location);
            foreach (var argument in arguments) start.ArgumentList.Add(argument);
            start.Environment["DOTNET_PROCESSOR_COUNT"] = "2";
            using var process = System.Diagnostics.Process.Start(start)!;
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            process.WaitForExit();
            File.WriteAllText(Path.Combine(destination, label + ".stdout"), stdout.GetAwaiter().GetResult());
            File.WriteAllText(Path.Combine(destination, label + ".stderr"), stderr.GetAwaiter().GetResult());
            invocations.Add(new { label, arguments, exitCode = process.ExitCode });
            return process.ExitCode;
        }
        if (Invoke("canonical-1") != 0 || Invoke("canonical-2") != 0) throw new InvalidDataException("Canonical extraction failed.");
        var first = Path.Combine(destination, "canonical-1.stdout");
        var second = Path.Combine(destination, "canonical-2.stdout");
        if (Hash(first) != CanonicalJsonHash || Hash(second) != CanonicalJsonHash || !File.ReadAllBytes(first).SequenceEqual(File.ReadAllBytes(second))) throw new InvalidDataException("Canonical twice must match the pinned hash and exact bytes.");
        ValidateMappingContexts(JsonNode.Parse(File.ReadAllText(first))!);
        if (Invoke("self-compare", "--compare", first, second) != 0 || Invoke("self-source-compare", "--compare-source", first, second) != 0) throw new InvalidDataException("Self comparison failed.");
        var controls = Path.Combine(destination, "controls");
        if (Invoke("negative-controls", "--negative-fixtures", first, controls) != 0) throw new InvalidDataException("Control generation failed.");
        var receipt = JsonNode.Parse(File.ReadAllText(Path.Combine(controls, "control-receipt.json")))!;
        if (receipt["negativeControlCount"]!.GetValue<int>() != ControlNames.Length || !receipt["controlNames"]!.AsArray().Select(n => n!.GetValue<string>()).SequenceEqual(ControlNames) || receipt["controls"]!.AsArray().Count != ControlNames.Length * 2) throw new InvalidDataException("Control receipt must match the complete compiled inventory in both modes.");
        foreach (var name in ControlNames)
        {
            foreach (var mode in new[] { "--compare", "--compare-source" })
            {
                var expectedExit = name.EndsWith("-missing-row", StringComparison.Ordinal) || name.EndsWith("-duplicate-row", StringComparison.Ordinal) || StructuralMemberControl(name) ? 2 : 1;
                if (Invoke(name + mode, mode, first, Path.Combine(controls, name + ".json")) != expectedExit) throw new InvalidDataException("Independent control had the wrong rejection: " + name + mode);
            }
        }
        foreach (var mode in new[] { "--compare", "--compare-source" })
            if (Invoke("foreign-owner" + mode, mode, first, Path.Combine(controls, "source-owner.json")) != 1) throw new InvalidDataException("Foreign owner did not receive a metadata-difference rejection.");
        string[][] unsupported = [["--types", "System.Windows.Input.Manipulations.InertiaParameters2D"], ["--scope", "all"], ["--owner", "PresentationFramework"], ["--profile", "virtualization-cache-length"], ["--profile", "all"], ["--profile", Profile, "--types", "System.Windows.Input.Manipulations.InertiaParameters2D"], ["--profile", Profile, "--owner", "PresentationFramework"], ["--profile", Profile, "--scope", "all"], ["--profile"], ["--compare", first], ["--negative-fixtures", first]];
        for (var i = 0; i < unsupported.Length; i++) if (Invoke("unsupported-" + i, unsupported[i]) != 2) throw new InvalidDataException("Unsupported argument escaped.");
        foreach (var mode in new[] { "--compare", "--compare-source" })
            if (Invoke("unpinned-expected" + mode, mode, Path.Combine(controls, "property-1-DesiredDeceleration-setter-value-array.json"), second) != 2) throw new InvalidDataException("Unpinned expected metadata escaped.");
        File.WriteAllText(Path.Combine(destination, "reproduction-receipt.json"), Node(new { result = "PASS", canonicalPeSha256 = CanonicalPeHash, canonicalJsonSha256 = Hash(first), canonicalTwiceByteIdentical = File.ReadAllBytes(first).SequenceEqual(File.ReadAllBytes(second)), scopeSha256 = ScopeHash, typeCount = Inventory.Length, memberRows = Inventory.Sum(t => t.Rows), negativeControlCount = ControlNames.Length, controlNames = ControlNames, controlsIndependentlyReinvokedInBothModes = true, ownerExemptions = false, unsupportedArgumentCount = unsupported.Length, expectedHashPinControl = "PASS in both modes", invocations, limitation = "Metadata helper preparation only. No product builds/tests, actual extraction or behavioral parity claim." }).ToJsonString(Json));
        Console.WriteLine("Preparation PASS: canonical twice, all controls in both modes, owner rejection, immutable scope and expected pin.");
        return 0;
    }
}

// Reads ECMA-335 MethodImpl tables and signatures only. No method RVA/body access.
internal sealed class MappingReader(MetadataReader reader, Assembly assembly)
{
    readonly SignatureProvider provider = new(reader, assembly);
    internal object Signatures(Type type)
    {
        var raw = new SignatureProvider(reader, assembly, true);
        var definition = reader.GetTypeDefinition((TypeDefinitionHandle)MetadataTokens.Handle(type.MetadataToken));
        var methods = type.GetMethods(Gate.All).Where(m => Gate.Accessible(m) || (m.IsPrivate && m.IsVirtual && m.IsFinal)).Cast<MethodBase>().Concat(type.GetConstructors(Gate.All).Where(Gate.Accessible)).ToArray();
        var methodTokens = methods.Select(m => m.MetadataToken).ToHashSet();
        var fieldTokens = type.GetFields(Gate.All).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly || f.IsFamilyAndAssembly).Select(f => f.MetadataToken).ToHashSet();
        var propertyTokens = type.GetProperties(Gate.All).Where(p => p.GetAccessors(true).Any(Gate.Accessible)).Select(p => p.MetadataToken).ToHashSet();
        var eventTokens = type.GetEvents(Gate.All).Where(e => new[] { e.GetAddMethod(true), e.GetRemoveMethod(true), e.GetRaiseMethod(true) }.Any(m => m is not null && Gate.Accessible(m))).Select(e => e.MetadataToken).ToHashSet();
        var context = new GenericContext(type, "");
        object RawAttributes(CustomAttributeHandleCollection handles) => handles.Select(h => Method(reader.GetCustomAttribute(h).Constructor, type, raw)).ToArray();
        object Constraints(GenericParameterHandleCollection handles, GenericContext genericContext) => handles.Select(h => { var p = reader.GetGenericParameter(h); return new { name = reader.GetString(p.Name), p.Index, p.Attributes, constraints = p.GetConstraints().Select(c => raw.FromHandle(reader.GetGenericParameterConstraint(c).Type, genericContext)).ToArray(), attributeConstructors = RawAttributes(p.GetCustomAttributes()) }; }).ToArray();
        return new
        {
            attributeConstructors = RawAttributes(definition.GetCustomAttributes()),
            baseType = definition.BaseType.IsNil ? null : raw.FromHandle(definition.BaseType, context),
            interfaces = definition.GetInterfaceImplementations().Select(h => raw.FromHandle(reader.GetInterfaceImplementation(h).Interface, context)).ToArray(),
            genericParameters = Constraints(definition.GetGenericParameters(), context),
            methods = definition.GetMethods().Where(h => methodTokens.Contains(MetadataTokens.GetToken(h))).Select(h => { var m = reader.GetMethodDefinition(h); var name = reader.GetString(m.Name); var genericContext = new GenericContext(type, name); return new { name, signature = Signature(m.DecodeSignature(raw, genericContext)), genericParameters = Constraints(m.GetGenericParameters(), genericContext), attributeConstructors = RawAttributes(m.GetCustomAttributes()), parameterAttributes = m.GetParameters().Select(ph => { var p = reader.GetParameter(ph); return new { p.SequenceNumber, attributeConstructors = RawAttributes(p.GetCustomAttributes()) }; }).ToArray() }; }).ToArray(),
            fields = definition.GetFields().Where(h => fieldTokens.Contains(MetadataTokens.GetToken(h))).Select(h => { var f = reader.GetFieldDefinition(h); return new { name = reader.GetString(f.Name), signature = f.DecodeSignature(raw, context), attributeConstructors = RawAttributes(f.GetCustomAttributes()) }; }).ToArray(),
            properties = definition.GetProperties().Where(h => propertyTokens.Contains(MetadataTokens.GetToken(h))).Select(h => { var p = reader.GetPropertyDefinition(h); return new { name = reader.GetString(p.Name), signature = Signature(p.DecodeSignature(raw, context)), attributeConstructors = RawAttributes(p.GetCustomAttributes()) }; }).ToArray(),
            events = definition.GetEvents().Where(h => eventTokens.Contains(MetadataTokens.GetToken(h))).Select(h => { var e = reader.GetEventDefinition(h); return new { name = reader.GetString(e.Name), signature = raw.FromHandle(e.Type, context), attributeConstructors = RawAttributes(e.GetCustomAttributes()) }; }).ToArray(),
        };
    }
    static object Signature(MethodSignature<JsonNode> s) => new { header = s.Header.RawValue, s.GenericParameterCount, s.RequiredParameterCount, returns = s.ReturnType, parameters = s.ParameterTypes.ToArray() };
    internal object[] For(Type type)
    {
        var definition = reader.GetTypeDefinition((TypeDefinitionHandle)MetadataTokens.Handle(type.MetadataToken));
        var explicitMappings = definition.GetMethodImplementations().Select(handle =>
        {
            var implementation = reader.GetMethodImplementation(handle);
            var raw = new SignatureProvider(reader, assembly, true);
            return Gate.Node(new { kind = "MethodImpl", declaration = Method(implementation.MethodDeclaration, type), body = Method(implementation.MethodBody, type), metadataDeclaration = Method(implementation.MethodDeclaration, type, raw), metadataBody = Method(implementation.MethodBody, type, raw) });
        }).ToArray();
        var mappings = explicitMappings.Cast<object>().ToList();
        foreach (var contract in type.GetInterfaces())
        foreach (var member in contract.GetMethods(Gate.All))
        {
            if (explicitMappings.Any(m => m["declaration"]!["name"]!.GetValue<string>() == member.Name && JsonNode.DeepEquals(m["declaration"]!["declaringType"], Gate.TypeId(contract)))) continue;
            var candidates = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                .Where(m => m.Name == member.Name && m.IsStatic == member.IsStatic && m.GetGenericArguments().Length == member.GetGenericArguments().Length)
                .Where(m => JsonNode.DeepEquals(Gate.Node(m.GetParameters().Select(p => Gate.Shape(p.ParameterType)).ToArray()), Gate.Node(member.GetParameters().Select(p => Gate.Shape(p.ParameterType)).ToArray())))
                .Where(m => JsonNode.DeepEquals(Gate.Node(Gate.Shape(m.ReturnType)), Gate.Node(Gate.Shape(member.ReturnType)))).ToArray();
            if (candidates.Length == 0 && type.BaseType is Type parent && parent.GetInterfaces().Any(i => JsonNode.DeepEquals(Gate.TypeId(i), Gate.TypeId(contract))))
            {
                using var parentPe = new PEReader(File.OpenRead(parent.Assembly.Location), PEStreamOptions.PrefetchMetadata);
                var inherited = new MappingReader(parentPe.GetMetadataReader(), parent.Assembly).For(parent).Select(Gate.Node)
                    .Single(m => m["declaration"]!["name"]!.GetValue<string>() == member.Name && JsonNode.DeepEquals(m["declaration"]!["declaringType"], Gate.TypeId(contract)));
                mappings.Add(new { kind = "Inherited", inheritedFrom = Gate.TypeId(parent), declaration = inherited["declaration"]!.DeepClone(), body = inherited["body"]!.DeepClone() });
                continue;
            }
            if (candidates.Length != 1) throw new InvalidDataException("Cannot establish unique metadata-only implicit interface mapping: " + type + " / " + contract + "." + member.Name);
            var body = candidates[0];
            mappings.Add(new { kind = "ImplicitSignature", declaration = new { name = member.Name, declaringType = Gate.TypeId(contract), method = Gate.Method(member) }, body = new { name = body.Name, declaringType = Gate.TypeId(body.DeclaringType!), method = Gate.Method(body) } });
        }
        return mappings.ToArray();
    }
    object Method(EntityHandle handle, Type owner, SignatureProvider? decoder = null)
    {
        decoder ??= provider;
        string name; EntityHandle parent; MethodSignature<JsonNode> signature; GenericContext context;
        if (handle.Kind == HandleKind.MethodDefinition)
        {
            var method = reader.GetMethodDefinition((MethodDefinitionHandle)handle);
            name = reader.GetString(method.Name); parent = method.GetDeclaringType();
            context = decoder.MemberContext(parent, new GenericContext(owner, name));
            signature = method.DecodeSignature(decoder, context);
        }
        else if (handle.Kind == HandleKind.MemberReference)
        {
            var member = reader.GetMemberReference((MemberReferenceHandle)handle);
            name = reader.GetString(member.Name); parent = member.Parent;
            // The parent TypeSpec is evaluated in the caller's context; !n in the
            // member signature belongs to that instantiated declaring type.
            context = decoder.MemberContext(parent, new GenericContext(owner, name));
            signature = member.DecodeMethodSignature(decoder, context);
        }
        else throw new InvalidDataException("Unexpected MethodImpl method kind " + handle.Kind);
        return new { name, declaringType = context.DeclaringType!, signature = new { header = signature.Header.RawValue, signature.GenericParameterCount, signature.RequiredParameterCount, returns = signature.ReturnType, parameters = signature.ParameterTypes.ToArray() } };
    }
}
// Engine revision V315: retain decoded declaring identities and actual type arguments.
internal sealed record GenericContext(Type Type, string MethodName, JsonNode? DeclaringType = null, ImmutableArray<JsonNode> TypeArguments = default);
internal sealed class SignatureProvider(MetadataReader reader, Assembly assembly, bool preserveReference = false) : ISignatureTypeProvider<JsonNode, GenericContext>
{
    internal GenericContext MemberContext(EntityHandle parent, GenericContext caller)
    {
        var declaringType = FromHandle(parent, caller);
        ImmutableArray<JsonNode> arguments;
        if (declaringType["kind"]!.GetValue<string>() == "generic")
            arguments = declaringType["arguments"]!.AsArray().Select(a => a!.DeepClone()).ToImmutableArray();
        else
        {
            // Open named parents carry their own parameters, never the caller's.
            Type? definition = parent.Kind switch
            {
                HandleKind.TypeDefinition => assembly.GetType(DefinitionName((TypeDefinitionHandle)parent), true),
                HandleKind.TypeReference => ReferencedType((TypeReferenceHandle)parent),
                _ => null,
            };
            arguments = definition is null ? ImmutableArray<JsonNode>.Empty : definition.GetGenericArguments().Select(t =>
                Gate.Node(new { kind = "genericParameter", position = t.GenericParameterPosition, owner = new { kind = "type", type = declaringType } })).ToImmutableArray();
        }
        return new GenericContext(caller.Type, caller.MethodName, declaringType, arguments);
    }
    Type ReferencedType(TypeReferenceHandle handle)
    {
        var (owner, name) = Reference(handle);
        return owner.GetType(name, true)!;
    }
    internal JsonNode FromHandle(EntityHandle handle, GenericContext context) => handle.Kind switch
    {
        HandleKind.TypeDefinition => GetTypeFromDefinition(reader, (TypeDefinitionHandle)handle, 0),
        HandleKind.TypeReference => GetTypeFromReference(reader, (TypeReferenceHandle)handle, 0),
        HandleKind.TypeSpecification => GetTypeFromSpecification(reader, context, (TypeSpecificationHandle)handle, 0),
        _ => throw new InvalidDataException("Unsupported type handle " + handle.Kind),
    };
    public JsonNode GetArrayType(JsonNode elementType, ArrayShape shape) => Gate.Node(new { kind = "array", element = elementType, rank = shape.Rank, sizes = shape.Sizes.ToArray(), lowerBounds = shape.LowerBounds.ToArray(), szArray = false });
    public JsonNode GetByReferenceType(JsonNode elementType) => Gate.Node(new { kind = "byref", element = elementType });
    public JsonNode GetFunctionPointerType(MethodSignature<JsonNode> signature) => Gate.Node(new { kind = "functionPointer", header = signature.Header.RawValue, signature.GenericParameterCount, signature.RequiredParameterCount, returns = signature.ReturnType, parameters = signature.ParameterTypes.ToArray() });
    public JsonNode GetGenericInstantiation(JsonNode genericType, ImmutableArray<JsonNode> typeArguments) => Gate.Node(new { kind = "generic", definition = genericType, arguments = typeArguments.ToArray() });
    public JsonNode GetGenericMethodParameter(GenericContext context, int index) => Gate.Node(new { kind = "genericParameter", position = index, owner = new { kind = "method", type = context.DeclaringType ?? Gate.Named(context.Type), name = context.MethodName } });
    public JsonNode GetGenericTypeParameter(GenericContext context, int index)
    {
        var arguments = context.TypeArguments.IsDefault ? context.Type.GetGenericArguments().Select(Gate.TypeId).ToImmutableArray() : context.TypeArguments;
        if ((uint)index >= (uint)arguments.Length) throw new InvalidDataException("Generic type parameter outside declaring context: !" + index);
        return arguments[index].DeepClone();
    }
    public JsonNode GetModifiedType(JsonNode modifier, JsonNode unmodifiedType, bool isRequired) => Gate.Node(new { kind = "modified", modifier, required = isRequired, type = unmodifiedType });
    public JsonNode GetPinnedType(JsonNode elementType) => Gate.Node(new { kind = "pinned", element = elementType });
    public JsonNode GetPointerType(JsonNode elementType) => Gate.Node(new { kind = "pointer", element = elementType });
    public JsonNode GetPrimitiveType(PrimitiveTypeCode typeCode) => Gate.TypeId(Gate.Context.CoreAssembly!.GetType("System." + typeCode, true)!);
    public JsonNode GetSZArrayType(JsonNode elementType) => Gate.Node(new { kind = "array", rank = 1, szArray = true, element = elementType });
    public JsonNode GetTypeFromDefinition(MetadataReader _, TypeDefinitionHandle handle, byte rawTypeKind) => Gate.TypeId(assembly.GetType(DefinitionName(handle), true)!);
    string DefinitionName(TypeDefinitionHandle handle)
    {
        var definition = reader.GetTypeDefinition(handle); var outer = definition.GetDeclaringType();
        return outer.IsNil ? Join(reader.GetString(definition.Namespace), reader.GetString(definition.Name)) : DefinitionName(outer) + "+" + reader.GetString(definition.Name);
    }
    static string Join(string ns, string name) => ns.Length == 0 ? name : ns + "." + name;
    public JsonNode GetTypeFromReference(MetadataReader _, TypeReferenceHandle handle, byte rawTypeKind)
    {
        var (owner, name) = Reference(handle);
        var identity = Gate.TypeId(owner.GetType(name, true)!);
        if (preserveReference)
        {
            var reference = reader.GetTypeReference(handle);
            while (reference.ResolutionScope.Kind == HandleKind.TypeReference) reference = reader.GetTypeReference((TypeReferenceHandle)reference.ResolutionScope);
            if (reference.ResolutionScope.Kind == HandleKind.AssemblyReference)
            {
                var ar = reader.GetAssemblyReference((AssemblyReferenceHandle)reference.ResolutionScope);
                var referenceName = new AssemblyName { Name = reader.GetString(ar.Name), Version = ar.Version, CultureName = reader.GetString(ar.Culture), Flags = (AssemblyNameFlags)ar.Flags };
                if ((ar.Flags & AssemblyFlags.PublicKey) != 0) referenceName.SetPublicKey(reader.GetBlobBytes(ar.PublicKeyOrToken)); else referenceName.SetPublicKeyToken(reader.GetBlobBytes(ar.PublicKeyOrToken));
                identity["referenceAssembly"] = Gate.Node(Gate.AssemblyId(referenceName));
                identity["referenceName"] = name;
            }
        }
        return identity;
    }
    (Assembly Owner, string Name) Reference(TypeReferenceHandle handle)
    {
        var reference = reader.GetTypeReference(handle);
        if (reference.ResolutionScope.Kind == HandleKind.TypeReference) { var outer = Reference((TypeReferenceHandle)reference.ResolutionScope); return (outer.Owner, outer.Name + "+" + reader.GetString(reference.Name)); }
        Assembly owner = assembly;
        if (reference.ResolutionScope.Kind == HandleKind.AssemblyReference)
        {
            var ar = reader.GetAssemblyReference((AssemblyReferenceHandle)reference.ResolutionScope);
            var name = new AssemblyName { Name = reader.GetString(ar.Name), Version = ar.Version, CultureName = reader.GetString(ar.Culture), Flags = (AssemblyNameFlags)ar.Flags };
            if ((ar.Flags & AssemblyFlags.PublicKey) != 0) name.SetPublicKey(reader.GetBlobBytes(ar.PublicKeyOrToken)); else name.SetPublicKeyToken(reader.GetBlobBytes(ar.PublicKeyOrToken));
            owner = Gate.Context.LoadFromAssemblyName(name);
        }
        return (owner, Join(reader.GetString(reference.Namespace), reader.GetString(reference.Name)));
    }
    public JsonNode GetTypeFromSpecification(MetadataReader _, GenericContext context, TypeSpecificationHandle handle, byte rawTypeKind) => reader.GetTypeSpecification(handle).DecodeSignature(this, context);
}
