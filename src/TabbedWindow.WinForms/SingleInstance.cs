using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// Lets an application run once per user and session. A second start passes its arguments to the first
/// one, which comes to the front, and stops:
/// <code>
/// if (!SingleInstance.TryStart("MyApp", args, out var instance))
///     return;
/// using (instance)
///     TabbedApplication.Run(() => new MainForm(instance));   // calls instance.Attach(this)
/// </code>
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(200);

    private readonly Mutex _mutex;
    private readonly string _pipeName;
    private readonly CancellationTokenSource _stop = new();
    private readonly Lock _lock = new();
    private readonly Queue<InstanceArgumentsEventArgs> _waiting = [];
    private TitleBarForm? _form;
    private bool _ready;

    private SingleInstance(Mutex mutex, string pipeName)
    {
        _mutex = mutex;
        _pipeName = pipeName;
        // On the thread pool, also when a caller has a synchronization context.
        _ = Task.Run(() => ListenAsync(_stop.Token));
    }

    /// <summary>
    /// Raised on the thread of the attached window for every later start, after the window has come to
    /// the front.
    /// </summary>
    public event EventHandler<InstanceArgumentsEventArgs>? ArgumentsReceived;

    /// <summary>
    /// Returns true with an instance to keep until the application ends, or false when the application
    /// already runs: it then has received the arguments and this process should stop.
    /// </summary>
    /// <param name="appId">A name that is unique for the application.</param>
    /// <param name="args">The arguments of this start.</param>
    /// <param name="instance">The instance; null when the application already runs.</param>
    public static bool TryStart(string appId, string[] args, [NotNullWhen(true)] out SingleInstance? instance)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appId);
        ArgumentNullException.ThrowIfNull(args);

        instance = null;
        var name = NameOf(appId);
        if (TryCreateMutex(name) is { } mutex)
        {
            instance = new SingleInstance(mutex, name);
            return true;
        }

        Send(name, new Message(args, Environment.CurrentDirectory));
        return false;
    }

    /// <summary>
    /// Sets the window that comes to the front. Starts from before it is shown wait until then, so
    /// subscribe to <see cref="ArgumentsReceived"/> before that.
    /// </summary>
    public void Attach(TitleBarForm form)
    {
        ArgumentNullException.ThrowIfNull(form);
        if (_form != null)
            throw new InvalidOperationException("There already is a window attached.");

        _form = form;
        form.Shown += (_, _) => Flush();
        if (form is { IsHandleCreated: true, Visible: true })
            form.BeginInvoke(Flush);
    }

    public void Dispose()
    {
        if (_stop.IsCancellationRequested)
            return;
        _stop.Cancel();
        _mutex.Dispose();
    }

    private void Flush()
    {
        InstanceArgumentsEventArgs[] waiting;
        lock (_lock)
        {
            _ready = true;
            waiting = _waiting.ToArray();
            _waiting.Clear();
        }
        foreach (var arguments in waiting)
            Receive(arguments);
    }

    private void Deliver(InstanceArgumentsEventArgs arguments)
    {
        lock (_lock)
        {
            if (!_ready)
            {
                _waiting.Enqueue(arguments);
                return;
            }
        }

        try
        {
            _form!.BeginInvoke(() => Receive(arguments));
        }
        catch (InvalidOperationException)
        {
            // The window has just closed.
        }
    }

    private void Receive(InstanceArgumentsEventArgs arguments)
    {
        if (_form is not { IsDisposed: false } form)
            return;
        form.RestoreFromMinimized();
        form.Activate();
        ArgumentsReceived?.Invoke(this, arguments);
    }

    private async Task ListenAsync(CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            try
            {
                await using var pipe = new NamedPipeServerStream(_pipeName, PipeDirection.In, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(stop).ConfigureAwait(false);

                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stop);
                timeout.CancelAfter(ReadTimeout);
                var message = await JsonSerializer.DeserializeAsync<Message>(pipe, cancellationToken: timeout.Token).ConfigureAwait(false);
                if (message is { Arguments: not null, WorkingDirectory: not null })
                    Deliver(new InstanceArgumentsEventArgs(message.Arguments, message.WorkingDirectory));
            }
            catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException or OperationCanceledException)
            {
                if (stop.IsCancellationRequested)
                    return;
                await Task.Delay(RetryDelay, CancellationToken.None).ConfigureAwait(false);
            }
        }
    }

    private static void Send(string pipeName, Message message)
    {
        try
        {
            using var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.Out, PipeOptions.CurrentUserOnly);
            pipe.Connect(ConnectTimeout);
            // Windows only lets the first instance come to the front when this one, which the user just started, allows it.
            if (GetNamedPipeServerProcessId(pipe.SafePipeHandle, out var processId))
                _ = AllowSetForegroundWindow(processId);
            JsonSerializer.Serialize(pipe, message);
        }
        catch (Exception e) when (e is IOException or TimeoutException or UnauthorizedAccessException)
        {
            // The first instance is just closing, or runs with other rights. A second one is still not wanted.
            Debug.WriteLine(e);
        }
    }

    /// <summary>The mutex, or null when another process has it.</summary>
    private static Mutex? TryCreateMutex(string name)
    {
        try
        {
            // "Local" is one per session. Its existence is what counts, so nobody has to own it.
            var mutex = new Mutex(false, $@"Local\{name}", out var created);
            if (created)
                return mutex;
            mutex.Dispose();
        }
        catch (UnauthorizedAccessException)
        {
            // It exists, but belongs to a process with other rights.
        }
        return null;
    }

    /// <summary>A name for the user and session; pipe names are shared by all of them.</summary>
    private static string NameOf(string appId)
    {
        using var identity = WindowsIdentity.GetCurrent();
        using var process = Process.GetCurrentProcess();
        return $"{appId.Replace('\\', '_').Replace('/', '_')}-{identity.User?.Value}-{process.SessionId}";
    }

    private sealed record Message(string[] Arguments, string WorkingDirectory);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AllowSetForegroundWindow(uint processId);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetNamedPipeServerProcessId(SafeHandle pipe, out uint processId);
}

/// <summary>The arguments of a later start of the application.</summary>
public sealed class InstanceArgumentsEventArgs(string[] arguments, string workingDirectory) : EventArgs
{
    public string[] Arguments { get; } = arguments;

    /// <summary>The folder that start was in; relative paths in <see cref="Arguments"/> are relative to it.</summary>
    public string WorkingDirectory { get; } = workingDirectory;
}
