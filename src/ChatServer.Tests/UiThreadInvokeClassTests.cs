// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UiThreadInvokeClassTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="UiThreadInvokeClass" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace ChatServer.Tests;

/// <summary>
/// A class to test the <see cref="UiThreadInvokeClass"/> class. The tests need a control that really belongs to another
/// thread, so every test runs a window with a message loop of its own.
/// </summary>
[TestClass]
public class UiThreadInvokeClassTests
{
    /// <summary>
    /// The event that is set once the window is up and its handle exists.
    /// </summary>
    private readonly ManualResetEventSlim windowIsUp = new(false);

    /// <summary>
    /// The thread that owns the window and runs the message loop.
    /// </summary>
    private Thread? uiThread;

    /// <summary>
    /// The text box that belongs to the window thread.
    /// </summary>
    private TextBox? textBox;

    /// <summary>
    /// The managed id of the thread that owns the text box.
    /// </summary>
    private int uiThreadId;

    /// <summary>
    /// Starts the window on a thread of its own and waits until its handle exists.
    /// </summary>
    [TestInitialize]
    public void StartTheWindow()
    {
        this.uiThread = new Thread(() =>
        {
            using var form = new Form
            {
                ShowInTaskbar = false,
                Size = new Size(200, 100)
            };
            this.textBox = new TextBox();
            form.Controls.Add(this.textBox);
            form.Shown += (_, _) =>
            {
                this.uiThreadId = Environment.CurrentManagedThreadId;
                this.windowIsUp.Set();
            };
            Application.Run(form);
        })
        {
            IsBackground = true
        };

        this.uiThread.SetApartmentState(ApartmentState.STA);
        this.uiThread.Start();
        Assert.IsTrue(this.windowIsUp.Wait(10000), "The window of the test did not come up.");
    }

    /// <summary>
    /// Ends the message loop and waits for the window thread.
    /// </summary>
    [TestCleanup]
    public void StopTheWindow()
    {
        this.textBox?.UiThread(Application.ExitThread);
        this.uiThread?.Join(5000);
        this.windowIsUp.Dispose();
    }

    /// <summary>
    /// Checks whether the code is moved to the thread that owns the control instead of running on the caller.
    /// </summary>
    [TestMethod]
    public void UiThreadInvokeRunsTheCodeOnTheThreadOfTheControl()
    {
        var ranOnThreadId = 0;

        this.textBox!.UiThreadInvoke(() => ranOnThreadId = Environment.CurrentManagedThreadId);

        Assert.AreEqual(this.uiThreadId, ranOnThreadId);
        Assert.AreNotEqual(Environment.CurrentManagedThreadId, ranOnThreadId);
    }

    /// <summary>
    /// Checks whether the fire and forget version reaches the thread that owns the control as well.
    /// </summary>
    [TestMethod]
    public void UiThreadRunsTheCodeOnTheThreadOfTheControl()
    {
        using var codeHasRun = new ManualResetEventSlim(false);
        var ranOnThreadId = 0;

        this.textBox!.UiThread(() =>
        {
            ranOnThreadId = Environment.CurrentManagedThreadId;
            codeHasRun.Set();
        });

        Assert.IsTrue(codeHasRun.Wait(5000), "The code was never run on the window thread.");
        Assert.AreEqual(this.uiThreadId, ranOnThreadId);
    }

    /// <summary>
    /// Checks whether a control without a window handle is written to right away. That is the case in the client
    /// before the window is shown, and it is the reason why the client shows the window before it starts to read.
    /// </summary>
    [TestMethod]
    public void UiThreadInvokeRunsTheCodeOnTheCallerWithoutAHandle()
    {
        using var control = new Control();
        var ranOnThreadId = 0;

        control.UiThreadInvoke(() => ranOnThreadId = Environment.CurrentManagedThreadId);

        Assert.AreEqual(Environment.CurrentManagedThreadId, ranOnThreadId);
    }

    /// <summary>
    /// Checks whether the fire and forget version runs on the caller as well as long as there is no window handle.
    /// </summary>
    [TestMethod]
    public void UiThreadRunsTheCodeOnTheCallerWithoutAHandle()
    {
        using var control = new Control();
        var ranOnThreadId = 0;

        control.UiThread(() => ranOnThreadId = Environment.CurrentManagedThreadId);

        Assert.AreEqual(Environment.CurrentManagedThreadId, ranOnThreadId);
    }
}
