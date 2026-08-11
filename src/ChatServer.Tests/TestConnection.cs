// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestConnection.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A pair of TCP clients connected to each other, used by the tests that need a real socket.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace ChatServer.Tests;

/// <summary>
/// A pair of TCP clients connected to each other over the loopback interface. <see cref="Registered"/> is the side
/// that is handed to the server, everything the server writes is read from the other side.
/// </summary>
internal sealed class TestConnection : IDisposable
{
    /// <summary>
    /// The side of the connection the test itself reads from and writes to.
    /// </summary>
    private readonly TcpClient peer;

    /// <summary>
    /// The reader of the test side.
    /// </summary>
    private readonly StreamReader reader;

    /// <summary>
    /// The writer of the test side.
    /// </summary>
    private readonly StreamWriter writer;

    /// <summary>
    /// Initializes a new instance of the <see cref="TestConnection"/> class.
    /// </summary>
    /// <param name="registered">The side of the connection that is handed to the server.</param>
    /// <param name="peer">The side of the connection the test uses.</param>
    private TestConnection(TcpClient registered, TcpClient peer)
    {
        this.Registered = registered;
        this.peer = peer;
        this.reader = new StreamReader(peer.GetStream());
        this.writer = new StreamWriter(peer.GetStream())
        {
            AutoFlush = true
        };
    }

    /// <summary>
    /// Gets the side of the connection that is put into the tables of the server or handed to
    /// <see cref="DoCommunicate"/>, so the side the server writes to.
    /// </summary>
    public TcpClient Registered { get; }

    /// <summary>
    /// Creates a connected pair of TCP clients on a free loopback port.
    /// </summary>
    /// <returns>The connected pair as <see cref="TestConnection"/>.</returns>
    public static TestConnection Create()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();

        try
        {
            var peer = new TcpClient();
            peer.Connect((IPEndPoint)listener.LocalEndpoint);
            return new TestConnection(listener.AcceptTcpClient(), peer);
        }
        finally
        {
            listener.Stop();
        }
    }

    /// <summary>
    /// Reads one line the server has written.
    /// </summary>
    /// <param name="timeoutMilliseconds">The time to wait for that line.</param>
    /// <returns>The line as <see cref="string"/> or <c>null</c> if nothing arrived in time.</returns>
    public string? ReadLine(int timeoutMilliseconds = 3000)
    {
        this.peer.GetStream().ReadTimeout = timeoutMilliseconds;

        try
        {
            return this.reader.ReadLine();
        }
        catch (IOException)
        {
            return null;
        }
    }

    /// <summary>
    /// Reads every line that arrives until nothing follows any more. Used to check what a client did and did not
    /// receive, because the order of the sending loops follows the order of a hash table and is not fixed.
    /// </summary>
    /// <param name="timeoutMilliseconds">The time to wait for the next line before giving up.</param>
    /// <returns>The lines as <see cref="List{T}"/>.</returns>
    public List<string> DrainLines(int timeoutMilliseconds = 800)
    {
        var lines = new List<string>();

        while (true)
        {
            var line = this.ReadLine(timeoutMilliseconds);

            if (line is null)
            {
                return lines;
            }

            lines.Add(line);
        }
    }

    /// <summary>
    /// Writes one line to the server, as a chat client would.
    /// </summary>
    /// <param name="line">The line to write.</param>
    public void WriteLine(string line)
    {
        this.writer.WriteLine(line);
    }

    /// <summary>
    /// Closes both sides of the connection.
    /// </summary>
    public void Dispose()
    {
        try
        {
            this.writer.Dispose();
            this.reader.Dispose();
        }
        catch (IOException)
        {
            // A test may have killed one side of the connection on purpose, then there is nothing left to flush.
        }

        this.peer.Dispose();
        this.Registered.Dispose();
        GC.SuppressFinalize(this);
    }
}
