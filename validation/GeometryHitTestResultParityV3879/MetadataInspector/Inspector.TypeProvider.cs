// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Immutable;
using System.Globalization;
using System.Reflection.Metadata;

namespace GeometryHitTestResultParity.MetadataInspector;

/// <summary>Reads exact metadata and symbolic IL without loading inspected assemblies.</summary>
internal static partial class Inspector
{
    /// <summary>Decodes signature types into owner-qualified names.</summary>
    /// <param name="reader">The metadata reader used to resolve entity handles.</param>
    private sealed class TypeProvider(MetadataReader reader) : ISignatureTypeProvider<string, object?>
    {
        /// <summary>Gets an array type.</summary>
        /// <param name="elementType">The element type.</param>
        /// <param name="shape">The array shape.</param>
        /// <returns>The array type.</returns>
        public string GetArrayType(string elementType, ArrayShape shape)
        {
            return $"{elementType}[{new string(',', Math.Max(0, shape.Rank - 1))}]";
        }

        /// <summary>Gets a by-reference type.</summary>
        /// <param name="elementType">The element type.</param>
        /// <returns>The by-reference type.</returns>
        public string GetByReferenceType(string elementType)
        {
            return $"{elementType}&";
        }

        /// <summary>Gets a function-pointer type.</summary>
        /// <param name="signature">The method signature.</param>
        /// <returns>The function-pointer type.</returns>
        public string GetFunctionPointerType(MethodSignature<string> signature)
        {
            return $"methodptr{signature.ReturnType}({Join(signature.ParameterTypes)})";
        }

        /// <summary>Gets a generic instantiation.</summary>
        /// <param name="genericType">The generic type.</param>
        /// <param name="typeArguments">The type arguments.</param>
        /// <returns>The constructed type.</returns>
        public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments)
        {
            var marker = genericType.IndexOf('`');
            var name = marker < 0 ? genericType : genericType[..marker];
            return $"{name}<{Join(typeArguments)}>";
        }

        /// <summary>Gets a generic method parameter.</summary>
        /// <param name="genericContext">The generic context.</param>
        /// <param name="index">The parameter index.</param>
        /// <returns>The generic parameter symbol.</returns>
        public string GetGenericMethodParameter(object? genericContext, int index)
        {
            _ = genericContext;
            return $"!!{index.ToString(CultureInfo.InvariantCulture)}";
        }

        /// <summary>Gets a generic type parameter.</summary>
        /// <param name="genericContext">The generic context.</param>
        /// <param name="index">The parameter index.</param>
        /// <returns>The generic parameter symbol.</returns>
        public string GetGenericTypeParameter(object? genericContext, int index)
        {
            _ = genericContext;
            return $"!{index.ToString(CultureInfo.InvariantCulture)}";
        }

