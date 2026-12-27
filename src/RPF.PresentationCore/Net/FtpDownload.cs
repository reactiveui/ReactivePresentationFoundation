// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace MS.Internal;

/// <summary>
/// Downloads one file from an FTP server the way WPF's <c>FtpWebRequest</c> does for an <c>ftp:</c> image or profile: binary type, passive mode,
/// the user name and password of the URI or an anonymous login, and the file name relative to the login directory (RFC 1738).
/// </summary>
internal static class FtpDownload
{
    /// <summary>The time in milliseconds that a connection waits for the server, which is the default of <c>FtpWebRequest</c>.</summary>
    private const int TimeoutMilliseconds = 100_000;

    /// <summary>The reply code of the greeting of the server.</summary>
    private const int ServiceReady = 220;

    /// <summary>The reply code that asks for a password.</summary>
    private const int PasswordRequired = 331;

    /// <summary>The reply code of a completed login.</summary>
    private const int LoggedIn = 230;

    /// <summary>The reply code of a login that needs no password.</summary>
    private const int LoginNotNeeded = 202;

    /// <summary>The reply code of a command that succeeded.</summary>
    private const int CommandOk = 200;

    /// <summary>The reply code of the extended passive mode answer.</summary>
    private const int ExtendedPassive = 229;

    /// <summary>The reply code of the passive mode answer.</summary>
    private const int Passive = 227;

    /// <summary>The reply code of a data connection that is open and starts to transfer.</summary>
    private const int DataConnectionOpen = 125;

    /// <summary>The reply code of a transfer that is about to start.</summary>
    private const int FileStatusOk = 150;

    /// <summary>The number of bits in a byte, which combines the two port bytes of a passive answer.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The number of address bytes before the port bytes of a passive answer.</summary>
    private const int PassiveAddressFields = 4;

    /// <summary>The number of comma separated fields of a passive answer: four address bytes and two port bytes.</summary>
    private const int PassiveFieldCount = PassiveAddressFields + 2;

    /// <summary>The largest port number.</summary>
    private const int MaximumPort = 65_535;

    /// <summary>Opens a file for reading.</summary>
    /// <param name="uri">The absolute <c>ftp:</c> URI of the file.</param>
    /// <returns>The stream of the file, which closes both connections when it is disposed.</returns>
    /// <exception cref="WebException">The server could not be reached or refused the request.</exception>
    internal static Stream Open(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        var path = GetFilePath(uri);
        Socket control = new(SocketType.Stream, ProtocolType.Tcp) { ReceiveTimeout = TimeoutMilliseconds, SendTimeout = TimeoutMilliseconds };
        try
        {
            Connect(control, uri.DnsSafeHost, uri.Port);
            var session = new Session(control);
            _ = session.Expect(ServiceReady);
            Login(session, uri);
            session.Send("TYPE I");
            _ = session.Expect(CommandOk);
            var data = OpenDataConnection(session, control);
            try
            {
                session.Send($"RETR {path}");
                _ = session.Expect(DataConnectionOpen, FileStatusOk);
                return new DataStream(data, session);
            }
            catch
            {
                data.Dispose();
                throw;
            }
        }
        catch
        {
            control.Dispose();
            throw;
        }
    }

    /// <summary>Gets the file name that the RETR command carries.</summary>
    /// <param name="uri">The FTP URI.</param>
    /// <returns>The unescaped path without its leading separator, which is relative to the login directory.</returns>
    private static string GetFilePath(Uri uri)
    {
        var path = Uri.UnescapeDataString(uri.AbsolutePath);
        if (path.StartsWith('/'))
        {
            path = path[1..];
        }

        if (path.Length == 0 || path.AsSpan().ContainsAny('\r', '\n'))
        {
            throw new UriFormatException("The FTP address does not name a file.");
        }

        return path;
    }

    /// <summary>Connects a socket and reports a failure as the web exception that <c>FtpWebRequest</c> throws.</summary>
    /// <param name="socket">The socket.</param>
    /// <param name="host">The host name or address.</param>
    /// <param name="port">The port.</param>
    private static void Connect(Socket socket, string host, int port)
    {
        try
        {
            socket.Connect(host, port);
        }
        catch (SocketException exception)
        {
            throw new WebException($"Unable to connect to the remote server: {exception.Message}", exception, WebExceptionStatus.ConnectFailure, null);
        }
    }

