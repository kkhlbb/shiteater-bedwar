using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;

namespace BedwarsGame;

public sealed class NetworkEnvelope
{
    public string Type = string.Empty;
    public int ClientId = -1;
    public HelloMessage? Hello;
    public WelcomeMessage? Welcome;
    public RejectMessage? Reject;
    public PingMessage? Ping;
    public PongMessage? Pong;
    public LobbyStateMessage? LobbyState;
    public LobbyChoiceMessage? LobbyChoice;
    public StartMatchMessage? StartMatch;
    public InputMessage? Input;
    public PlayerCommandMessage? Command;
    public SnapshotMessage? Snapshot;
    public WorldEventsMessage? WorldEvents;
}

public sealed class HelloMessage
{
    public string Name = "玩家";
    public MapStyle MapStyle;
    public PlayerModelKind Model = PlayerModelKind.Vanguard;
    public int ProtocolVersion = LanNetworkSession.CurrentProtocolVersion;
}

public sealed class WelcomeMessage
{
    public int PlayerId;
    public TeamColor Team;
    public MapStyle MapStyle;
    public GameDifficulty Difficulty;
    public bool IsLobby;
    public int ProtocolVersion = LanNetworkSession.CurrentProtocolVersion;
}

public sealed class RejectMessage
{
    public string Reason = string.Empty;
    public int ExpectedProtocolVersion;
}

public sealed class PingMessage
{
    public long TimestampMs;
}

public sealed class PongMessage
{
    public long TimestampMs;
}

public sealed class LobbyPlayerMessage
{
    public int PlayerId;
    public string Name = string.Empty;
    public TeamColor Team;
    public PlayerModelKind Model = PlayerModelKind.Vanguard;
    public bool IsHost;
}

public sealed class LobbyStateMessage
{
    public MapStyle MapStyle;
    public LobbyPlayerMessage[] Players = Array.Empty<LobbyPlayerMessage>();
    public bool MatchStarted;
}

public sealed class LobbyChoiceMessage
{
    public TeamColor Team;
    public PlayerModelKind Model = PlayerModelKind.Vanguard;
}

public sealed class StartMatchMessage
{
    public MapStyle MapStyle;
    public TeamColor Team;
    public PlayerModelKind Model = PlayerModelKind.Vanguard;
    public GameDifficulty Difficulty;
    public bool HasSpawn;
    public float SpawnX;
    public float SpawnY;
}

public sealed class InputMessage
{
    public float MoveX;
    public float MoveY;
    public float AimX;
    public float AimY;
    public bool Attack;
    public bool PlaceHeld;
    public bool Deploy;
    public bool ToggleDisguise;
    public int SelectedItem;

    public static InputMessage From(GameInput input)
    {
        return new InputMessage
        {
            MoveX = input.Move.X,
            MoveY = input.Move.Y,
            AimX = input.AimDirection.X,
            AimY = input.AimDirection.Y,
            Attack = input.AttackPressed,
            PlaceHeld = input.PlaceBlockHeld,
            Deploy = input.DeployPressed,
            ToggleDisguise = input.ToggleDisguisePressed,
            SelectedItem = input.SelectedItem
        };
    }

    public GameInput ToGameInput()
    {
        float moveX = float.IsFinite(MoveX) ? MoveX : 0f;
        float moveY = float.IsFinite(MoveY) ? MoveY : 0f;
        Vector2 move = new(moveX, moveY);
        float moveLenSq = move.LengthSquared();
        if (!float.IsFinite(moveLenSq))
        {
            move = Vector2.Zero;
        }
        else if (moveLenSq > 1f)
        {
            move /= MathF.Sqrt(moveLenSq);
        }

        float aimX = float.IsFinite(AimX) ? AimX : 0f;
        float aimY = float.IsFinite(AimY) ? AimY : 0f;

        return new GameInput
        {
            Move = move,
            AimDirection = new Vector2(aimX, aimY),
            AttackPressed = Attack,
            PlaceBlockHeld = PlaceHeld,
            DeployPressed = Deploy,
            ToggleDisguisePressed = ToggleDisguise,
            SelectedItem = SelectedItem
        };
    }
}

