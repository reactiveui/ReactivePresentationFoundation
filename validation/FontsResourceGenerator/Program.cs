// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Resources;
using RPF.FontOracle;

if (args.Length != 1)
{
    throw new ArgumentException("Provide the output .resources path.");
}

var bytes = ControlledTrueTypeFont.Create();

using var writer = new ResourceWriter(args[0]);

writer.AddResource("fonts/example.ttf", new MemoryStream(bytes), closeAfterWrite: true);

writer.AddResource("fonts/nested/other.ttf", new MemoryStream(bytes), closeAfterWrite: true);

writer.AddResource("multi/first.ttf", new MemoryStream(bytes), closeAfterWrite: true);

writer.AddResource("multi/second.otf", new MemoryStream(bytes), closeAfterWrite: true);

writer.AddResource("content/prior.ttf", new MemoryStream(bytes), closeAfterWrite: true);

writer.AddResource("priority/font.ttf", new MemoryStream(bytes), closeAfterWrite: true);

writer.AddResource("escaped%20folder/font%20name.ttf", new MemoryStream(bytes), closeAfterWrite: true);

writer.AddResource("caf%c3%a9/font%c3%a9.ttf", new MemoryStream(bytes), closeAfterWrite: true);

writer.AddResource("hash%23folder/font%23name.ttf", new MemoryStream(bytes), closeAfterWrite: true);

writer.AddResource("percent%25folder/font%25name.ttf", new MemoryStream(bytes), closeAfterWrite: true);

writer.AddResource("query%3ffolder/font%3fname.ttf", new MemoryStream(bytes), closeAfterWrite: true);

writer.Generate();
