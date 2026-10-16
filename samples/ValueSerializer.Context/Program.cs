// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using SerializerContext;

const int ExampleId = 7;

var envelope = new Envelope(new ReferenceValue(ExampleId));

var context = new ReferenceContext(envelope, "ref:");

var descriptor = context.PropertyDescriptor ?? throw new InvalidOperationException("Missing reference descriptor.");

var serializer = ValueSerializer.GetSerializerFor(descriptor, context) ?? throw new InvalidOperationException("No context serializer.");

var text = serializer.ConvertToString(envelope.Value, context);

if (!Equals(serializer.ConvertFromString(text, context), envelope.Value))
{
    throw new InvalidOperationException("Context roundtrip failed.");
}

await Console.Out.WriteLineAsync(text);