public sealed class PlayerCommandMessage
{
    public string Command = string.Empty;
    public int Value;
    public int TargetId;
}

public sealed class PlayerStateMessage
{
    public int NetworkId;
    public string Name = string.Empty;
    public TeamColor Team;
    public PlayerModelKind Model = PlayerModelKind.Vanguard;
    public float X;
    public float Y;
    public float FacingX;
    public float FacingY;
    public float Health;
    public float MaxHealth;
    public float HitFlashTimer;
    public float SwingTime;
    public bool Alive;
    public bool IsFalling;
    public float FallTimer;
    public bool CanRespawn;
    public bool IsBot;
    public float RespawnTimer;
    public int Blocks;
    public int GoldenApples;
    public bool HasScissors;
    public bool HasBow;
    public int Arrows;
    public int Tnt;
    public int Fireballs;
    public int Iron;
    public int Gold;
    public int Diamond;
    public int BeaconKits;
    public int SpyDetectorUses;
    public int DisguiseTeam;
    public bool CannotHide;
    public bool SpyExposed;
    public int SwordLevel;
    public int ArmorLevel;
    public float SpeedBoostTimer;
    public float TeleportCooldown;
    public int KillCount;
    public int DeathCount;
}

public sealed class PlacedBlockMessage
{
    public int X;
    public int Y;
    public int Width;
    public int Height;
    public TeamColor Team;
    public uint PackedColor;
    public float BurnTimer;
}

public sealed class ProjectileStateMessage
{
    public float X;
    public float Y;
    public float VelocityX;
    public float VelocityY;
    public TeamColor Team;
    public int OwnerNetworkId;
    public ProjectileKind Kind;
    public float Life;
    public float Fuse;
}

public sealed class ResourceDropStateMessage
{
    public float X;
    public float Y;
    public ResourceKind Kind;
    public int Amount;
    public float Life;
}

public sealed class ParticleStateMessage
{
    public float X;
    public float Y;
    public float VelocityX;
    public float VelocityY;
    public uint PackedColor;
    public float Age;
    public float Duration;
    public float Size;
}

public sealed class FloatingTextStateMessage
{
    public float X;
    public float Y;
    public string Text = string.Empty;
    public uint PackedColor;
    public float Age;
    public float Duration;
}

public sealed class KillFeedStateMessage
{
    public string KillerName = string.Empty;
    public string TargetName = string.Empty;
    public uint KillerColor;
    public uint TargetColor;
    public float Age;
    public float Duration;
}

public sealed class BedStateMessage
{
    public TeamColor Team;
    public bool Alive;
    public float Health;
}

public sealed class BeaconStateMessage
{
    public int Id;
    public float X;
    public float Y;
    public TeamColor Team;
    public bool Active;
    public float DeployTimer;
    public bool Disrupted;
    public int DisruptedBy;
    public float DisruptTimer;
}

public sealed class TeamStorageMessage
{
    public TeamColor Team;
    public int Iron;
    public int Gold;
    public int Diamond;
}

