// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Xaml.Compiler;

/// <summary>Settles acquired initialization phases within their existing method or factory scope.</summary>
internal sealed partial class XamlEmitter
{
    /// <summary>The active-reference local names for the currently emitted lexical runtime region.</summary>
    private List<string> _initializationSites = [];

    /// <summary>Renders the ordinary method body without moving its deferred assignments before completion.</summary>
    /// <param name="result">The optional dictionary expression returned from a generated factory.</param>
    /// <returns>The generated method region.</returns>
    internal string CompleteInitialization(string? result = null) =>
        InitializationRegion(Statements.ToString(), DeferredStatements.ToString(), _initializationSites, result);

    /// <summary>Emits independently acquired local phases inside each actual template factory invocation.</summary>
    /// <param name="root">The factory's visual root.</param>
    /// <returns>The isolated generated factory body including its return.</returns>
    internal string EmitFactoryInitialization(XamlElement root)
    {
        var previous = _initializationSites;
        var statementsStart = Statements.Length;
        var deferredStart = DeferredStatements.Length;
        _initializationSites = [];
        try
        {
            var result = Emit(root, null, true);
            var statements = Statements.ToString(statementsStart, Statements.Length - statementsStart);
            var deferred = DeferredStatements.ToString(deferredStart, DeferredStatements.Length - deferredStart);
            return InitializationRegion(statements, deferred, _initializationSites, result);
        }
        finally
        {
            Statements.Length = statementsStart;
            DeferredStatements.Length = deferredStart;
            _initializationSites = previous;
        }
    }

    /// <summary>Records an acquired phase only after its original BeginInit returns normally.</summary>
    /// <param name="variable">The constructed or existing object expression.</param>
    /// <returns>The active-reference local name.</returns>
    internal string BeginInitialization(string variable)
    {
        var site = $"rpfInitialization{_nextInitializationId.ToString(CultureInfo.InvariantCulture)}";
        _nextInitializationId++;
        _initializationSites.Add(site);
        var pending = $"{site}Pending";
        _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"var {pending} = (object){variable} as global::System.ComponentModel.ISupportInitialize;");
        _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"{pending}?.BeginInit();");
        _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"{site} = {pending};");
        return site;
    }

    /// <summary>Releases the generated cleanup obligation before the original completion callback can throw or reenter.</summary>
    /// <param name="site">The active-reference local for this object.</param>
    internal void EndInitialization(string site)
    {
        var ending = $"{site}Ending";
        _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"var {ending} = {site};");
        _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"{site} = null;");
        _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"{ending}?.EndInit();");
    }

    /// <summary>Wraps flat locals once and settles only acquired, not-yet-completed phases on failure.</summary>
    /// <param name="statements">The existing ordinary construction statements.</param>
    /// <param name="deferred">The assignments that retain their original post-completion timing.</param>
    /// <param name="sites">The local initialization references for this runtime scope only.</param>
    /// <param name="result">The optional expression returned inside the same local scope.</param>
    /// <returns>The generated lexical region.</returns>
    private static string InitializationRegion(string statements, string deferred, List<string> sites, string? result)
    {
        var source = new StringBuilder();
        foreach (var site in sites)
        {
            _ = source.AppendLine(CultureInfo.InvariantCulture, $"global::System.ComponentModel.ISupportInitialize? {site} = null;");
        }

        _ = source.AppendLine("try {");
        _ = source.Append(statements);
        _ = source.Append(deferred);
        if (result is not null)
        {
            _ = source.AppendLine(CultureInfo.InvariantCulture, $"return {result};");
        }

        _ = source.AppendLine("} catch {");
        for (var index = sites.Count - 1; index >= 0; index--)
        {
            var site = sites[index];
            var cleanup = $"{site}Failure";
            _ = source.AppendLine(CultureInfo.InvariantCulture, $"var {cleanup} = {site};");
            _ = source.AppendLine(CultureInfo.InvariantCulture, $"{site} = null;");
            _ = source.AppendLine(CultureInfo.InvariantCulture, $"try {{ {cleanup}?.EndInit(); }} catch {{ }}");
        }

        _ = source.AppendLine("throw;\n}");
        return source.ToString();
    }
}
