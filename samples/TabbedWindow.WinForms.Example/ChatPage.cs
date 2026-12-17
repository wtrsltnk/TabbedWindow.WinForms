using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TabbedWindow.WinForms.Example;

/// <summary>A chat: a <see cref="MarkdownView"/> with a <see cref="ChatInputControl"/> below it, and answers that are made up here.</summary>
internal sealed class ChatPage : TabPage, IIconTab
{
    private readonly StringBuilder _chat = new("# Chat\n\nSend a message: **Enter** sends it, **Shift+Enter** starts a new line.\n");
    private readonly MarkdownView _view = new() { Dock = DockStyle.Fill };
    private readonly ChatInputControl _input = new()
    {
        Dock = DockStyle.Bottom,
        Padding = new Padding(24, 12, 24, 24),   // the space around the card
        AllowImages = true,
    };
    private CancellationTokenSource? _answer;

    public ChatPage()
        : base("Chat")
    {
        _view.Markdown = _chat.ToString();
        _input.MessageSubmitted += async (_, e) => await AnswerAsync(e);
        _input.StopRequested += (_, _) => _answer?.Cancel();

        Controls.Add(_view);
        Controls.Add(_input);
    }

    public string IconGlyph => "";   // message

    private async Task AnswerAsync(ChatInputEventArgs message)
    {
        Append($"\n---\n\n**You:** {message.Text}\n");
        if (message.Images.Count > 0)
            Append($"\n*With {string.Join(", ", message.Images.Select(Path.GetFileName))}*\n");

        using var answer = new CancellationTokenSource();
        _answer = answer;
        _input.Generating = true;
        try
        {
            Append("\n**Example:** ");
            foreach (var word in $"You sent {message.Text.Length} characters. This answer arrives word by word, so there is time to click the stop button.".Split(' '))
            {
                await Task.Delay(150, answer.Token);
                Append(word + " ");
            }
            Append("\n");
        }
        catch (OperationCanceledException)
        {
            if (IsDisposed)
                return;   // closed while answering
            Append("*(stopped)*\n");
        }
        finally
        {
            _answer = null;
        }
        _input.Generating = false;
    }

    private void Append(string text)
    {
        _chat.Append(text);
        _view.Markdown = _chat.ToString();
        _view.ScrollToEnd();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _answer?.Cancel();
    }
}
