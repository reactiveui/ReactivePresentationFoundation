// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling.Ipp;

/// <summary>A request or a response of the Internet Printing Protocol.</summary>
internal sealed class IppMessage
{
    /// <summary>Initializes a new instance of the <see cref="IppMessage"/> class.</summary>
    /// <param name="code">The operation of a request, or the status of a response.</param>
    /// <param name="requestId">The number that ties a response to its request.</param>
    internal IppMessage(int code, int requestId)
    {
        Code = code;
        RequestId = requestId;
    }

    /// <summary>Gets the operation of a request, or the status of a response.</summary>
    internal int Code { get; }

    /// <summary>Gets the number that ties a response to its request.</summary>
    internal int RequestId { get; }

    /// <summary>Gets the groups of attributes, in the order they are sent.</summary>
    internal List<IppGroup> Groups { get; } = [];

    /// <summary>Gets a value indicating whether a response reports success; the successful status codes are below 0x0100.</summary>
    internal bool IsSuccessful => Code < IppStatus.FirstError;

    /// <summary>Adds a group of attributes.</summary>
    /// <param name="tag">The kind of group.</param>
    /// <returns>The new group.</returns>
    internal IppGroup AddGroup(IppTag tag)
    {
        var group = new IppGroup(tag);
        Groups.Add(group);
        return group;
    }

    /// <summary>Finds the first group of a kind.</summary>
    /// <param name="tag">The kind of group.</param>
    /// <returns>The group; null when the message has none.</returns>
    internal IppGroup? Find(IppTag tag)
    {
        foreach (var group in Groups)
        {
            if (group.Tag == tag)
            {
                return group;
            }
        }

        return null;
    }
}