public sealed class SnapshotMessage
{
    public float Time;
    public bool FinalBattleStarted;
    public MapEventKind MapEventKind;
    public MapEventPhase MapEventPhase;
    public float MapEventTimer;
    public float MapEventDuration;
    public float MapEventDirectionX;
    public float MapEventDirectionY;
    public string Announcement = string.Empty;
    public int BlockRevision;
    public bool BlocksIncluded;
    public PlayerStateMessage[] Players = Array.Empty<PlayerStateMessage>();
    public PlacedBlockMessage[] Blocks = Array.Empty<PlacedBlockMessage>();
    public ProjectileStateMessage[] Projectiles = Array.Empty<ProjectileStateMessage>();
    public ResourceDropStateMessage[] ResourceDrops = Array.Empty<ResourceDropStateMessage>();
    public ParticleStateMessage[] Particles = Array.Empty<ParticleStateMessage>();
    public FloatingTextStateMessage[] FloatingTexts = Array.Empty<FloatingTextStateMessage>();
    public KillFeedStateMessage[] KillFeed = Array.Empty<KillFeedStateMessage>();
    public BedStateMessage[] Beds = Array.Empty<BedStateMessage>();
    public BeaconStateMessage[] Beacons = Array.Empty<BeaconStateMessage>();
    public TeamStorageMessage[] TeamStorage = Array.Empty<TeamStorageMessage>();
}

public sealed class BlockPosMessage
{
    public int X;
    public int Y;
}

public sealed class WorldEventsMessage
{
    public int BlockRevision;
    public bool FullBlockSync;
    public PlacedBlockMessage[] AddedBlocks = Array.Empty<PlacedBlockMessage>();
    public BlockPosMessage[] RemovedBlocks = Array.Empty<BlockPosMessage>();
    public ParticleStateMessage[] Particles = Array.Empty<ParticleStateMessage>();
    public FloatingTextStateMessage[] FloatingTexts = Array.Empty<FloatingTextStateMessage>();
}

public sealed class LanNetworkSession : IDisposable
{
    public const int CurrentProtocolVersion = 1;
    public const int MaxConnections = 16;
    public const int DefaultHeartbeatIntervalMs = 2500;
    public const int DefaultHeartbeatTimeoutMs = 10000;

    private const int DefaultPort = 25565;
    private readonly ConcurrentQueue<NetworkEnvelope> _incoming = new();
    private readonly ConcurrentDictionary<int, Peer> _peers = new();
    private readonly CancellationTokenSource _cts = new();
    private TcpListener? _listener;
    private TcpClient? _client;
    private int _nextClientId = 1;
    private int _stopped;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        IncludeFields = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public bool IsHost { get; private set; }
    public bool IsClient { get; private set; }
    public bool IsConnected { get; private set; }
    public int LocalPlayerId { get; private set; } = -1;
    public int Port { get; private set; } = DefaultPort;
    public int HeartbeatIntervalMs { get; set; } = DefaultHeartbeatIntervalMs;
    public int HeartbeatTimeoutMs { get; set; } = DefaultHeartbeatTimeoutMs;

    public LanNetworkSession(int heartbeatIntervalMs = DefaultHeartbeatIntervalMs, int heartbeatTimeoutMs = DefaultHeartbeatTimeoutMs)
    {
        HeartbeatIntervalMs = heartbeatIntervalMs;
        HeartbeatTimeoutMs = heartbeatTimeoutMs;
    }

    private static bool IsDroppable(NetworkEnvelope envelope)
    {
        return envelope.Type == "snapshot" || envelope.Type == "input";
    }

    public void StartHost(int port = DefaultPort)
    {
        if (Volatile.Read(ref _stopped) != 0)
        {
            return;
        }

        IsHost = true;
        IsConnected = true;
        LocalPlayerId = 0;
        Port = port;
        _listener = new TcpListener(IPAddress.Any, port);
        _listener.Start();
        CancellationToken ct = _cts.Token;
        _ = Task.Run(() => AcceptLoopAsync(ct));
    }

    public void StartClient(
        string address,
        string playerName,
        MapStyle mapStyle,
        int port = DefaultPort,
        PlayerModelKind playerModel = PlayerModelKind.Vanguard)
    {
        if (Volatile.Read(ref _stopped) != 0)
        {
            return;
        }

        IsClient = true;
        Port = port;
        CancellationToken ct = _cts.Token;
        _ = Task.Run(() => ConnectClientAsync(address, playerName, mapStyle, port, playerModel, ct));
    }

