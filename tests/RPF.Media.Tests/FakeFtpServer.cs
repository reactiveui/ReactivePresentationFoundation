// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;

namespace RPF.Media.Tests;

/// <summary>A loopback FTP server that serves a fixed set of files in binary passive mode with independent control connections.</summary>
internal sealed class FakeFtpServer : IDisposable
{
    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>Limits command history during repeated benchmark requests.</summary>
    private const int HistoryLimit = 128;

    /// <summary>The loopback listener of the control connection.</summary>
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

    /// <summary>The served files by their path relative to the login directory.</summary>
    private readonly Dictionary<string, byte[]> _files;

    /// <summary>Whether the server answers the extended passive command.</summary>
    private readonly bool _extendedPassive;

    /// <summary>The commands that clients sent, in order.</summary>
    private readonly List<string> _commands = [];

    /// <summary>Initializes a new instance of the <see cref="FakeFtpServer"/> class and starts listening.</summary>
    /// <param name="files">The served files by path relative to the login directory.</param>
    /// <param name="extendedPassive">Whether the extended passive command is answered; otherwise only the plain passive command is.</param>
    internal FakeFtpServer(Dictionary<string, byte[]> files, bool extendedPassive = true)
    {
        _files = files;
        _extendedPassive = extendedPassive;
        _listener.Start();
        _ = Task.Run(ServeAsync);
    }

    /// <summary>Gets the port of the control connection.</summary>
    internal int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    /// <summary>Gets the commands that clients sent, in order.</summary>
    internal string[] Commands
    {
        get
        {
            lock (_commands)
            {
                return [.. _commands];
            }
        }
    }

    /// <summary>Stops listening.</summary>
    public void Dispose()
    {
        _listener.Stop();
        _listener.Dispose();
    }

    /// <summary>Gets the address of a served file.</summary>
    /// <param name="path">The path relative to the login directory.</param>
    /// <param name="userInfo">The optional user information of the address.</param>
    /// <returns>The <c>ftp:</c> address.</returns>
    internal Uri GetUri(string path, string? userInfo = null) =>
        new($"ftp://{(userInfo is null ? string.Empty : $"{userInfo}@")}127.0.0.1:{Port.ToString(CultureInfo.InvariantCulture)}/{path}");

    /// <summary>Accepts control connections until the listener stops.</summary>
    /// <returns>The task of the accept loop.</returns>
    private async Task ServeAsync()
    {
        try
        {
            while (true)
            {
                var client = await _listener.AcceptTcpClientAsync().ConfigureAwait(false);
                _ = HandleQuietlyAsync(client);
            }
        }
        catch (SocketException)
        {
            // The listener stopped.
        }
        catch (ObjectDisposedException)
        {
            // The listener stopped.
        }
    }

    /// <summary>Answers one control connection and lets the next client in when this one drops the connection before the last reply.</summary>
    /// <param name="client">The control connection.</param>
    /// <returns>The task of the session.</returns>
    private async Task HandleQuietlyAsync(TcpClient client)
    {
        try
        {
            await HandleAsync(client).ConfigureAwait(false);
        }
        catch (IOException)
        {
            // The client ended the session while a reply was still being written.
        }
        finally
        {
            client.Dispose();
        }
    }

    /// <summary>Answers the commands of one control connection.</summary>
    /// <param name="client">The control connection.</param>
    /// <returns>The task of the session.</returns>
    private async Task HandleAsync(TcpClient client)
    {
        var stream = client.GetStream();
        using var reader = new StreamReader(stream);
        await using var writer = new StreamWriter(stream) { NewLine = "\r\n", AutoFlush = true };
        TcpListener? data = null;
        try
        {
            await writer.WriteLineAsync("220 ready").ConfigureAwait(false);
            while (await reader.ReadLineAsync().ConfigureAwait(false) is { } line)
            {
                lock (_commands)
                {
                    if (_commands.Count < HistoryLimit)
                    {
                        _commands.Add(line);
                    }
                }

                var space = line.IndexOf(' ', StringComparison.Ordinal);
                var verb = (space < 0 ? line : line[..space]).ToUpperInvariant();
                var argument = space < 0 ? string.Empty : line[(space + 1)..];
                if (verb == "QUIT")
                {
                    await writer.WriteLineAsync("221 bye").ConfigureAwait(false);
                    return;
                }

                if (verb is "EPSV" or "PASV")
                {
                    data?.Stop();
                    data = new(IPAddress.Loopback, 0);
                    data.Start();
                }

                await AnswerAsync(writer, verb, argument, data).ConfigureAwait(false);
            }
        }
        finally
        {
            data?.Stop();
        }
    }

    /// <summary>Answers one command.</summary>
    /// <param name="writer">The writer of the replies.</param>
    /// <param name="verb">The upper-case command.</param>
    /// <param name="argument">The argument of the command.</param>
    /// <param name="data">The passive listener of the session, if one was opened.</param>
    /// <returns>The task of the answer.</returns>
    private async Task AnswerAsync(StreamWriter writer, string verb, string argument, TcpListener? data)
    {
        var port = data is null ? 0 : ((IPEndPoint)data.LocalEndpoint).Port;
        var reply = verb switch
        {
            "USER" => "331 password please",
            "PWD" => "257 \"/\"",
            "PASS" => "230 welcome",
            "TYPE" => "200 binary",
            "EPSV" when _extendedPassive => $"229 Entering Extended Passive Mode (|||{port.ToString(CultureInfo.InvariantCulture)}|)",
            "PASV" => $"227 Entering Passive Mode (127,0,0,1,{(port >> BitsPerByte).ToString(CultureInfo.InvariantCulture)},{(port & byte.MaxValue).ToString(CultureInfo.InvariantCulture)})",
            "OPTS" => "200 UTF8 enabled",
            "RETR" => null,
            _ => "500 not understood",
        };
        if (reply is not null)
        {
            await writer.WriteLineAsync(reply).ConfigureAwait(false);
            return;
        }

        if (!_files.TryGetValue(argument.TrimStart('/'), out var bytes) || data is null)
        {
            await writer.WriteLineAsync("550 File unavailable").ConfigureAwait(false);
            return;
        }

        await writer.WriteLineAsync("150 opening data connection").ConfigureAwait(false);
        using (var client = await data.AcceptTcpClientAsync().ConfigureAwait(false))
        {
            await client.GetStream().WriteAsync(bytes).ConfigureAwait(false);
        }

        await writer.WriteLineAsync("226 transfer complete").ConfigureAwait(false);
    }
}
