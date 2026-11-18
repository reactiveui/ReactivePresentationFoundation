// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Text;

namespace MultiBindingParitySample;

/// <summary>Owns all source objects for one reusable workspace.</summary>
public sealed class WorkspaceModel
{
    /// <summary>Gets the independently owned gallery source.</summary>
    public ObservableCollection<Person> People { get; } =
    [
        new("Ada", "Lovelace"),
        new("Grace", "Hopper"),
        new("Alan", "Turing"),
    ];

    /// <summary>Gets the person edited by this workspace.</summary>
    public Person Person => People[0];

    /// <summary>Gets the stable source snapshot used by the isolation check.</summary>
    public string Snapshot
    {
        get
        {
            var builder = new StringBuilder();
            foreach (var person in People)
            {
                if (builder.Length != 0)
                {
                    _ = builder.Append(';');
                }

                _ = builder.Append(person.FirstName).Append('/').Append(person.LastName).Append('/')
                    .Append(person.Nickname).Append('/').Append(person.RowOffset);
            }

            return builder.ToString();
        }
    }
}