    public bool TryDequeue(out NetworkEnvelope envelope)
    {
        return _incoming.TryDequeue(out envelope!);
    }

    public void SendTo(int clientId, NetworkEnvelope envelope)
    {
        if (_peers.TryGetValue(clientId, out Peer? peer))
        {
            peer.Send(envelope);
        }
    }

    public void Broadcast(NetworkEnvelope envelope)
    {
        if (_peers.IsEmpty)
        {
            return;
        }

        string json = JsonSerializer.Serialize(envelope, JsonOptions);
        bool isDroppable = IsDroppable(envelope);
        foreach (KeyValuePair<int, Peer> pair in _peers)
        {
            pair.Value.SendSerialized(json, isDroppable);
        }
    }

    public void SendToHost(NetworkEnvelope envelope)
    {
        if (IsClient && _client?.Connected == true && _peers.TryGetValue(-1, out Peer? peer))
        {
            peer.Send(envelope);
        }
    }

    public void RejectAndDisconnect(int clientId, string reason)
    {
        if (_peers.TryRemove(clientId, out Peer? peer))
        {
            peer.SendFinalAndClose(new NetworkEnvelope
            {
                Type = "reject",
                Reject = new RejectMessage
                {
                    Reason = reason,
                    ExpectedProtocolVersion = CurrentProtocolVersion
                }
            });
        }
    }

    public void Stop()
    {
        if (Interlocked.Exchange(ref _stopped, 1) != 0)
        {
            return;
        }

        try { _cts.Cancel(); } catch (ObjectDisposedException) { }
        try { _listener?.Stop(); } catch (SocketException) { } catch (ObjectDisposedException) { }
        try { _client?.Close(); } catch (SocketException) { } catch (ObjectDisposedException) { }
        foreach (KeyValuePair<int, Peer> pair in _peers)
        {
            pair.Value.Close();
        }
        _peers.Clear();
        while (_incoming.TryDequeue(out _)) { }
        IsConnected = false;
        try { _cts.Dispose(); } catch (ObjectDisposedException) { }
    }

    public void Dispose()
    {
        Stop();
    }

    private static async Task SendRejectAndCloseClientAsync(TcpClient client, string reason, int expectedProtocolVersion, CancellationToken ct)
    {
        try
        {
            string json = JsonSerializer.Serialize(new NetworkEnvelope
            {
                Type = "reject",
                Reject = new RejectMessage
                {
                    Reason = reason,
                    ExpectedProtocolVersion = expectedProtocolVersion
                }
            }, JsonOptions);

            byte[] payload = Encoding.UTF8.GetBytes(json + "\n");
            NetworkStream stream = client.GetStream();
            using var sendCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            sendCts.CancelAfter(1000);
            await stream.WriteAsync(payload.AsMemory(), sendCts.Token);
            await stream.FlushAsync(sendCts.Token);
        }
        catch (OperationCanceledException) { }
        catch (ObjectDisposedException) { }
        catch (IOException) { }
        catch (SocketException) { }
        finally
        {
            try { client.Close(); } catch (SocketException) { } catch (ObjectDisposedException) { }
        }
    }

