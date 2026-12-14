using System.IO.Pipes;
using System.Text;
using System.Threading.Channels;

namespace NodeHost.Vm;

/// <summary>
/// QEMU Machine Protocol over the named pipe QEMU serves (-qmp pipe:NAME). On Windows QEMU blocks at startup until a
/// client connects to that pipe, so the host connects right after launch and keeps the session for the VM's lifetime.
/// It reads continuously so QEMU's events never fill the pipe and stall it; events are dropped, replies are queued.
/// </summary>
public sealed class QmpSession : IAsyncDisposable
{
    readonly NamedPipeClientStream _pipe;
    readonly StreamWriter _writer;
    readonly Channel<string> _replies = Channel.CreateUnbounded<string>();
    readonly Task _pump;

    QmpSession(NamedPipeClientStream pipe)
    {
        _pipe = pipe;
        _writer = new StreamWriter(pipe, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };
        _pump = PumpAsync();
    }

    public static async Task<QmpSession> ConnectAsync(string pipeName, TimeSpan timeout, CancellationToken ct)
    {
        var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        await pipe.ConnectAsync(timeout, ct);
        var session = new QmpSession(pipe);
        await session._replies.Reader.ReadAsync(ct); // greeting
        await session.ExecuteAsync("qmp_capabilities", ct);
        return session;
    }

    /// <summary>Presses the guest's ACPI power button.</summary>
    public Task PowerDownAsync(CancellationToken ct) => ExecuteAsync("system_powerdown", ct);

    async Task ExecuteAsync(string command, CancellationToken ct)
    {
        await _writer.WriteLineAsync($$"""{"execute":"{{command}}"}""".AsMemory(), ct);
        await _replies.Reader.ReadAsync(ct);
    }

    async Task PumpAsync()
    {
        using var reader = new StreamReader(_pipe, Encoding.UTF8, leaveOpen: true);
        try
        {
            while (await reader.ReadLineAsync() is { } line)
                if (!line.Contains("\"event\"")) _replies.Writer.TryWrite(line);
        }
        catch (IOException) { } // QEMU exited or the pipe was closed
        catch (ObjectDisposedException) { }
        _replies.Writer.TryComplete();
    }

    public async ValueTask DisposeAsync()
    {
        await _writer.DisposeAsync();
        await _pipe.DisposeAsync();
        await _pump;
    }
}
