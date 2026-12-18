# Project rules for Claude

## What this is

ChatServer is a small example of a chat over TCP: a console server that every client connects to,
and a WinForms client that shows what everybody wrote. Nothing is abstracted away, there are no
interfaces, no dependency injection and no configuration. The repository is a code example, it is
**not** published as a NuGet package and it has no installer: no `GeneratePackageOnBuild`, no push
script, no setup folder.

One solution `src/ChatServer.sln` with exactly three projects:

- `src/ChatServer/ChatServer.csproj`, `OutputType` `Exe`, `StartupObject` `ChatServer.ChatServer`,
  the server.
- `src/ChatClient/ChatClient.csproj`, `OutputType` `WinExe`, `UseWindowsForms`,
  `RuntimeIdentifiers` `win-x64`, the client.
- `src/ChatServer.Tests/ChatServer.Tests.csproj`, MSTest, added in version 1.0.8.0. It references
  both other projects, so it is `net11.0-windows` with `UseWindowsForms`.

Layout inside `src/ChatServer`:

- `ChatServer.cs`: the class `ChatServer` in the namespace `ChatServer`. `Main` creates the single
  instance, the private constructor owns the `TcpListener` and never returns. The two static
  `Hashtable`s `NickNames` (nick name to `TcpClient`) and `NickNameByConnect` (`TcpClient` to nick
  name) are the whole session state. `SendMsgToAll` and `SendSystemMessage` write to every client
  in the room and drop the ones that fail.
- `DoCommunicate.cs`: one instance per connection. It asks for the nick name, refuses names that
  are already taken, announces the new participant and then reads line after line and hands each
  one to `ChatServer.SendMsgToAll`.
- `GlobalUsings.cs`: all usings of the project.

Layout inside `src/ChatClient`:

- `ChatClient.cs`: the class `ChatClient` in the namespace `ChatClient`. `Main` builds the window in
  code, connects to the server and then runs the WinForms message loop. `KeyUp` sends what was
  typed, `Run` reads from the server on a background thread.
- `UiThreadInvokeClass.cs`: the two extension methods `UiThread` (fire and forget via
  `BeginInvoke`) and `UiThreadInvoke` (blocking via `Invoke`) used to touch controls from that
  thread.
- `GlobalUsings.cs`: all usings of the project.

Layout inside `src/ChatServer.Tests`:

- `ChatServerTests.cs`: the two sending methods. Delivery to every client, the dropped whitespace
  message, and what happens to a client that cannot be written to any more.
- `DoCommunicateTests.cs`: the handshake, the nick name that is already taken, the empty answer and
  a line that travels from one client into the room.
- `UiThreadInvokeClassTests.cs`: both extension methods, once against a control that belongs to
  another thread and once against a control without a window handle. Every test of this class runs
  a real window with a message loop on an STA thread of its own.
- `TestConnection.cs`: a pair of TCP clients connected over the loopback interface. `Registered` is
  the side that is handed to the server, the other side is what the test reads and writes. Reading
  works with a timeout, because a test must also be able to prove that nothing arrived.
- `GlobalUsings.cs`: all usings of the test project.

Repository root: `README.md` (the only user documentation), `Changelog.md`, `License.txt` (MIT),
`.gitattributes` and `.gitignore`. The `.editorconfig` sits in `src`, not in the root. There is no
`Updating.md`, no `HowToUse.md` and no screenshots.

## Build

```powershell
dotnet build src/ChatServer.sln
```

```powershell
dotnet test src/ChatServer.sln
```

- Single target framework in every project, `net11.0` for the server and `net11.0-windows` for the
  client and the tests, no multi-targeting.
- All build properties live directly in the three `.csproj` files and are duplicated there. There is
  **no** `Directory.Build.props` in this repository.
- `TreatWarningsAsErrors` is enabled in every project, so every warning breaks the build, NuGet
  warnings (`NU****`) from restore included. A clean build reports zero warnings, keep it that way.
- `NU1803` (HTTP source usage during restore) is the one warning suppressed via `NoWarn`. Fix
  warnings instead of extending that list. `NuGetAudit` and `NuGetAuditMode=all` are on, so a
  vulnerable transitive package fails the build too.
