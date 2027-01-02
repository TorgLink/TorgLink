using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;
using ShortP2P.MessengerServer.Contracts.Dtos.Calls;

namespace TorgLink.Maui.Voice;

/// <summary>
///     Prototype UDP client for the server relay. Frames are [8-byte token][1-byte slot][Opus payload];
///     the relay strips the header and forwards the payload to the other participant.
/// </summary>
public sealed class VoiceCallMediaTransport : IAsyncDisposable
{
    private const int HeaderBytes = 9;

    private readonly UdpClient _udp = new(new IPEndPoint(IPAddress.Any, 0));
    private readonly byte[] _header = new byte[HeaderBytes];
    private readonly CancellationTokenSource _cts = new();
    private readonly ILogger? _logger;
    private IPEndPoint? _relay;
    private string _relayLabel = "";
    private Task? _receiveLoop;
    private Action<byte[]>? _onFrame;
    private long _sentFrames;
    private long _sentBytes;
    private long _receivedFrames;
    private long _receivedBytes;
    private long _sendErrors;
    private long _receiveErrors;

    public VoiceCallMediaTransport(ILogger? logger = null)
    {
        _logger = logger;
    }

    public void Start(CallRelayInfo relay, Action<byte[]> onFrame)
    {
        if (relay.Slot is < 0 or > 1)
            throw new ArgumentException("Relay slot must be 0 or 1.", nameof(relay));
        var token = Convert.FromHexString(relay.TokenHex);
        if (token.Length != 8)
            throw new ArgumentException("Relay token must be 8 bytes.", nameof(relay));
        if (!IPAddress.TryParse(relay.Host, out var host))
            throw new ArgumentException("Relay host is not an IP address.", nameof(relay));

        Buffer.BlockCopy(token, 0, _header, 0, 8);
        _header[8] = (byte)relay.Slot;
        _relay = new IPEndPoint(host, relay.Port);
        _relayLabel = $"{host}:{relay.Port}";
        _onFrame = onFrame;
        string local;
        try
        {
            local = _udp.Client.LocalEndPoint?.ToString() ?? "?";
        }
        catch
        {
            local = "?";
        }

        _logger?.LogInformation(
            "Voice media transport starting: relay={Relay} slot={Slot} local={Local}",
            _relayLabel,
            relay.Slot,
            local);
        _receiveLoop = ReceiveLoopAsync(_cts.Token);
    }

    public async Task SendFrameAsync(byte[] opusFrame, CancellationToken cancellationToken = default)
    {
        if (_relay is null || _onFrame is null || opusFrame.Length == 0)
            return;
        var datagram = new byte[HeaderBytes + opusFrame.Length];
        Buffer.BlockCopy(_header, 0, datagram, 0, HeaderBytes);
        Buffer.BlockCopy(opusFrame, 0, datagram, HeaderBytes, opusFrame.Length);
        try
        {
            await _udp.SendAsync(datagram, _relay, cancellationToken).ConfigureAwait(false);
            var frames = Interlocked.Increment(ref _sentFrames);
            var bytes = Interlocked.Add(ref _sentBytes, opusFrame.Length);
            if (frames == 1 || frames % 50 == 0)
            {
                _logger?.LogInformation(
                    "Voice media TX frames={Frames} payloadBytes={Bytes} relay={Relay}",
                    frames,
                    bytes,
                    _relayLabel);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var errors = Interlocked.Increment(ref _sendErrors);
            if (errors <= 3 || errors % 100 == 0)
            {
                _logger?.LogWarning(
                    ex,
                    "Voice media TX failed: relay={Relay} errors={Errors} frames={Frames}",
                    _relayLabel,
                    errors,
                    Interlocked.Read(ref _sentFrames));
            }

            throw;
        }
    }

    private async Task ReceiveLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var received = await _udp.ReceiveAsync(cancellationToken).ConfigureAwait(false);
                if (received.Buffer.Length > 0)
                {
                    var frames = Interlocked.Increment(ref _receivedFrames);
                    var bytes = Interlocked.Add(ref _receivedBytes, received.Buffer.Length);
                    if (frames == 1 || frames % 50 == 0)
                    {
                        _logger?.LogInformation(
                            "Voice media RX frames={Frames} bytes={Bytes} relay={Relay}",
                            frames,
                            bytes,
                            _relayLabel);
                    }

                    _onFrame?.Invoke(received.Buffer);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // A malformed/transient datagram must not stop the call.
                var errors = Interlocked.Increment(ref _receiveErrors);
                if (errors <= 3 || errors % 100 == 0)
                    _logger?.LogWarning(ex, "Voice media RX failed: relay={Relay} errors={Errors}", _relayLabel, errors);
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        _logger?.LogInformation(
            "Voice media transport stopping: relay={Relay} txFrames={TxFrames} txBytes={TxBytes} rxFrames={RxFrames} rxBytes={RxBytes} txErrors={TxErrors} rxErrors={RxErrors}",
            _relayLabel,
            Interlocked.Read(ref _sentFrames),
            Interlocked.Read(ref _sentBytes),
            Interlocked.Read(ref _receivedFrames),
            Interlocked.Read(ref _receivedBytes),
            Interlocked.Read(ref _sendErrors),
            Interlocked.Read(ref _receiveErrors));
        await _cts.CancelAsync().ConfigureAwait(false);
        if (_receiveLoop is not null)
        {
            try
            {
                await _receiveLoop.ConfigureAwait(false);
            }
            catch
            {
                // ignored on shutdown
            }
        }

        _udp.Dispose();
        _cts.Dispose();
    }
}
