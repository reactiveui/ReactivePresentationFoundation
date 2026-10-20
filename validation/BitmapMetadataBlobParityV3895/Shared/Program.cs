// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Windows.Media.Imaging;

[assembly: SuppressMessage("StyleSharp", "SST1449", Justification = "The validation caller emits its exact retained contract receipt to standard output and owner proof to standard error.")]
[assembly: SuppressMessage("StyleSharp", "SST1471", Justification = "The small literal values are part of the reviewed deterministic caller contract.")]
[assembly: SuppressMessage("StyleSharp", "SST1516", Justification = "The linear top-level validation sequence keeps each exit adjacent to the contract condition it proves.")]
[assembly: SuppressMessage("Reliability", "SST2401", Justification = "The caller intentionally observes the canonical deferred NullReferenceException contract.")]

var ownerAssembly = typeof(BitmapMetadataBlob).Assembly;
var ownerPath = ownerAssembly.Location;
var ownerHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(ownerPath))).ToLowerInvariant();
var ownerTfm = ownerAssembly.GetCustomAttribute<TargetFrameworkAttribute>()?.FrameworkName ?? "-";
Console.Error.WriteLine($"OWNER path={ownerPath};sha256={ownerHash};identity={ownerAssembly.FullName};mvid={ownerAssembly.ManifestModule.ModuleVersionId:D};tfm={ownerTfm}");

byte[] input = [1, 2, 3];
var value = new BitmapMetadataBlob(input);
var first = value.GetBlobValue();
var second = value.GetBlobValue();
if (ReferenceEquals(first, input) || ReferenceEquals(second, input) || ReferenceEquals(first, second))
{
    return 1;
}

input[1] = 19;
var current = value.GetBlobValue();
if (current[1] != 19)
{
    return 2;
}

current[2] = 41;
var isolated = value.GetBlobValue();
if (isolated[2] != 3)
{
    return 3;
}

var empty = new BitmapMetadataBlob([]);
if (ReferenceEquals(empty.GetBlobValue(), empty.GetBlobValue()))
{
    return 4;
}

var nullFailure = false;
try
{
    _ = new BitmapMetadataBlob(null!).GetBlobValue();
}
catch (NullReferenceException)
{
    nullFailure = true;
}

if (!nullFailure)
{
    return 5;
}

Console.WriteLine("BitmapMetadataBlob:OK:length=3;input-alias=True;clone-isolation=True;null=NRE");
return 0;