- Versions come from GitVersion.MsBuild out of the git tags, for example `1.0.8-1` for the first
  commit after tag `1.0.7`. Never edit a version property or an assembly version by hand.
- Restore needs nuget.org. If a private feed is configured globally on the machine and answers 404
  for public packages, restore fails with `NU1301`. Then build with an explicit source:
  `dotnet build src/ChatServer.sln --source https://api.nuget.org/v3/index.json`.
- Tests are MSTest, in the single test project `src/ChatServer.Tests`, which follows the same
  package set as the sibling repositories: `Microsoft.NET.Test.Sdk`, `MSTest.TestAdapter`,
  `MSTest.TestFramework`, `coverlet.collector` and `GitVersion.MsBuild`. `dotnet test` runs 14
  tests. They need no network beyond the loopback interface and no fixture outside the repository,
  but they do open real sockets on a free port and they do open real windows, so a test run needs a
  desktop session.
- The two `Hashtable`s of the server are static, so every test class empties them in its
  `[TestInitialize]`. Do not let the tests run in parallel, the room is shared state.
- Beyond the tests, a behaviour change is verified by running both programs: start the server, it
  prints nothing until a client arrives, then `You are now connected.` per connection. The client
  shows `Welcome to PCChat!` and the question for the nick name in the upper text box, a nick name
  is sent by typing it into the lower box and pressing Enter.
- The server binds the loopback address, so both programs always run on the same machine.

## Code conventions

Follow the surrounding code, it is consistent in every file:

- File header comment block with `<copyright file="..." company="Hämmer Electronics">` and a
  `<summary>`, then the file-scoped namespace.
- XML doc comments on every type and every member, private members included, no exceptions.
- `Nullable`, `ImplicitUsings` and `LangVersion latest` are enabled.
- New `using` directives go into the `GlobalUsings.cs` of the respective project, inside the
  existing `#pragma warning disable IDE0065` block, never at the top of a file. The editorconfig
  requires usings inside the namespace (`csharp_using_directive_placement=inside_namespace:warning`),
  which global usings cannot satisfy, that is what the pragma is for. Do not add other pragmas. The
  comment text in that block is German because Visual Studio generated it, leave it alone.
- Fields, properties, methods and events are always accessed with `this.` qualification
  (`dotnet_style_qualification_for_*` at severity `warning`). In the two applications that only ever
  applies to `DoCommunicate`, everything else there is static, in the test project it applies
  throughout.
- `src/.editorconfig` also enforces braces everywhere, no multiple blank lines, four spaces, CRLF,
  UTF-8, file scoped namespaces, `System` usings sorted first and `IDE0005` as warning. Analyzer
  warnings are fixed, not silenced.
- The editorconfig is not enforced during the build (`EnforceCodeStyleInBuild` is not set), so the
  IDE reports these rules, not `dotnet build`.

## Known quirks

Do not silently "clean up" these, they are existing behaviour:

- **The class name equals the namespace name.** `ChatServer.ChatServer` and
  `ChatClient.ChatClient`. That is why `ChatServer.csproj` needs the fully qualified
  `StartupObject`, and why calls in `DoCommunicate.cs` read `ChatServer.SendMsgToAll` and resolve to
  the class, not to the namespace. Renaming either one touches the project file as well.
- **`ChatClient` is not a `Form`.** The window is a plain `Form` instance built in `Main`, and the
  two text boxes are reached by index: `Controls[0]` is the output box (docked fill),
  `Controls[1]` is the input box (docked bottom). Adding a control shifts those indices and breaks
  both `Main` and `Run`.
- **The window is shown before the reader thread starts.** `Main` calls `client.Show()` and only
  then starts the thread that runs `Run`, so the control handles exist when the first line arrives.
  Without a handle `InvokeRequired` is false and `UiThreadInvoke` would append on the reader thread.
  `Application.Run` at the end of `Main` pumps the message loop and returns when the window is
  closed.
- **The reader thread reads, the UI thread only appends.** `Run` calls `ReadLine` on its own thread
  and hands only the `AppendText` to `UiThreadInvoke`. Moving the read into that lambda blocks the
  UI thread until the next message arrives, which locks the window up completely.
