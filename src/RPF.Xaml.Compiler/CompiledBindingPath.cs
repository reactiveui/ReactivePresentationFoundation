// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace RPF.Xaml.Compiler;

/// <summary>Builds typed reads, writes and observation chains for a checked path.</summary>
internal sealed class CompiledBindingPath
{
    /// <summary>The source diagnostics.</summary>
    private readonly XamlSyntax _syntax;

    /// <summary>The markup location.</summary>
    private readonly XamlAttribute _attribute;

    /// <summary>Initializes a new instance of the <see cref="CompiledBindingPath"/> class.</summary>
    /// <param name="syntax">The source diagnostics.</param>
    /// <param name="semantic">The symbol context.</param>
    /// <param name="attribute">The markup location.</param>
    /// <param name="source">The source type.</param>
    /// <param name="parts">The path components.</param>
    internal CompiledBindingPath(XamlSyntax syntax, CompiledBindingSemantics semantic, XamlAttribute attribute, ITypeSymbol source, string[] parts)
    {
        _syntax = syntax;
        _attribute = attribute;
        ValueType = source;
        var owner = "source";
        var writableOwners = true;
        var leafWritable = false;
        for (var index = 0; index < parts.Length; index++)
        {
            var step = ResolveStep(semantic, parts[index], owner);
            AppendGuards(owner);
            AppendObservation(semantic, owner, step.Notification);
            var access = step.Access;
            ValueType = step.Type;
            ValidateValueType();
            leafWritable = step.Writable;
            if (index < parts.Length - 1)
            {
                writableOwners &= ValueType.IsReferenceType;
                var local = $"value{index}";
                AppendIntermediate(access, local, parts[index].StartsWith('['));
                owner = local;
            }
            else
            {
                AppendLeaf(access, parts[index].StartsWith('['));
            }
        }

        Writable = writableOwners && leafWritable;
    }

    /// <summary>Gets the path's leaf type.</summary>
    internal ITypeSymbol ValueType { get; }

    /// <summary>Gets whether the path can be assigned.</summary>
    internal bool Writable { get; }

    /// <summary>Gets the typed reader statements.</summary>
    internal StringBuilder Read { get; } = new();

    /// <summary>Gets the typed writer statements.</summary>
    internal StringBuilder Write { get; } = new();

    /// <summary>Gets the observation statements.</summary>
    internal StringBuilder Observe { get; } = new();

    /// <summary>Rejects explicit write modes for a read-only path.</summary>
    /// <param name="options">The binding options.</param>
    internal void ValidateWrite(Dictionary<string, string> options)
    {
        if (Writable || !options.TryGetValue("Mode", out var mode) || mode is not ("TwoWay" or "OneWayToSource"))
        {
            return;
        }

        throw _syntax.Error(_attribute, $"x:Bind path is read-only and cannot use Mode={mode}.");
    }

    /// <summary>Appends narrowly scoped handling for an individual index operation.</summary>
    /// <param name="body">The operation statement.</param>
    /// <param name="unavailable">The unavailable return statement.</param>
    /// <returns>The guarded statement.</returns>
    private static string GuardIndex(string body, string unavailable) =>
        $"try {{ {body} }} catch (global::System.ArgumentOutOfRangeException) {{ {unavailable} }} " +
        $"catch (global::System.IndexOutOfRangeException) {{ {unavailable} }} " +
        $"catch (global::System.Collections.Generic.KeyNotFoundException) {{ {unavailable} }} ";

    /// <summary>Checks the final member's assignment contract.</summary>
    /// <param name="semantic">The symbol context.</param>
    /// <param name="member">The final member.</param>
    /// <returns>Whether the member can be assigned.</returns>
    private static bool IsWritable(CompiledBindingSemantics semantic, ISymbol? member) =>
        member is IFieldSymbol { IsReadOnly: false, IsConst: false } ||
        (member is IPropertySymbol { SetMethod: { IsInitOnly: false } setter } && semantic.Accessible(setter));

    /// <summary>Resolves a member or a checked constant index operation.</summary>
    /// <param name="semantic">The symbol context.</param>
    /// <param name="name">The path token.</param>
    /// <param name="owner">The owner local.</param>
    /// <returns>The checked operation.</returns>
    private (ITypeSymbol Type, bool Writable, string Access, string Notification) ResolveStep(CompiledBindingSemantics semantic, string name, string owner)
    {
        if (!name.StartsWith('['))
        {
            var member = ResolveMember(semantic, name);
            var type = member is IPropertySymbol property ? property.Type : ((IFieldSymbol)member).Type;
            return (type, IsWritable(semantic, member), $"{owner}.@{name}", name);
        }

        var stringKey = name.StartsWith("[\"", StringComparison.Ordinal);
        if (ValueType is IArrayTypeSymbol { Rank: 1 } array && !stringKey)
        {
            return (array.ElementType, true, $"{owner}{name}", "Item[]");
        }

        var indexer = semantic.Indexer(ValueType, stringKey ? SpecialType.System_String : SpecialType.System_Int32)
            ?? throw _syntax.Error(_attribute, $"No accessible {(stringKey ? "string" : "integer")} indexer on '{ValueType.ToDisplayString()}'.");
        return (indexer.Type, IsWritable(semantic, indexer), $"{owner}{name}", "Item[]");
    }

