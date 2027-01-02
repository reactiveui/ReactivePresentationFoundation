// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using BenchmarkDotNet.Attributes;
using RPF.Presentation;

namespace RPF.DataTransfer.Benchmarks;

/// <summary>
/// Measures putting a typed object and JSON data in a data object as they are rendered for another process,
/// and reading them back from the bytes that another process put in a drag or on the clipboard.
/// </summary>
public class DataObjectSerializationBenchmarks
{
    /// <summary>The name of the format that carries the data.</summary>
    private const string Format = "application/x-rpf-data-transfer-benchmark";

    /// <summary>The step between the stored integers.</summary>
    private const int Step = 3;

    /// <summary>The typed object: an array of integers, which the binary format writes without <c>BinaryFormatter</c>.</summary>
    private int[] _numbers = [];

    /// <summary>The JSON data: a record that holds the same integers.</summary>
    private Payload _payload = new(string.Empty, []);

    /// <summary>The bytes of the typed object, as another process renders them.</summary>
    private byte[] _numbersWire = [];

    /// <summary>The bytes of the JSON data, as another process renders them.</summary>
    private byte[] _payloadWire = [];

    /// <summary>Gets or sets the number of integers in the data.</summary>
    [Params(16, 1024)]
    public int Items { get; set; }

    /// <summary>Looks up the custom clipboard format used by a drag target.</summary>
    /// <returns>The clipboard identifier.</returns>
    [Benchmark]
    public int DragFormat() => DataFormats.GetDataFormat("DragContext").Id;

    /// <summary>Creates the data and the bytes that are read, outside the measured operations.</summary>
    [GlobalSetup]
    public void Setup()
    {
        DataObjectJsonResolverRegistry.Register(PayloadContext.Default);
        _numbers = new int[Items];
        for (var index = 0; index < _numbers.Length; index++)
        {
            _numbers[index] = index * Step;
        }

        _payload = new("benchmark", _numbers);
        DataObject numbers = new();
        numbers.SetData(Format, _numbers);
        _ = DataObjectSerialization.TryEncode(numbers, Format, out _numbersWire);
        DataObject payload = new();
        payload.SetDataAsJson(Format, _payload);
        _ = DataObjectSerialization.TryEncode(payload, Format, out _payloadWire);
    }

    /// <summary>Puts the typed object in a data object and renders it for another process.</summary>
    /// <returns>The number of bytes rendered.</returns>
    [Benchmark]
    public int SetTypedData()
    {
        DataObject data = new();
        data.SetData(Format, _numbers);
        _ = DataObjectSerialization.TryEncode(data, Format, out var bytes);
        return bytes.Length;
    }

    /// <summary>Reads the typed object from the bytes of another process with the typed method.</summary>
    /// <returns>The number of integers read.</returns>
    [Benchmark]
    public int GetTypedData()
    {
        var data = Receive(_numbersWire);
        return data.TryGetData<int[]>(Format, out var numbers) ? numbers.Length : 0;
    }

    /// <summary>Puts JSON data in a data object and renders it for another process.</summary>
    /// <returns>The number of bytes rendered.</returns>
    [Benchmark]
    public int SetJsonData()
    {
        DataObject data = new();
        data.SetDataAsJson(Format, _payload);
        _ = DataObjectSerialization.TryEncode(data, Format, out var bytes);
        return bytes.Length;
    }

    /// <summary>Reads JSON data from the bytes of another process with the typed method.</summary>
    /// <returns>The number of integers read.</returns>
    [Benchmark]
    public int GetJsonData()
    {
        var data = Receive(_payloadWire);
        return data.TryGetData<Payload>(Format, out var payload) ? payload.Values.Length : 0;
    }

    /// <summary>Puts the bytes of another process in a data object, as the platform backends do.</summary>
    /// <param name="wire">The bytes.</param>
    /// <returns>The data object.</returns>
    private static DataObject Receive(byte[] wire)
    {
        _ = DataObjectSerialization.TryDecode(Format, wire, out var value);
        DataObject data = new();
        data.SetData(Format, value!, false);
        return data;
    }
}
