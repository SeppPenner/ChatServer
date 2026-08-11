// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ChatClient.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The chat client.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace ChatClient;

/// <summary>
/// The chat client.
/// </summary>
public class ChatClient
{
    /// <summary>
    /// The client.
    /// </summary>
    private static Form client = new();

    /// <summary>
    /// The TCP client.
    /// </summary>
    private static TcpClient tcpClient = new();

    /// <summary>
    /// The main method.
    /// </summary>
    [STAThread]
    public static void Main()
    {
        client = new Form { Text = "PCChat - Chat Client" };

        client.Controls.Add(new TextBox());
        client.Controls[0].Dock = DockStyle.Fill;
        client.Controls.Add(new TextBox());
        client.Controls[1].Dock = DockStyle.Bottom;
        ((TextBox)client.Controls[0]).Multiline = true;
        ((TextBox)client.Controls[1]).Multiline = true;
        client.WindowState = FormWindowState.Maximized;

        // The window is shown before the reader thread starts so that the control handles already
        // exist when the first line arrives. Without a handle UiThreadInvoke would append on the
        // reader thread instead of on the UI thread.
        client.Show();
        ((TextBox)client.Controls[1]).KeyUp += KeyUp!;
        tcpClient = new TcpClient();
        tcpClient.Connect("127.0.0.1", 4296);
        var chatThread = new Thread(Run) { IsBackground = true };
        chatThread.Start();

        // Application.Run pumps the message loop and returns when the window is closed. The reader
        // thread is a background thread, so it does not keep the process alive after that.
        Application.Run(client);
    }

    /// <summary>
    /// Handles the key up event.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private static void KeyUp(object sender, KeyEventArgs e)
    {
        var txtChat = (TextBox)sender;

        if (txtChat.Lines.Length <= 1)
        {
            return;
        }

        var writer = new StreamWriter(tcpClient.GetStream());
        writer.WriteLine(txtChat.Text);
        writer.Flush();
        txtChat.Text = string.Empty;
        txtChat.Lines = null;
    }

    /// <summary>
    /// Runs the chat client.
    /// </summary>
    private static void Run()
    {
        try
        {
            var reader = new StreamReader(tcpClient.GetStream());

            while (true)
            {
                // The line is read on this thread and only the appending is moved to the UI thread,
                // so a blocking read never freezes the window.
                var line = reader.ReadLine();

                if (line is null)
                {
                    return;
                }

                var txtChat = (TextBox)client.Controls[0];

                txtChat.UiThreadInvoke(
                    () =>
                    {
                        txtChat.AppendText($"{line}{Environment.NewLine}");
                        txtChat.SelectionStart = txtChat.Text.Length;
                    });
            }
        }
        catch (Exception)
        {
            // Either the connection broke or the window was closed while a line was appended. There
            // is no window left to report that in, so the reader thread just ends.
        }
    }
}