    /// <summary>Reads one intermediate owner while preserving unrelated getter failures.</summary>
    /// <param name="access">The direct access expression.</param>
    /// <param name="local">The next owner local.</param>
    /// <param name="indexed">Whether this single access is an index operation.</param>
    private void AppendIntermediate(string access, string local, bool indexed)
    {
        if (!indexed)
        {
            _ = Read.Append(CultureInfo.InvariantCulture, $"var {local} = {access}; ");
            _ = Observe.Append(CultureInfo.InvariantCulture, $"var {local} = {access}; ");
            _ = Write.Append(CultureInfo.InvariantCulture, $"var {local} = {access}; ");
            return;
        }

        var format = SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(
            SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier | SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers);
        var declaration = $"{ValueType.ToDisplayString(format)} {local}; ";
        var operation = $"{local} = {access};";
        _ = Read.Append(declaration).Append(GuardIndex(operation, "return default;"));
        _ = Observe.Append(declaration).Append(GuardIndex(operation, "return;"));
        _ = Write.Append(declaration).Append(GuardIndex(operation, "return false;"));
    }

    /// <summary>Emits a final read and write, guarding only final index operations.</summary>
    /// <param name="access">The leaf expression.</param>
    /// <param name="indexed">Whether this single access is an index operation.</param>
    private void AppendLeaf(string access, bool indexed)
    {
        var read = $"return global::RPF.Core.CompiledBindings.CompiledBindingValue.From({access});";
        var write = $"{access} = value; return true;";
        _ = Read.Append(indexed ? GuardIndex(read, "return default;") : read);
        _ = Write.Append(indexed ? GuardIndex(write, "return false;") : write);
    }

    /// <summary>Rejects values that cannot participate in statically typed binding delegates.</summary>
    private void ValidateValueType()
    {
        if (ValueType.TypeKind is not (TypeKind.Dynamic or TypeKind.Pointer or TypeKind.FunctionPointer) && !ValueType.IsRefLikeType)
        {
            return;
        }

        throw _syntax.Error(_attribute, $"x:Bind cannot use dynamic, pointer or ref-like value type '{ValueType.ToDisplayString()}'.");
    }

    /// <summary>Resolves the next readable member.</summary>
    /// <param name="semantic">The symbol context.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The checked symbol.</returns>
    private ISymbol ResolveMember(CompiledBindingSemantics semantic, string name)
    {
        var member = semantic.Member(ValueType, name)
            ?? throw _syntax.Error(_attribute, $"Unknown or inaccessible x:Bind member '{name}' on '{ValueType.ToDisplayString()}'.");
        if (member is IPropertySymbol property && (property.IsIndexer || property.GetMethod is null || !semantic.Accessible(property.GetMethod)))
        {
            throw _syntax.Error(_attribute, $"x:Bind member '{name}' must have an accessible getter.");
        }

        return member;
    }

    /// <summary>Guards unavailable intermediate references.</summary>
    /// <param name="owner">The current owner local.</param>
    private void AppendGuards(string owner)
    {
        if (!ValueType.IsReferenceType && ValueType.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T)
        {
            return;
        }

        _ = Read.Append(CultureInfo.InvariantCulture, $"if ({owner} is null) return default; ");
        _ = Observe.Append(CultureInfo.InvariantCulture, $"if ({owner} is null) return; ");
        _ = Write.Append(CultureInfo.InvariantCulture, $"if ({owner} is null) return false; ");
    }

    /// <summary>Observes property notifications and source dependency properties.</summary>
    /// <param name="semantic">The symbol context.</param>
    /// <param name="owner">The owner local.</param>
    /// <param name="name">The member name.</param>
    private void AppendObservation(CompiledBindingSemantics semantic, string owner, string name)
    {
        _ = Observe.Append(CultureInfo.InvariantCulture, $"observer.Observe({owner}, {XamlSyntax.Quote(name)}); ");
        if (ValueType is not INamedTypeSymbol ownerType || !CompiledBindingSemantics.IsDependencyObject(ownerType) ||
            semantic.DependencyProperty(ownerType, name) is not { } property)
        {
            return;
        }

        var field = $"{property.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.{property.Name}";
        _ = Observe.Append(CultureInfo.InvariantCulture, $"observer.Observe(((global::System.Windows.DependencyObject){owner}).ObserveChanges({field})); ");
    }
}