- **Port 4296 and loopback only.** The server binds `IPAddress.Loopback`, the client connects to
  `127.0.0.1`, the port is a literal in both programs. There is no configuration file and no
  command line, so chatting between machines needs a code change.
- **The client needs the server first.** `tcpClient.Connect` runs before the message loop starts,
  so without a running server the client dies in an unhandled `SocketException`.
- **Any newline sends.** `KeyUp` sends as soon as the input box holds more than one line, so the
  Enter key sends the text as a side effect of the box being multiline. There is no send button and
  no key check.
- **Two threads per connection.** `DoCommunicate` starts a thread for `StartChat`, which does the
  handshake and then starts a second thread for `RunChat` before it ends. The first thread only
  exists for the handshake.
- **The session state is unsynchronized.** Both `Hashtable`s are static, every connection thread
  writes to them and there is no lock. The sending loops work on a copy of `NickNames.Values`,
  which is what keeps them from throwing while somebody joins.
- **A new `StreamWriter` per message.** Every send wraps the network stream in a fresh
  `StreamWriter`, writes, flushes and abandons it. Disposing it would close the underlying stream
  and end the connection, so it is left to the garbage collector on purpose.
- **Dead clients are detected while sending, and one message late.** There is no keep alive. A
  client that has gone away is noticed by the exception in the send loop, and only there is it
  removed from both `Hashtable`s and announced as having left the room. The first write after the
  client vanished still succeeds, because the socket is only half closed at that point, so the
  announcement usually reaches the room one message after the client actually left.
- **`SendMsgToAll` and `SendSystemMessage` are near duplicates.** Same loop, slightly different
  cleanup: `SendMsgToAll` announces the client that just failed, `SendSystemMessage` only removes
  it, which is what keeps the announcement from recursing.
- **`UiThread` is unused.** Only `UiThreadInvoke` is called. The unused sibling stays, it is part of
  the public surface of the example.
- **`License.txt` exists three times**, in the root and once per project directory, all tracked and
  identical, none of them referenced by a `.csproj`. `Chat.ico` exists twice, once per project,
  and both projects point at their own copy with `ApplicationIcon`.
- **AppVeyor badge without CI in the repository.** `README.md` links an AppVeyor build that is
  configured outside of this repository. There is no `.github` folder and no pipeline file here.
- **`src/ChatServer.sln.DotSettings`** is tracked and holds nothing but a ReSharper user dictionary
  with the single word `H_00E4mmer`. Leave it alone.
- **`.gitattributes` sets `* text=auto`**, every rule of the Visual Studio template below it is
  commented out. The two `.ico` files are kept out of line ending normalization by git's own
  content heuristic, not by a rule. Any binary file that git could mistake for text needs its own
  rule.

## Releasing

1. Make the change.
2. Add an entry at the top of `Changelog.md` in the existing format:
   `* **Version 1.0.8.0 (2026-08-11)** : Short description.`
3. Commit that.
4. Tag the commit with the plain version number, no `v` prefix (`1.0.8`, `1.0.7`, ...). The existing
   tags are lightweight tags, create new ones the same way.
5. Push the commits and the tag.

The version in the `Changelog.md` has four parts (`1.0.8.0`), the tag has three (`1.0.8`).
GitVersion turns the tag into the assembly version, so an untagged commit produces something like
`1.0.8-1+Branch.master.Sha...`. There is no installer to build and no package to push, so the
release ends with the push.

## Git

- **Never amend a commit.** No `git commit --amend`, not for a typo in the message, not to add a
  forgotten file, not even when the commit is still local. Write a follow-up commit instead. The
  release versions come from tags on exact commits, an amended commit leaves its tag pointing at a
  commit that no longer exists in the branch.

## Writing style

- Commit messages are written **in English only**: short, precise subject line, explanatory body
  when needed.
- Code comments and comments in project files such as `.csproj` are **always English**, regardless
  of the language used in the conversation.
- **No em dashes or en dashes** (`—`, `–`), neither in prose, commit messages, code comments nor
  documentation. Use a regular hyphen, comma, colon, parentheses or a separate sentence.
- German texts (documentation, chat replies) always use real umlauts and ß, never ASCII
  transliterations such as `ae`, `oe`, `ue` or `ss`. Identifiers, file names and configuration keys
  stay unchanged where umlauts are technically undesirable.