    private async Task AcceptLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && _listener != null)
        {
            try
            {
                TcpClient client = await _listener.AcceptTcpClientAsync(ct);
                client.NoDelay = true;
                if (_peers.Count >= MaxConnections)
                {
                    _ = Task.Run(() => SendRejectAndCloseClientAsync(client, "房间已满（最多 16 人）", CurrentProtocolVersion, ct));
                    continue;
                }

                int clientId = Interlocked.Increment(ref _nextClientId);
                var peer = new Peer(clientId, client);
                _peers[clientId] = peer;
                _ = Task.Run(() => ReadLoopAsync(peer, ct));
                _ = Task.Run(() => HeartbeatLoopAsync(peer, ct));
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (SocketException ex)
            {
                if (ct.IsCancellationRequested)
                {
                    break;
                }
                Debug.WriteLine($"[LanNetwork] Accept socket error: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                if (ct.IsCancellationRequested)
                {
                    break;
                }
                Debug.WriteLine($"[LanNetwork] Accept invalid operation: {ex.Message}");
            }
            catch (Exception ex)
            {
                if (ct.IsCancellationRequested)
                {
                    break;
                }
                Debug.WriteLine($"[LanNetwork] Unexpected accept error: {ex}");
            }
        }
    }

    private async Task ConnectClientAsync(
        string address,
        string playerName,
        MapStyle mapStyle,
        int port,
        PlayerModelKind playerModel,
        CancellationToken ct)
    {
        try
        {
            IPAddress[] addresses = await Dns.GetHostAddressesAsync(address, ct);
            IPAddress? target = addresses.FirstOrDefault();
            if (target == null)
            {
                return;
            }

            _client = new TcpClient { NoDelay = true };
            await _client.ConnectAsync(target, port, ct);
            _client.NoDelay = true;
            var peer = new Peer(-1, _client);
            _peers[-1] = peer;
            IsConnected = true;
            peer.Send(new NetworkEnvelope
            {
                Type = "hello",
                Hello = new HelloMessage
                {
                    Name = playerName,
                    MapStyle = mapStyle,
                    Model = playerModel,
                    ProtocolVersion = CurrentProtocolVersion
                }
            });
            _ = Task.Run(() => HeartbeatLoopAsync(peer, ct));
            await ReadLoopAsync(peer, ct);
        }
        catch (OperationCanceledException)
        {
            IsConnected = false;
        }
        catch (ObjectDisposedException)
        {
            IsConnected = false;
        }
        catch (SocketException ex)
        {
            IsConnected = false;
            Debug.WriteLine($"[LanNetwork] Client connect socket error: {ex.Message}");
        }
        catch (IOException ex)
        {
            IsConnected = false;
            Debug.WriteLine($"[LanNetwork] Client connect I/O error: {ex.Message}");
        }
        catch (Exception ex)
        {
            IsConnected = false;
            Debug.WriteLine($"[LanNetwork] Unexpected client connect error: {ex}");
        }
    }

    private async Task HeartbeatLoopAsync(Peer peer, CancellationToken sessionCt)
    {
        if (peer.IsClosed || sessionCt.IsCancellationRequested)
        {
            return;
        }

        try
        {
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(sessionCt, peer.ClosedToken);
            CancellationToken ct = linkedCts.Token;

            while (!ct.IsCancellationRequested && !peer.IsClosed)
            {
                int timeoutMs = Math.Max(100, HeartbeatTimeoutMs);
                int intervalMs = Math.Max(50, Math.Min(HeartbeatIntervalMs, Math.Max(50, timeoutMs / 2)));

                await Task.Delay(intervalMs, ct);

                if (ct.IsCancellationRequested || peer.IsClosed)
                {
                    break;
                }

                long elapsedTicks = DateTime.UtcNow.Ticks - peer.LastReceiveUtcTicks;
                if (elapsedTicks >= TimeSpan.FromMilliseconds(timeoutMs).Ticks)
                {
                    Debug.WriteLine($"[LanNetwork] Peer {peer.Id} timed out after {timeoutMs}ms without receiving data.");
                    peer.Close();
                    break;
                }

                peer.Send(new NetworkEnvelope
                {
                    Type = "ping",
                    Ping = new PingMessage
                    {
                        TimestampMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                    }
                });
            }
        }
        catch (OperationCanceledException)
        {
            // Session stopped or peer closed.
        }
        catch (ObjectDisposedException)
        {
            // Session stopped or peer closed concurrently.
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[LanNetwork] Peer {peer.Id} unexpected heartbeat error: {ex}");
        }
    }

    private async Task ReadLoopAsync(Peer peer, CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                string? line = await peer.ReadLineAsync(ct);
                if (line == null)
                {
                    break;
                }

                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                peer.MarkReceived();

                NetworkEnvelope? envelope = JsonSerializer.Deserialize<NetworkEnvelope>(line, JsonOptions);
                if (envelope == null)
                {
                    continue;
                }

                if (envelope.Type == "ping")
                {
                    peer.Send(new NetworkEnvelope
                    {
                        Type = "pong",
                        Pong = new PongMessage
                        {
                            TimestampMs = envelope.Ping?.TimestampMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                        }
                    });
                    continue;
                }

                if (envelope.Type == "pong")
                {
                    peer.MarkReceived();
                    continue;
                }

                envelope.ClientId = peer.Id;
                _incoming.Enqueue(envelope);
            }
        }
        catch (OperationCanceledException)
        {
            // Session stopped.
        }
        catch (ObjectDisposedException)
        {
            // Connection closed.
        }
        catch (InvalidDataException ex)
        {
            Debug.WriteLine($"[LanNetwork] Peer {peer.Id} disconnected due to oversized/invalid line: {ex.Message}");
        }
        catch (JsonException ex)
        {
            Debug.WriteLine($"[LanNetwork] Peer {peer.Id} sent malformed JSON: {ex.Message}");
        }
        catch (IOException ex)
        {
            if (!ct.IsCancellationRequested)
            {
                Debug.WriteLine($"[LanNetwork] Peer {peer.Id} read I/O error: {ex.Message}");
            }
        }
        catch (SocketException ex)
        {
            if (!ct.IsCancellationRequested)
            {
                Debug.WriteLine($"[LanNetwork] Peer {peer.Id} read socket error: {ex.Message}");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[LanNetwork] Peer {peer.Id} unexpected read error: {ex}");
        }
        finally
        {
            _peers.TryRemove(peer.Id, out _);
            if (peer.Id <= 0)
            {
                IsConnected = false;
            }
            if (Volatile.Read(ref _stopped) == 0)
            {
                _incoming.Enqueue(new NetworkEnvelope { Type = "disconnect", ClientId = peer.Id });
            }
            peer.Close();
        }
    }

    private sealed class Peer
    {
        private const int MaxSendQueueSize = 256;
        private const int MaxLineBytes = 256 * 1024;
        private const int ReadBufferSize = 8192;

        private readonly struct QueuedMessage
        {
            public readonly string Json;
            public readonly bool IsDroppable;
            public readonly bool CloseAfterSend;

            public QueuedMessage(string json, bool isDroppable, bool closeAfterSend = false)
            {
                Json = json;
                IsDroppable = isDroppable;
                CloseAfterSend = closeAfterSend;
            }
        }

        private readonly TcpClient _client;
        private readonly NetworkStream _stream;
        private readonly byte[] _readBuffer = new byte[ReadBufferSize];
        private int _readOffset;
        private int _readCount;
        private readonly MemoryStream _lineBuffer = new();
        private readonly object _queueLock = new();
        private readonly LinkedList<QueuedMessage> _sendQueue = new();
        private bool _signaled;
        private readonly SemaphoreSlim _sendSignal = new(0);
        private readonly CancellationTokenSource _writerCts = new();
        private readonly CancellationToken _closedToken;
        private long _lastReceiveUtcTicks = DateTime.UtcNow.Ticks;
        private int _draining;
        private int _closed;

        public int Id { get; }
        public long LastReceiveUtcTicks => Interlocked.Read(ref _lastReceiveUtcTicks);
        public bool IsClosed => Volatile.Read(ref _closed) != 0;
        public CancellationToken ClosedToken => _closedToken;
        private StreamWriter Writer { get; }

        public Peer(int id, TcpClient client)
        {
            Id = id;
            _client = client;
            _stream = client.GetStream();
            _closedToken = _writerCts.Token;
            Writer = new StreamWriter(_stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false))
            {
                AutoFlush = true,
                NewLine = "\n"
            };
            _ = Task.Run(WriteLoopAsync);
        }

        public void MarkReceived()
        {
            Interlocked.Exchange(ref _lastReceiveUtcTicks, DateTime.UtcNow.Ticks);
        }

        public async Task<string?> ReadLineAsync(CancellationToken cancellationToken)
        {
            _lineBuffer.SetLength(0);

            while (true)
            {
                if (_readCount > 0)
                {
                    int newlineIndex = Array.IndexOf(_readBuffer, (byte)'\n', _readOffset, _readCount);
                    if (newlineIndex >= 0)
                    {
                        int chunkLength = newlineIndex - _readOffset;
                        if (_lineBuffer.Length + chunkLength > MaxLineBytes)
                        {
                            throw new InvalidDataException($"Incoming message exceeded {MaxLineBytes} bytes.");
                        }

                        string line;
                        if (_lineBuffer.Length == 0)
                        {
                            int effectiveLength = chunkLength;
                            if (effectiveLength > 0 && _readBuffer[_readOffset + effectiveLength - 1] == (byte)'\r')
                            {
                                effectiveLength--;
                            }
                            line = Encoding.UTF8.GetString(_readBuffer, _readOffset, effectiveLength);
                        }
                        else
                        {
                            if (chunkLength > 0)
                            {
                                _lineBuffer.Write(_readBuffer, _readOffset, chunkLength);
                            }
                            byte[] raw = _lineBuffer.GetBuffer();
                            int effectiveLength = (int)_lineBuffer.Length;
                            if (effectiveLength > 0 && raw[effectiveLength - 1] == (byte)'\r')
                            {
                                effectiveLength--;
                            }
                            line = Encoding.UTF8.GetString(raw, 0, effectiveLength);
                        }

                        int consumed = chunkLength + 1;
                        _readOffset += consumed;
                        _readCount -= consumed;
                        return line;
                    }

                    if (_lineBuffer.Length + _readCount > MaxLineBytes)
                    {
                        throw new InvalidDataException($"Incoming message exceeded {MaxLineBytes} bytes.");
                    }

                    _lineBuffer.Write(_readBuffer, _readOffset, _readCount);
                    _readOffset = 0;
                    _readCount = 0;
                }

                int bytesRead = await _stream.ReadAsync(_readBuffer.AsMemory(), cancellationToken);
                if (bytesRead == 0)
                {
                    if (_lineBuffer.Length == 0)
                    {
                        return null;
                    }

                    byte[] raw = _lineBuffer.GetBuffer();
                    int effectiveLength = (int)_lineBuffer.Length;
                    if (effectiveLength > 0 && raw[effectiveLength - 1] == (byte)'\r')
                    {
                        effectiveLength--;
                    }
                    return Encoding.UTF8.GetString(raw, 0, effectiveLength);
                }

                _readOffset = 0;
                _readCount = bytesRead;
            }
        }

        public void Send(NetworkEnvelope envelope)
        {
            if (Volatile.Read(ref _closed) != 0 || Volatile.Read(ref _draining) != 0)
            {
                return;
            }

            string json = JsonSerializer.Serialize(envelope, JsonOptions);
            SendSerialized(json, IsDroppable(envelope));
        }

        public void SendSerialized(string json, bool isDroppable)
        {
            if (Volatile.Read(ref _closed) != 0 || Volatile.Read(ref _draining) != 0)
            {
                return;
            }

            bool shouldRelease = false;
            lock (_queueLock)
            {
                if (Volatile.Read(ref _closed) != 0 || Volatile.Read(ref _draining) != 0)
                {
                    return;
                }

                if (_sendQueue.Count >= MaxSendQueueSize)
                {
                    LinkedListNode<QueuedMessage>? node = _sendQueue.First;
                    LinkedListNode<QueuedMessage>? toDrop = null;
                    while (node != null)
                    {
                        if (node.Value.IsDroppable)
                        {
                            toDrop = node;
                            break;
                        }
                        node = node.Next;
                    }

                    if (toDrop != null)
                    {
                        _sendQueue.Remove(toDrop);
                    }
                    else if (isDroppable)
                    {
                        return;
                    }
                    else
                    {
                        _sendQueue.RemoveFirst();
                    }
                }

                _sendQueue.AddLast(new QueuedMessage(json, isDroppable));
                if (!_signaled)
                {
                    _signaled = true;
                    shouldRelease = true;
                }
            }

            if (shouldRelease)
            {
                ReleaseSendSignal();
            }
        }

        public void SendFinalAndClose(NetworkEnvelope envelope)
        {
            if (Volatile.Read(ref _closed) != 0 || Interlocked.Exchange(ref _draining, 1) != 0)
            {
                return;
            }

            string json = JsonSerializer.Serialize(envelope, JsonOptions);
            bool shouldRelease = false;
            lock (_queueLock)
            {
                if (Volatile.Read(ref _closed) != 0)
                {
                    return;
                }

                _sendQueue.Clear();
                _sendQueue.AddLast(new QueuedMessage(json, isDroppable: false, closeAfterSend: true));
                if (!_signaled)
                {
                    _signaled = true;
                    shouldRelease = true;
                }
            }

            if (shouldRelease)
            {
                ReleaseSendSignal();
            }

            _ = Task.Delay(1500).ContinueWith(_ => Close(), TaskScheduler.Default);
        }

        private void ReleaseSendSignal()
        {
            try
            {
                _sendSignal.Release();
            }
            catch (ObjectDisposedException)
            {
                // Peer was closed concurrently.
            }
            catch (SemaphoreFullException ex)
            {
                Debug.WriteLine($"[LanNetwork] Peer {Id} send signal overflow: {ex.Message}");
            }
        }

        private async Task WriteLoopAsync()
        {
            try
            {
                CancellationToken ct = _closedToken;
                while (!ct.IsCancellationRequested)
                {
                    await _sendSignal.WaitAsync(ct);
                    while (!ct.IsCancellationRequested)
                    {
                        QueuedMessage message;
                        lock (_queueLock)
                        {
                            if (_sendQueue.First == null)
                            {
                                _signaled = false;
                                break;
                            }

                            message = _sendQueue.First.Value;
                            _sendQueue.RemoveFirst();
                        }

                        await Writer.WriteLineAsync(message.Json.AsMemory(), ct);
                        if (message.CloseAfterSend)
                        {
                            Close();
                            return;
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Peer closed.
            }
            catch (ObjectDisposedException)
            {
                // Peer closed.
            }
            catch (IOException ex)
            {
                if (Volatile.Read(ref _closed) == 0)
                {
                    Debug.WriteLine($"[LanNetwork] Peer {Id} write I/O error: {ex.Message}");
                }
            }
            catch (SocketException ex)
            {
                if (Volatile.Read(ref _closed) == 0)
                {
                    Debug.WriteLine($"[LanNetwork] Peer {Id} write socket error: {ex.Message}");
                }
            }
            catch (JsonException ex)
            {
                Debug.WriteLine($"[LanNetwork] Peer {Id} JSON serialization error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[LanNetwork] Peer {Id} unexpected write error: {ex}");
            }
        }

        public void Close()
        {
            if (Interlocked.Exchange(ref _closed, 1) != 0)
            {
                return;
            }

            lock (_queueLock)
            {
                _sendQueue.Clear();
            }

            try { _writerCts.Cancel(); } catch (ObjectDisposedException) { }
            try { _client.Close(); } catch (SocketException) { } catch (ObjectDisposedException) { }
            try { _sendSignal.Dispose(); } catch (ObjectDisposedException) { }
            try { _writerCts.Dispose(); } catch (ObjectDisposedException) { }
        }
    }
}
