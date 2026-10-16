internal static class CaseIds
{
    public static readonly string[] All =
    [
        "healthy:base", "healthy:factory",
        "base:can-from-null", "base:can-to-null", "base:can-to-object",
        "base:from-null", "base:from-text", "base:to-null", "base:to-object",
        "base:references-null", "base:references-object",
        "base:helper-from-null", "base:helper-from-object", "base:helper-to-null",
        "base:helper-to-object", "base:helper-to-null-destination",
        "type:string", "type:datetime", "type:int", "type:object", "type:attributed",
        "type:null-attribute", "type:wrong-attribute", "type:throwing-ctor", "type:null", "property:null",
        "context:type-return", "context:type-fallback", "context:type-throw", "context:type-null",
        "context:property-return", "context:property-fallback", "context:property-throw", "context:property-null", "context:type-reenter",
        "property:serializer", "property:type-only", "property:converter", "property:serializer-over-converter",
        "converter:both", "converter:from-only", "converter:to-only", "converter:context-flow",
        "repeat:attribute", "provider:replace",
    ];
}
