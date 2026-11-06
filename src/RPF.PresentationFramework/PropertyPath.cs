// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Static syntax semantics are adapted from MIT-licensed .NET Foundation WPF guidance.
// The .NET Foundation licenses its contributions under the MIT license; see the retained guidance license.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;

#nullable disable
namespace System.Windows;

/// <summary>Describes a property path and its explicit accessor or indexer parameters.</summary>
[TypeConverter(typeof(PropertyPathConverter))]
public sealed class PropertyPath
{
    /// <summary>Stores the stable observable parameter collection.</summary>
    private readonly ObservableCollection<object> _pathParameters;

    /// <summary>Stores the exact assigned path text.</summary>
    private string _path;

    /// <summary>Retains converter-resolved steps until the path or its parameters are changed.</summary>
    private Data.BindingPathStep[] _convertedBindingSteps;

    /// <summary>Initializes a new instance of the <see cref="PropertyPath"/> class.</summary>
    /// <param name="parameter">A dependency property, property info, or property descriptor.</param>
    public PropertyPath(object parameter)
        : this("(0)", parameter)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PropertyPath"/> class.</summary>
    /// <param name="path">The path; a null or empty value denotes the current item.</param>
    /// <param name="pathParameters">Accessor or indexer parameters, or null for no parameters.</param>
    public PropertyPath(string path, params object[] pathParameters)
        : this(path, pathParameters, true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PropertyPath"/> class.</summary>
    /// <param name="path">The exact path representation.</param>
    /// <param name="pathParameters">The copied parameters.</param>
    /// <param name="validatePath">Whether initial syntax and accessor validation is required.</param>
    private PropertyPath(string path, object[] pathParameters, bool validatePath)
    {
        _path = path;
        _pathParameters = CreateParameters(pathParameters);
        if (!validatePath)
        {
            return;
        }

        ValidatePath();
    }

    /// <summary>Identifies the optional prefix and value portions of an indexer argument.</summary>
    private enum IndexerState
    {
        /// <summary>Whitespace or an optional prefix may follow.</summary>
        Initial,

        /// <summary>A parenthesized prefix is being read.</summary>
        Prefix,

        /// <summary>The argument value is being read.</summary>
        Value,
    }

    /// <summary>Gets or sets the original path string without normalization.</summary>
    /// <remarks>A failed assignment retains the assigned string, as in WPF.</remarks>
    public string Path
    {
        get => _path;
        set
        {
            _path = value;
            _convertedBindingSteps = null;
            ValidatePath();
        }
    }

    /// <summary>Gets the stable mutable parameter collection used by the path.</summary>
    public Collection<object> PathParameters => _pathParameters;

    /// <summary>Gets the original converter-resolved steps, if they have not been invalidated.</summary>
    internal Data.BindingPathStep[] ConvertedBindingSteps => _convertedBindingSteps;

    /// <summary>Commits converter-normalized text without a second parsing pass.</summary>
    /// <param name="path">The normalized representation produced from validated input.</param>
    /// <param name="pathParameters">The resolved accessor and indexer values.</param>
    /// <param name="bindingSteps">The original parsed and early-resolved binding steps.</param>
    /// <returns>The normalized path, retaining ordinary subsequent mutation validation.</returns>
    internal static PropertyPath CreateNormalized(string path, object[] pathParameters, Data.BindingPathStep[] bindingSteps)
    {
        var result = new PropertyPath(path, pathParameters, false);
        result._convertedBindingSteps = bindingSteps;
        return result;
    }

    /// <summary>Gets the parsed steps shared by bindings using this path.</summary>
    /// <returns>The retained parsed steps.</returns>
    internal Data.BindingPathStep[] GetBindingSteps() => _convertedBindingSteps ??= Data.BindingPathStep.Parse(_path);

    /// <summary>Reads the property names and validates structural separators.</summary>
    /// <param name="text">The trimmed path text.</param>
    /// <returns>The property names in path order.</returns>
    private static List<string> ReadPropertyNames(string text)
    {
        var propertyNames = new List<string>();
        var position = 0;
        if (text.Length > 0 && text[0] is '.' or '/')
        {
            position++;
        }

        while (position < text.Length)
        {
            SkipWhiteSpace(text, ref position);
            if (text[position] == '[')
            {
                ReadIndexer(text, ref position);
            }
            else
            {
                propertyNames.Add(ReadProperty(text, ref position));
            }

            ReadSeparator(text, ref position);
        }

        return propertyNames;
    }

    /// <summary>Advances over an optional property separator.</summary>
    /// <param name="text">The path text.</param>
    /// <param name="position">The current position.</param>
    private static void ReadSeparator(string text, ref int position)
    {
        SkipWhiteSpace(text, ref position);
        if (position >= text.Length || text[position] == '[')
        {
            return;
        }

        if (text[position] is not ('.' or '/'))
        {
            ThrowSyntax($"Syntax error in Binding.Path '{text[..position]}' ... '{text[position..]}'.");
        }

        position++;
    }

    /// <summary>Advances over whitespace in the path.</summary>
    /// <param name="text">The path text.</param>
    /// <param name="position">The current position.</param>
    private static void SkipWhiteSpace(string text, ref int position)
    {
        while (position < text.Length && char.IsWhiteSpace(text[position]))
        {
            position++;
        }
    }

    /// <summary>Reads a property name and validates balanced parentheses.</summary>
    /// <param name="text">The path text.</param>
    /// <param name="position">The current position.</param>
    /// <returns>The trimmed property name.</returns>
    private static string ReadProperty(string text, ref int position)
    {
        var start = position;
        var parentheses = 0;
        while (position < text.Length && text[position] == '.')
        {
            position++;
        }

        while (position < text.Length && IsPropertyCharacter(text[position], parentheses))
        {
            if (text[position] == '(')
            {
                parentheses++;
            }
            else if (text[position] == ')')
            {
                parentheses--;
            }

            position++;
        }

        if (parentheses != 0)
        {
            ThrowSyntax($"Unmatched parenthesis '{(parentheses > 0 ? text[start..] : text[..position])}'.");
        }

        return text[start..position].Trim();
    }

    /// <summary>Determines whether a character continues the current property name.</summary>
    /// <param name="character">The current character.</param>
    /// <param name="parentheses">The current parenthesis balance.</param>
    /// <returns>Whether the character belongs to the property name.</returns>
    private static bool IsPropertyCharacter(char character, int parentheses) => parentheses > 0 || character is not ('.' or '/' or '[' or ']');

    /// <summary>Reads an indexer and validates its closing bracket.</summary>
    /// <param name="text">The path text.</param>
    /// <param name="position">The current position.</param>
    private static void ReadIndexer(string text, ref int position)
    {
        var start = position;
        position++;
        var depth = 1;
        var state = IndexerState.Initial;
        var escaped = false;
        while (position < text.Length)
        {
            var character = text[position];
            position++;
            if (ConsumeEscape(character, ref escaped, ref state))
            {
                continue;
            }

            if (ReadIndexerCharacter(character, ref state, ref depth))
            {
                return;
            }
        }

        ThrowSyntax($"Unmatched bracket '{text[start..]}'.");
    }

    /// <summary>Consumes an escape marker or an escaped indexer character.</summary>
    /// <param name="character">The current character.</param>
    /// <param name="escaped">Whether the previous character began an escape.</param>
    /// <param name="state">The current indexer state.</param>
    /// <returns>Whether the character has been consumed.</returns>
    private static bool ConsumeEscape(char character, ref bool escaped, ref IndexerState state)
    {
        if (character == '^' && !escaped)
        {
            escaped = true;
            return true;
        }

        if (!escaped)
        {
            return false;
        }

        escaped = false;
        if (state != IndexerState.Initial)
        {
            return true;
        }

        state = IndexerState.Value;
        return true;
    }

    /// <summary>Processes an unescaped indexer character.</summary>
    /// <param name="character">The current character.</param>
    /// <param name="state">The current indexer state.</param>
    /// <param name="depth">The current bracket depth.</param>
    /// <returns>Whether the outer indexer has closed.</returns>
    private static bool ReadIndexerCharacter(char character, ref IndexerState state, ref int depth)
    {
        if (state == IndexerState.Initial)
        {
            if (char.IsWhiteSpace(character))
            {
                return false;
            }

            state = character == '(' ? IndexerState.Prefix : IndexerState.Value;
            if (state == IndexerState.Prefix)
            {
                return false;
            }
        }

        if (state != IndexerState.Prefix)
        {
            return ReadIndexerValue(character, ref state, ref depth);
        }

        if (character != ')')
        {
            return false;
        }

        state = IndexerState.Value;
        return false;
    }

    /// <summary>Processes a character after an indexer's optional prefix.</summary>
    /// <param name="character">The current character.</param>
    /// <param name="state">The current indexer state.</param>
    /// <param name="depth">The current bracket depth.</param>
    /// <returns>Whether the outer indexer has closed.</returns>
    private static bool ReadIndexerValue(char character, ref IndexerState state, ref int depth)
    {
        if (depth > 1)
        {
            if (character == ']')
            {
                depth--;
            }

            return false;
        }

        if (character == ']')
        {
            return true;
        }

        if (character == ',')
        {
            state = IndexerState.Initial;
        }
        else if (character == '[')
        {
            depth++;
        }

        return false;
    }

    /// <summary>Throws a structural syntax error with the retained message format.</summary>
    /// <param name="detail">The syntax error detail.</param>
    private static void ThrowSyntax(string detail) => throw new InvalidOperationException($"Syntax error in PropertyPath '{detail}'.");

    /// <summary>Validates the type of a resolved accessor parameter.</summary>
    /// <param name="accessor">The parameter selected by a numeric property reference.</param>
    private static void ValidateAccessorParameter(object accessor)
    {
        if (accessor is DependencyProperty or PropertyInfo or PropertyDescriptor)
        {
            return;
        }

        var detail = $"Object '{accessor?.GetType().FullName ?? "null"}' cannot be used as an accessor parameter for a PropertyPath.";
        throw new InvalidOperationException($"{detail} An accessor parameter must be DependencyProperty, PropertyInfo, or PropertyDescriptor.");
    }

    /// <summary>Copies parameters and attaches subsequent mutation validation.</summary>
    /// <param name="parameters">The optional initial parameters.</param>
    /// <returns>The independently mutable parameter collection.</returns>
    private ObservableCollection<object> CreateParameters(object[] parameters)
    {
        var result = parameters is null ? new ObservableCollection<object>() : new ObservableCollection<object>(parameters);
        result.CollectionChanged += (_, _) =>
        {
            _convertedBindingSteps = null;
            ValidatePath();
        };
        return result;
    }

    /// <summary>Validates structural syntax and accessor parameters from right to left.</summary>
    private void ValidatePath()
    {
        var propertyNames = ReadPropertyNames(_path?.Trim() ?? string.Empty);

        // Resolve rightmost first, matching WPF's early accessor validation order.
        for (var i = propertyNames.Count - 1; i >= 0; i--)
        {
            ValidateAccessor(propertyNames[i]);
        }
    }

    /// <summary>Validates an in-range numeric property accessor.</summary>
    /// <param name="name">The property name or accessor reference.</param>
    private void ValidateAccessor(string name)
    {
        if (name.Length <= 1 || name[0] != '(' || name[^1] != ')')
        {
            return;
        }

        if (!int.TryParse(name.AsSpan(1..^1), NumberStyles.Integer, CultureInfo.InvariantCulture, out var index) ||
            index < 0 || index >= _pathParameters.Count)
        {
            return;
        }

        ValidateAccessorParameter(_pathParameters[index]);
    }
}
