// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DoCommunicateTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="DoCommunicate" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace ChatServer.Tests;

/// <summary>
/// A class to test the <see cref="DoCommunicate"/> class. Every test drives a real connection, because the class does
/// its work on threads of its own and only talks through the socket it was given.
/// </summary>
[TestClass]
public class DoCommunicateTests
{
    /// <summary>
    /// The lines the server writes after a nick name was accepted.
    /// </summary>
    private const string NowTalking = "Now Talking.....";

    /// <summary>
    /// The line the server writes below <see cref="NowTalking"/>.
    /// </summary>
    private const string Separator = "-------------------------------";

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
    /// Checks the whole handshake: the greeting, the question, the announcement in the room and both table entries.
    /// </summary>
    [TestMethod]
    public void TheHandshakeAsksForANicknameAndAnnouncesTheClient()
    {
        using var bob = TestConnection.Create();
        _ = new DoCommunicate(bob.Registered);

        Assert.AreEqual("Welcome to PCChat!", bob.ReadLine());
        Assert.AreEqual("What is your nickname? ", bob.ReadLine());
        bob.WriteLine("bob");

        Assert.AreEqual("** bob ** Has joined the room", bob.ReadLine());
        Assert.AreEqual(NowTalking, bob.ReadLine());
        Assert.AreEqual(Separator, bob.ReadLine());
        Assert.IsTrue(ChatServer.NickNames.Contains("bob"));
        Assert.AreEqual("bob", ChatServer.NickNameByConnect[bob.Registered] as string);
    }

    /// <summary>
    /// Checks whether a nick name that is already taken is refused and asked for again, and whether the second answer
    /// is accepted.
    /// </summary>
    [TestMethod]
    public void ANicknameThatIsTakenIsRefusedAndAskedForAgain()
    {
        using var bob = TestConnection.Create();
        using var second = TestConnection.Create();
        ChatServer.NickNames.Add("bob", bob.Registered);
        ChatServer.NickNameByConnect.Add(bob.Registered, "bob");
        _ = new DoCommunicate(second.Registered);

        Assert.AreEqual("Welcome to PCChat!", second.ReadLine());
        Assert.AreEqual("What is your nickname? ", second.ReadLine());
        second.WriteLine("bob");

        Assert.AreEqual("ERROR - Nickname already exists! Please try a new one", second.ReadLine());
        Assert.AreEqual("What is your nickname? ", second.ReadLine());
        second.WriteLine("alice");

        Assert.AreEqual("** alice ** Has joined the room", second.ReadLine());
        Assert.AreEqual(NowTalking, second.ReadLine());
        Assert.AreEqual(Separator, second.ReadLine());
        Assert.AreEqual(2, ChatServer.NickNames.Count);
        Assert.IsTrue(ChatServer.NickNames.Contains("alice"));
    }

    /// <summary>
    /// Checks whether an answer without any content ends the handshake instead of adding a client without a name.
    /// </summary>
    [TestMethod]
    public void AnEmptyNicknameEndsTheHandshake()
    {
        using var bob = TestConnection.Create();
        _ = new DoCommunicate(bob.Registered);

        Assert.AreEqual("Welcome to PCChat!", bob.ReadLine());
        Assert.AreEqual("What is your nickname? ", bob.ReadLine());
        bob.WriteLine("   ");

        Assert.AreEqual(0, bob.DrainLines().Count);
        Assert.AreEqual(0, ChatServer.NickNames.Count);
        Assert.AreEqual(0, ChatServer.NickNameByConnect.Count);
    }

    /// <summary>
    /// Checks whether a line a client sends after the handshake reaches the other clients in the room.
    /// </summary>
    [TestMethod]
    public void ALineOfAClientReachesTheRoom()
    {
        using var alice = TestConnection.Create();
        using var bob = TestConnection.Create();
        ChatServer.NickNames.Add("alice", alice.Registered);
        ChatServer.NickNameByConnect.Add(alice.Registered, "alice");
        _ = new DoCommunicate(bob.Registered);

        Assert.AreEqual("Welcome to PCChat!", bob.ReadLine());
        Assert.AreEqual("What is your nickname? ", bob.ReadLine());
        bob.WriteLine("bob");
        Assert.AreEqual(Separator, bob.DrainLines()[^1]);
        Assert.AreEqual("** bob ** Has joined the room", alice.ReadLine());

        bob.WriteLine("hello room");

        Assert.AreEqual("bob: hello room", alice.ReadLine());
    }
}