        /// <summary>Gets a modified type.</summary>
        /// <param name="modifier">The modifier type.</param>
        /// <param name="unmodifiedType">The underlying type.</param>
        /// <param name="isRequired">Whether the modifier is required.</param>
        /// <returns>The modified type.</returns>
        public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired)
        {
            var marker = isRequired ? "modreq" : "modopt";
            return $"{unmodifiedType} {marker}({modifier})";
        }

        /// <summary>Gets a pinned type.</summary>
        /// <param name="elementType">The element type.</param>
        /// <returns>The pinned type.</returns>
        public string GetPinnedType(string elementType)
        {
            return $"{elementType} pinned";
        }

        /// <summary>Gets a pointer type.</summary>
        /// <param name="elementType">The element type.</param>
        /// <returns>The pointer type.</returns>
        public string GetPointerType(string elementType)
        {
            return $"{elementType}*";
        }

        /// <summary>Gets a primitive type.</summary>
        /// <param name="typeCode">The primitive code.</param>
        /// <returns>The primitive type name.</returns>
        public string GetPrimitiveType(PrimitiveTypeCode typeCode)
        {
            return typeCode switch
            {
                PrimitiveTypeCode.Void => SystemVoid,
                PrimitiveTypeCode.Boolean => "System.Boolean",
                PrimitiveTypeCode.Char => "System.Char",
                PrimitiveTypeCode.SByte => "System.SByte",
                PrimitiveTypeCode.Byte => "System.Byte",
                PrimitiveTypeCode.Int16 => "System.Int16",
                PrimitiveTypeCode.UInt16 => "System.UInt16",
                PrimitiveTypeCode.Int32 => "System.Int32",
                PrimitiveTypeCode.UInt32 => "System.UInt32",
                PrimitiveTypeCode.Int64 => "System.Int64",
                PrimitiveTypeCode.UInt64 => "System.UInt64",
                PrimitiveTypeCode.Single => "System.Single",
                PrimitiveTypeCode.Double => "System.Double",
                PrimitiveTypeCode.String => "System.String",
                PrimitiveTypeCode.TypedReference => "System.TypedReference",
                PrimitiveTypeCode.IntPtr => "System.IntPtr",
                PrimitiveTypeCode.UIntPtr => "System.UIntPtr",
                PrimitiveTypeCode.Object => "System.Object",
                _ => throw new BadImageFormatException($"Unsupported primitive type: {typeCode}"),
            };
        }

        /// <summary>Gets a single-dimensional zero-based array type.</summary>
        /// <param name="elementType">The element type.</param>
        /// <returns>The array type.</returns>
        public string GetSZArrayType(string elementType)
        {
            return $"{elementType}[]";
        }

        /// <summary>Gets a type definition.</summary>
        /// <param name="reader">The metadata reader.</param>
        /// <param name="handle">The type handle.</param>
        /// <param name="rawTypeKind">The raw type kind.</param>
        /// <returns>The full type name.</returns>
        public string GetTypeFromDefinition(
            MetadataReader reader,
            TypeDefinitionHandle handle,
            byte rawTypeKind)
        {
            _ = rawTypeKind;
            return FullName(reader, handle);
        }

        /// <summary>Gets a type reference.</summary>
        /// <param name="reader">The metadata reader.</param>
        /// <param name="handle">The type handle.</param>
        /// <param name="rawTypeKind">The raw type kind.</param>
        /// <returns>The full type name.</returns>
        public string GetTypeFromReference(
            MetadataReader reader,
            TypeReferenceHandle handle,
            byte rawTypeKind)
        {
            _ = rawTypeKind;
            return FullName(reader, reader.GetTypeReference(handle));
        }

        /// <summary>Gets a type specification.</summary>
        /// <param name="reader">The metadata reader.</param>
        /// <param name="genericContext">The generic context.</param>
        /// <param name="handle">The type handle.</param>
        /// <param name="rawTypeKind">The raw type kind.</param>
        /// <returns>The decoded type.</returns>
        public string GetTypeFromSpecification(
            MetadataReader reader,
            object? genericContext,
            TypeSpecificationHandle handle,
            byte rawTypeKind)
        {
            _ = rawTypeKind;
            return reader.GetTypeSpecification(handle).DecodeSignature(this, genericContext);
        }

        /// <summary>Resolves any supported type entity.</summary>
        /// <param name="handle">The entity handle.</param>
        /// <returns>The type name.</returns>
        internal string GetTypeName(EntityHandle handle)
        {
            return handle.Kind switch
            {
                HandleKind.TypeDefinition => GetTypeFromDefinition(reader, (TypeDefinitionHandle)handle, 0),
                HandleKind.TypeReference => GetTypeFromReference(reader, (TypeReferenceHandle)handle, 0),
                HandleKind.TypeSpecification => GetTypeFromSpecification(
                    reader,
                    null,
                    (TypeSpecificationHandle)handle,
                    0),
                _ => throw new BadImageFormatException($"Unsupported type handle: {handle.Kind}"),
            };
        }
    }
}