    /// <summary>Logs in with the credentials of the URI, or anonymously.</summary>
    /// <param name="session">The control connection.</param>
    /// <param name="uri">The FTP URI.</param>
    private static void Login(Session session, Uri uri)
    {
        var credentials = uri.UserInfo;
        var separator = credentials.IndexOf(':', StringComparison.Ordinal);
        var account = separator < 0 ? credentials : credentials[..separator];
        var user = credentials.Length == 0 ? "anonymous" : Uri.UnescapeDataString(account);
        session.Send($"USER {user}");
        if (session.Expect(PasswordRequired, LoggedIn, LoginNotNeeded) != PasswordRequired)
        {
            return;
        }

        // FTP guests supply a public contact identifier. Decode a supplied secret only if the server requests it.
        var response = credentials.Length == 0 ? "anonymous@" : string.Empty;
        if (separator >= 0)
        {
            response = Uri.UnescapeDataString(credentials[(separator + 1)..]);
        }

        session.Send($"PASS {response}");
        _ = session.Expect(LoggedIn, LoginNotNeeded);
    }

    /// <summary>Asks the server for a passive port and connects to it.</summary>
    /// <param name="session">The control connection.</param>
    /// <param name="control">The control socket, whose peer address also serves the data connection.</param>
    /// <returns>The connected data socket.</returns>
    private static Socket OpenDataConnection(Session session, Socket control)
    {
        session.Send("EPSV");
        int port;
        if (session.Read() == ExtendedPassive)
        {
            port = ParseExtendedPort(session.LastText);
        }
        else
        {
            session.Send("PASV");
            _ = session.Expect(Passive);
            port = ParsePassivePort(session.LastText);
        }

        var address = ((IPEndPoint)control.RemoteEndPoint!).Address;
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        Socket data = new(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { ReceiveTimeout = TimeoutMilliseconds, SendTimeout = TimeoutMilliseconds };
        try
        {
            data.Connect(address, port);
            return data;
        }
        catch (SocketException exception)
        {
            data.Dispose();
            throw new WebException($"Unable to connect to the remote server: {exception.Message}", exception, WebExceptionStatus.ConnectFailure, null);
        }
    }

    /// <summary>Reads the port of a <c>229 Entering Extended Passive Mode (|||port|)</c> answer.</summary>
    /// <param name="text">The reply text.</param>
    /// <returns>The port.</returns>
    private static int ParseExtendedPort(string text)
    {
        var open = text.IndexOf('(', StringComparison.Ordinal);
        var close = text.IndexOf(')', open + 1);
        if (open >= 0 && close > open)
        {
            var fields = text.AsSpan(open + 1, close - open - 1);
            var delimiter = !fields.IsEmpty ? fields[0] : '|';
            var parts = fields.ToString().Split(delimiter);
            if (parts.Length > PassiveAddressFields && int.TryParse(parts[PassiveAddressFields - 1], NumberStyles.None, CultureInfo.InvariantCulture, out var port) &&
                port is > 0 and <= MaximumPort)
            {
                return port;
            }
        }

        throw new WebException("The FTP server sent an invalid passive answer.", WebExceptionStatus.ProtocolError);
    }

    /// <summary>Reads the port of a <c>227 Entering Passive Mode (h1,h2,h3,h4,p1,p2)</c> answer.</summary>
    /// <param name="text">The reply text.</param>
    /// <returns>The port.</returns>
    private static int ParsePassivePort(string text)
    {
        var open = text.IndexOf('(', StringComparison.Ordinal);
        var close = text.IndexOf(')', open + 1);
        if (open >= 0 && close > open)
        {
            var parts = text.Substring(open + 1, close - open - 1).Split(',');
            if (parts.Length == PassiveFieldCount &&
                int.TryParse(parts[PassiveAddressFields], NumberStyles.None, CultureInfo.InvariantCulture, out var high) &&
                int.TryParse(parts[PassiveAddressFields + 1], NumberStyles.None, CultureInfo.InvariantCulture, out var low) &&
                high <= byte.MaxValue && low <= byte.MaxValue)
            {
                var port = (high << BitsPerByte) | low;
                if (port > 0)
                {
                    return port;
                }
            }
        }

        throw new WebException("The FTP server sent an invalid passive answer.", WebExceptionStatus.ProtocolError);
    }

    /// <summary>The control connection: commands go out as lines and replies come back as lines.</summary>
    private sealed class Session : IDisposable
    {
        /// <summary>The length of a reply code.</summary>
        private const int ReplyCodeLength = 3;

        /// <summary>The position of the separator after the reply code.</summary>
        private const int SeparatorIndex = 3;

        /// <summary>The reader of the replies.</summary>
        private readonly StreamReader _reader;

        /// <summary>The writer of the commands.</summary>
        private readonly StreamWriter _writer;

        /// <summary>Initializes a new instance of the <see cref="Session"/> class.</summary>
        /// <param name="socket">The connected control socket, which the session owns.</param>
        internal Session(Socket socket)
        {
            var stream = new NetworkStream(socket, ownsSocket: true);
            _reader = new(stream, Encoding.UTF8);
            _writer = new(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)) { NewLine = "\r\n", AutoFlush = true };
        }

        /// <summary>Gets the text of the last line of the reply that was read last.</summary>
        internal string LastText { get; private set; } = string.Empty;

        /// <summary>Releases the connection after asking the server to end the session.</summary>
        public void Dispose()
        {
            try
            {
                _writer.WriteLine("QUIT");
            }
            catch (IOException)
            {
                // The server has already dropped the connection.
            }

            _writer.Dispose();
            _reader.Dispose();
        }

        /// <summary>Sends a command line.</summary>
        /// <param name="command">The command and its argument.</param>
        internal void Send(string command) => _writer.WriteLine(command);

        /// <summary>Reads a complete reply, which may span several lines.</summary>
        /// <returns>The reply code.</returns>
        internal int Read()
        {
            var line = ReadLine();
            if (line.Length < ReplyCodeLength || !int.TryParse(line.AsSpan(0, ReplyCodeLength), NumberStyles.None, CultureInfo.InvariantCulture, out var code))
            {
                throw new WebException("The FTP server sent an invalid reply.", WebExceptionStatus.ProtocolError);
            }

            // A line of the form "123-" opens a multi-line reply that ends with a line of the form "123 ".
            if (line.Length > SeparatorIndex && line[SeparatorIndex] == '-')
            {
                var terminator = string.Concat(line.AsSpan(0, ReplyCodeLength), " ");
                do
                {
                    line = ReadLine();
                }
                while (!line.StartsWith(terminator, StringComparison.Ordinal));
            }

            LastText = line.Length > SeparatorIndex ? line[(SeparatorIndex + 1)..] : string.Empty;
            return code;
        }

        /// <summary>Reads a reply and requires one of the codes.</summary>
        /// <param name="codes">The accepted reply codes.</param>
        /// <returns>The reply code.</returns>
        internal int Expect(params ReadOnlySpan<int> codes)
        {
            var code = Read();
            if (codes.Contains(code))
            {
                return code;
            }

            throw new WebException($"The remote server returned an error: ({code.ToString(CultureInfo.InvariantCulture)}) {LastText}", WebExceptionStatus.ProtocolError);
        }

        /// <summary>Reads one line of a reply.</summary>
        /// <returns>The line without its line break.</returns>
        private string ReadLine() =>
            _reader.ReadLine() ?? throw new WebException("The FTP server closed the connection.", WebExceptionStatus.ConnectionClosed);
    }

