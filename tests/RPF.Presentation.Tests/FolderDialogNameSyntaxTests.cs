// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;
using TUnit.Assertions.Enums;

namespace RPF.Presentation.Tests;

/// <summary>Tests the folder dialog's multiple-name entry syntax.</summary>
public sealed class FolderDialogNameSyntaxTests
{
    /// <summary>A folder name containing a space.</summary>
    private const string OtherFolder = "other folder";

    /// <summary>A folder name without spaces.</summary>
    private const string Child = "child";

    /// <summary>The parent path used by formatter tests.</summary>
    private const string Parent = "parent";

    /// <summary>A name containing a quotation mark.</summary>
    private const string QuotedName = "one\"two";

    /// <summary>A name containing a backslash.</summary>
    private const string BackslashName = "three\\four";

    /// <summary>A parser for the internal name syntax.</summary>
    /// <param name="text">The entry text.</param>
    /// <param name="names">The parsed names.</param>
    /// <returns>Whether the entry is a quoted-name expression.</returns>
    private delegate bool ParseNames(string text, out string[] names);

    /// <summary>Formats no selection, one selection, and multiple selections.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FormatUsesBasenamesAndQuotesMultipleNames()
    {
        var format = Formatter();
        var child = Path.Combine(Parent, Child);
        var other = Path.Combine(Parent, OtherFolder) + Path.DirectorySeparatorChar;

        await Assert.That(format([])).IsEqualTo(string.Empty);
        await Assert.That(format([other])).IsEqualTo(OtherFolder);
        await Assert.That(format([child, other])).IsEqualTo("\"child\" \"other folder\"");
        var root = Path.GetPathRoot(Path.GetFullPath(child))!;
        await Assert.That(format([root])).IsEqualTo(root);
    }

    /// <summary>Recognizes quoted names with whitespace separators.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParseMultiplePreservesNamesAndOrder()
    {
        var parse = Parser();
        var success = parse(" \"child\"\t\"other folder\" \"third\" ", out var names);

        await Assert.That(success).IsTrue();
        await Assert.That(names).IsEquivalentTo([Child, OtherFolder, "third"], CollectionOrdering.Matching);
        success = parse("\"child\"", out names);
        await Assert.That(success).IsTrue();
        await Assert.That(names).IsEquivalentTo([Child], CollectionOrdering.Matching);
    }

    /// <summary>Escaped quotes and backslashes are preserved in quoted Unix names.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QuotedNamesPreserveEscapedCharacters()
    {
        var parse = Parser();
        var success = parse("\"one\\\"two\" \"three\\\\four\"", out var names);
        await Assert.That(success).IsTrue();
        await Assert.That(names).IsEquivalentTo([QuotedName, BackslashName], CollectionOrdering.Matching);
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var paths = new[] { Path.Combine(Parent, QuotedName), Path.Combine(Parent, BackslashName) };
        var formatted = Formatter()(paths);
        await Assert.That(formatted).IsEqualTo("\"one\\\"two\" \"three\\\\four\"");
        await Assert.That(parse(formatted, out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo([QuotedName, BackslashName], CollectionOrdering.Matching);
        var single = Formatter()([paths[0]]);
        await Assert.That(parse(single, out names)).IsTrue();
        await Assert.That(names).IsEquivalentTo([QuotedName], CollectionOrdering.Matching);
    }

    /// <summary>Leaves nonquoted or malformed text for the caller to treat as a literal.</summary>
    /// <param name="text">Entry text that is not a quoted-name expression.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("")]
    [Arguments(Child)]
    [Arguments("\"child\" other")]
    [Arguments("\"child\"\"other\"")]
    [Arguments("\"child\" \"\"")]
    [Arguments("\"child\" \"other")]
    [Arguments("\"child\" \"other\" trailing")]
    public async Task ParseRejectsMalformedOrUnquotedName(string text)
    {
        var parse = Parser();
        var success = parse(text, out var names);

        await Assert.That(success).IsFalse();
        await Assert.That(names).IsEmpty();
    }

    /// <summary>Obtains the internal formatter.</summary>
    /// <returns>The formatter delegate.</returns>
    private static Func<IReadOnlyList<string>, string> Formatter() =>
        SyntaxType().GetMethod("Format", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<Func<IReadOnlyList<string>, string>>();

    /// <summary>Obtains the internal parser.</summary>
    /// <returns>The parser delegate.</returns>
    private static ParseNames Parser() =>
        SyntaxType().GetMethod("TryParseQuotedNames", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<ParseNames>();

    /// <summary>Obtains the implementation type without adding a public API.</summary>
    /// <returns>The implementation type.</returns>
    private static Type SyntaxType() => typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.FolderDialogNameSyntax", throwOnError: true)!;
}
