// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlResourceSerializer.cs.
using System.Windows.Markup.Localizer;
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>Writes a BAML tree to a stream.</summary>
internal static class BamlResourceSerializer
{
    /// <summary>Serializes the tree.</summary>
    /// <param name="localizer">The localizer that receives the errors.</param>
    /// <param name="tree">The tree to serialize.</param>
    /// <param name="output">The stream that receives the BAML, which is not closed.</param>
    internal static void Serialize(BamlLocalizer localizer, BamlTree tree, Stream output)
    {
        BamlTreeWriter writer = new(tree);
        Stack<BamlTreeNode> stack = new();
        stack.Push(tree.Root);
        while (stack.Count > 0)
        {
            var currentNode = stack.Pop();
            if (!currentNode.Visited)
            {
                currentNode.Visited = true;
                currentNode.Serialize(writer);
                PushChildrenToStack(stack, currentNode.Children);
            }
            else if (currentNode is BamlStartElementNode elementNode)
            {
                localizer.RaiseErrorNotifyEvent(new(BamlTreeMap.GetKey(elementNode), BamlLocalizerError.DuplicateElement));
            }
        }

        BamlRecordWriter.Write(writer.ToDocument(), output);
    }

    /// <summary>Pushes the children of a node in reverse order, so that they are popped in order.</summary>
    /// <param name="stack">The stack.</param>
    /// <param name="children">The children, or null.</param>
    private static void PushChildrenToStack(Stack<BamlTreeNode> stack, List<BamlTreeNode> children)
    {
        if (children is null)
        {
            return;
        }

        for (var i = children.Count - 1; i >= 0; i--)
        {
            stack.Push(children[i]);
        }
    }
}

#nullable restore annotations
