// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace EncryptedPackageEnvelopeOracle;

/// <summary>Exposes controlled stream capability and callback failures.</summary>
/// <param name="bytes">The native fixture.</param>
/// <param name="behavior">The callback behavior.</param>
internal sealed class ProbeStream(byte[] bytes, string behavior) : MemoryStream(bytes, writable: false)
{
    /// <summary>Compound header size.</summary>
    private const int HeaderSize = 512;

    /// <summary>Start of metadata sectors in native fixture.</summary>
    private const int MetadataOffset = 1536;

    /// <summary>Actual callback trace.</summary>
    private readonly List<string> _operations = [];

    /// <summary>Length callback count.</summary>
    private int _lengthCalls;

    /// <summary>Callback count.</summary>
    private int _readCalls;

    /// <inheritdoc/>
    public override bool CanRead
    {
        get
        {
            _operations.Add("GetCanRead");
            return !behavior.StartsWith("unreadable", StringComparison.Ordinal) && base.CanRead;
        }
    }

    /// <inheritdoc/>
    public override bool CanSeek
    {
        get
        {
            _operations.Add("GetCanSeek");
            return !behavior.StartsWith("nonseekable", StringComparison.Ordinal) && base.CanSeek;
        }
    }

    /// <inheritdoc/>
    public override long Length
    {
        get
        {
            _operations.Add("GetLength");
            _lengthCalls++;
            if (ShouldFailLength())
            {
                ThrowFailure();
            }

            _operations.Add(FormattableString.Invariant($"GetLength returned={base.Length}"));
            return base.Length;
        }
    }

    /// <inheritdoc/>
    public override long Position
    {
        get
        {
            _operations.Add(FormattableString.Invariant($"GetPosition returned={base.Position}"));
            return base.Position;
        }

        set
        {
            _operations.Add(FormattableString.Invariant($"SetPosition value={value}"));
            base.Position = value;
        }
    }

    /// <summary>Gets callback observations.</summary>
    internal string OperationTrace => string.Join(Environment.NewLine, _operations);

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count)
    {
        _operations.Add(FormattableString.Invariant($"Read position={base.Position} offset={offset} requested={count}"));
        _readCalls++;
        if (ShouldFailRead())
        {
            ThrowFailure();
        }

        if ((behavior.StartsWith("first-", StringComparison.Ordinal) && _readCalls > 1) || behavior.StartsWith("chunk-", StringComparison.Ordinal) ||
            (behavior.StartsWith("later-", StringComparison.Ordinal) && base.Position >= HeaderSize))
        {
            var maximum = int.Parse(behavior.AsSpan("chunk-".Length), System.Globalization.CultureInfo.InvariantCulture);
            var shortResult = base.Read(buffer, offset, Math.Min(count, maximum));
            _operations.Add(FormattableString.Invariant($"Read returned={shortResult} position={base.Position}"));
            return shortResult;
        }

        var result = base.Read(buffer, offset, count);
        _operations.Add(FormattableString.Invariant($"Read returned={result} position={base.Position}"));
        return result;
    }

    /// <inheritdoc/>
    public override long Seek(long offset, SeekOrigin loc)
    {
        _operations.Add(FormattableString.Invariant($"Seek position={base.Position} offset={offset} origin={loc}"));
        if (behavior.StartsWith("throw-seek", StringComparison.Ordinal) ||
            (behavior.StartsWith("metadata-seek", StringComparison.Ordinal) && offset >= MetadataOffset) || (behavior == "late-seek" && offset >= HeaderSize))
        {
            ThrowFailure();
        }

        var result = base.Seek(offset, loc);
        _operations.Add(FormattableString.Invariant($"Seek returned={result}"));
        return result;
    }

    /// <summary>Determines when a selected Length callback begins failing.</summary>
    /// <returns>Whether to throw on this callback.</returns>
    private bool ShouldFailLength()
    {
        const string prefix = "length";
        var threshold = 1;
        if (behavior.StartsWith(prefix, StringComparison.Ordinal) && behavior.Length > prefix.Length && char.IsAsciiDigit(behavior[prefix.Length]))
        {
            threshold = behavior[prefix.Length] - '0';
        }

        return behavior.Contains("length", StringComparison.Ordinal) && _lengthCalls >= threshold;
    }

    /// <summary>Determines whether this native read callback should fail.</summary>
    /// <returns>Whether failure is requested at this position.</returns>
    private bool ShouldFailRead() =>
        behavior.StartsWith("throw-read", StringComparison.Ordinal) ||
            (behavior.StartsWith("metadata-read", StringComparison.Ordinal) && base.Position >= MetadataOffset) || (behavior == "late-read" && base.Position >= HeaderSize);

    /// <summary>Throws the selected callback failure.</summary>
    private void ThrowFailure()
    {
        if (behavior.EndsWith("-io", StringComparison.Ordinal))
        {
            throw new IOException("io sentinel");
        }

        if (behavior.EndsWith("-unsupported", StringComparison.Ordinal))
        {
            throw new NotSupportedException("unsupported sentinel");
        }

        throw new InvalidOperationException("operation sentinel");
    }
}
