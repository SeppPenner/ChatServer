// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ChatServerTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="ChatServer" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace ChatServer.Tests;

/// <summary>
/// A class to test the <see cref="ChatServer"/> class.
/// </summary>
[TestClass]
public class ChatServerTests
{
    /// <summary>
    /// Empties the room. Both tables are static, so every test starts from the state the very first client sees.
    /// </summary>
    [TestInitialize]
    public void EmptyTheRoom()
    {
        ChatServer.NickNames.Clear();
        ChatServer.NickNameByConnect.Clear();
    }

    /// <summary>
    /// Checks whether a message reaches every client in the room, with the nick name of the sender in front of it.
    /// </summary>
    [TestMethod]
    public void SendMsgToAllWritesTheNicknameAndTheMessageToEveryClient()
    {
        using var bob = TestConnection.Create();
        using var alice = TestConnection.Create();
        Join("bob", bob);
        Join("alice", alice);

        ChatServer.SendMsgToAll("bob", "hello");

        Assert.AreEqual("bob: hello", bob.ReadLine());
        Assert.AreEqual("bob: hello", alice.ReadLine());
    }

    /// <summary>
    /// Checks whether a message that holds nothing but whitespace is dropped instead of being sent as an empty line.
    /// </summary>
    [TestMethod]
    public void SendMsgToAllWithAWhitespaceMessageWritesNothing()
    {
        using var bob = TestConnection.Create();
        Join("bob", bob);

        ChatServer.SendMsgToAll("bob", "   ");

        Assert.AreEqual(0, bob.DrainLines().Count);
    }

    /// <summary>
    /// Checks whether a system message is written as it is, without a nick name in front of it.
    /// </summary>
    [TestMethod]
    public void SendSystemMessageWritesTheMessageWithoutANickname()
    {
        using var bob = TestConnection.Create();
        Join("bob", bob);

        ChatServer.SendSystemMessage("** alice ** Has joined the room");

        Assert.AreEqual("** alice ** Has joined the room", bob.ReadLine());
    }

    /// <summary>
    /// Checks whether a client that cannot be written to any more is removed from both tables. That is the only
    /// place where the server notices that somebody is gone.
    /// </summary>
    [TestMethod]
    public void SendMsgToAllWithAClosedClientRemovesItFromBothTables()
    {
        using var gone = TestConnection.Create();
        Join("alice", gone);
        gone.Registered.Dispose();

        ChatServer.SendMsgToAll("bob", "hello");

        Assert.AreEqual(0, ChatServer.NickNames.Count);
        Assert.AreEqual(0, ChatServer.NickNameByConnect.Count);
    }

    /// <summary>
    /// Checks whether the room is told that the client which just failed has left, and whether the clients that are
    /// still there keep both the chat message and their entries.
    /// </summary>
    [TestMethod]
    public void SendMsgToAllWithAClosedClientAnnouncesThatItLeft()
    {
        using var bob = TestConnection.Create();
        using var gone = TestConnection.Create();
        Join("bob", bob);
        Join("alice", gone);
        gone.Registered.Dispose();

        ChatServer.SendMsgToAll("bob", "hello");

        var lines = bob.DrainLines();
        CollectionAssert.Contains(lines, "bob: hello");
        CollectionAssert.Contains(lines, "** alice ** has left the room.");
        Assert.AreEqual(1, ChatServer.NickNames.Count);
        Assert.IsTrue(ChatServer.NickNames.Contains("bob"));
    }

    /// <summary>
    /// Checks whether a system message removes a client that cannot be written to as well, and whether it does not
    /// announce it, which is what keeps the announcement of a leaving client from repeating itself.
    /// </summary>
    [TestMethod]
    public void SendSystemMessageWithAClosedClientRemovesItSilently()
    {
        using var bob = TestConnection.Create();
        using var gone = TestConnection.Create();
        Join("bob", bob);
        Join("alice", gone);
        gone.Registered.Dispose();

        ChatServer.SendSystemMessage("** eve ** Has joined the room");

        var lines = bob.DrainLines();
        CollectionAssert.Contains(lines, "** eve ** Has joined the room");
        Assert.AreEqual(0, lines.FindAll(line => line.Contains("has left the room")).Count);
        Assert.AreEqual(1, ChatServer.NickNames.Count);
        Assert.AreEqual(1, ChatServer.NickNameByConnect.Count);
    }

    /// <summary>
    /// Puts a client into both tables of the server, the way <see cref="DoCommunicate"/> does it after the handshake.
    /// </summary>
    /// <param name="nickName">The nick name.</param>
    /// <param name="connection">The connection whose registered side joins the room.</param>
    private static void Join(string nickName, TestConnection connection)
    {
        ChatServer.NickNames.Add(nickName, connection.Registered);
        ChatServer.NickNameByConnect.Add(connection.Registered, nickName);
    }
}