    /// <summary>The data connection of a download: reading it ends with the end of the file, and disposing it ends the session.</summary>
    /// <param name="data">The connected data socket, which the stream owns.</param>
    /// <param name="session">The control connection, which the stream owns.</param>
    private sealed class DataStream(Socket data, Session session) : Stream
    {
        /// <summary>The stream over the data socket.</summary>
        private readonly NetworkStream _stream = new(data, ownsSocket: true);

        /// <summary>Whether the stream has been disposed.</summary>
        private bool _disposed;

        /// <inheritdoc />
        public override bool CanRead => !_disposed;

        /// <inheritdoc />
        public override bool CanSeek => false;

        /// <inheritdoc />
        public override bool CanWrite => false;

        /// <inheritdoc />
        public override long Length => throw new NotSupportedException();

        /// <inheritdoc />
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        /// <inheritdoc />
        public override int Read(byte[] buffer, int offset, int count) => _stream.Read(buffer, offset, count);

        /// <inheritdoc />
        public override int Read(Span<byte> buffer) => _stream.Read(buffer);

        /// <inheritdoc />
        public override void Flush()
        {
        }

        /// <inheritdoc />
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        /// <inheritdoc />
        public override void SetLength(long value) => throw new NotSupportedException();

        /// <inheritdoc />
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing && !_disposed)
            {
                _disposed = true;
                _stream.Dispose();
                session.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
