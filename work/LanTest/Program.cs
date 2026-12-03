using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using BedwarsGame;
using Microsoft.Xna.Framework;

namespace LanTest;

internal static class Program
{
    private static readonly JsonSerializerOptions ProtocolJsonOptions = new()
    {
        IncludeFields = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private static readonly List<string> PassedTests = new();
    private static readonly List<(string Name, string Error)> FailedTests = new();

    private static async Task<int> Main()
    {
        RunTest("InputMessageSanitizationAndClamping", TestInputMessageSanitizationAndClamping);
        await RunTestAsync("LanHandshakeAndSnapshotProtocol", TestLanHandshakeAndSnapshotProtocolAsync);
        await RunTestAsync("ClientReceivesDisconnectWhenHostStops", TestClientReceivesDisconnectWhenHostStopsAsync);
        await RunTestAsync("ProtocolVersionMismatchRejectsClient", TestProtocolVersionMismatchRejectsClientAsync);
        await RunTestAsync("HeartbeatTimeoutDisconnectsSilentPeer", TestHeartbeatTimeoutDisconnectsSilentPeerAsync);
        RunTest("MatchServerNameSanitizationAndCommandRateLimit", TestMatchServerNameSanitizationAndCommandRateLimit);
        await RunTestAsync("WorldEventsDiscreteSync", TestWorldEventsDiscreteSyncAsync);

        Console.WriteLine();
        Console.WriteLine($"SUMMARY: {PassedTests.Count} passed, {FailedTests.Count} failed.");
        if (FailedTests.Count > 0)
        {
            foreach ((string name, string error) in FailedTests)
            {
                Console.WriteLine($"  FAIL {name}: {error}");
            }
            return 1;
        }

        Console.WriteLine("LAN_PROTOCOL_OK");
        return 0;
    }

    private static void RunTest(string name, Action test)
    {
        try
        {
            test();
            PassedTests.Add(name);
            Console.WriteLine($"[PASS] {name}");
        }
        catch (Exception ex)
        {
            FailedTests.Add((name, ex.Message));
            Console.WriteLine($"[FAIL] {name}: {ex.Message}");
        }
    }

    private static async Task RunTestAsync(string name, Func<Task> test)
    {
        try
        {
            await test();
            PassedTests.Add(name);
            Console.WriteLine($"[PASS] {name}");
        }
        catch (Exception ex)
        {
            FailedTests.Add((name, ex.Message));
            Console.WriteLine($"[FAIL] {name}: {ex.Message}");
        }
    }

    private static void TestInputMessageSanitizationAndClamping()
    {
        // NaN and Infinity in Move / Aim should be sanitized to 0
        InputMessage nonFinite = new()
        {
            MoveX = float.NaN,
            MoveY = float.PositiveInfinity,
            AimX = float.NegativeInfinity,
            AimY = float.NaN,
            Attack = true,
            PlaceHeld = true,
            Deploy = true,
            ToggleDisguise = true,
            SelectedItem = 3
        };
        GameInput sanitized = nonFinite.ToGameInput();
        if (sanitized.Move != Vector2.Zero ||
            sanitized.AimDirection != Vector2.Zero ||
            !sanitized.AttackPressed ||
            !sanitized.PlaceBlockHeld ||
            !sanitized.DeployPressed ||
            !sanitized.ToggleDisguisePressed ||
            sanitized.SelectedItem != 3)
        {
            throw new InvalidOperationException(
                $"Non-finite InputMessage was not sanitized properly: move={sanitized.Move}, aim={sanitized.AimDirection}");
        }

        // Mixed finite + non-finite components preserve valid component
        InputMessage mixed = new()
        {
            MoveX = float.NaN,
            MoveY = 0.5f,
            AimX = -0.8f,
            AimY = float.PositiveInfinity
        };
        GameInput mixedInput = mixed.ToGameInput();
        if (Math.Abs(mixedInput.Move.X) > 0.0001f ||
            Math.Abs(mixedInput.Move.Y - 0.5f) > 0.0001f ||
            Math.Abs(mixedInput.AimDirection.X + 0.8f) > 0.0001f ||
            Math.Abs(mixedInput.AimDirection.Y) > 0.0001f)
        {
            throw new InvalidOperationException(
                $"Mixed finite/non-finite InputMessage sanitized incorrectly: move={mixedInput.Move}, aim={mixedInput.AimDirection}");
        }

        // Oversized movement vector is normalized to unit length
        InputMessage oversized = new()
        {
            MoveX = 3f,
            MoveY = 4f
        };
        GameInput clamped = oversized.ToGameInput();
        if (Math.Abs(clamped.Move.X - 0.6f) > 0.0001f ||
            Math.Abs(clamped.Move.Y - 0.8f) > 0.0001f ||
            clamped.Move.Length() > 1.0001f)
        {
            throw new InvalidOperationException(
                $"Oversized Move vector was not clamped to unit length: move={clamped.Move}");
        }

        // Huge finite components whose LengthSquared overflows to Infinity collapse to Vector2.Zero
        InputMessage overflowMove = new()
        {
            MoveX = 1e25f,
            MoveY = 1e25f
        };
        GameInput overflowed = overflowMove.ToGameInput();
        if (overflowed.Move != Vector2.Zero)
        {
            throw new InvalidOperationException(
                $"Overflowing Move vector did not collapse to zero: move={overflowed.Move}");
        }

        // Sub-unit movement vector is preserved without scaling up
        InputMessage subUnit = new()
        {
            MoveX = 0.3f,
            MoveY = -0.4f
        };
        GameInput preserved = subUnit.ToGameInput();
        if (Math.Abs(preserved.Move.X - 0.3f) > 0.0001f ||
            Math.Abs(preserved.Move.Y + 0.4f) > 0.0001f)
        {
            throw new InvalidOperationException(
                $"Sub-unit Move vector was altered unexpectedly: move={preserved.Move}");
        }
    }

    private static async Task TestLanHandshakeAndSnapshotProtocolAsync()
    {
        const int port = 25566;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        LanNetworkSession host = new();
        LanNetworkSession client = new();

        try
        {
            host.StartHost(port);
            await Task.Delay(150, timeout.Token);

            client.StartClient("127.0.0.1", "客户端玩家", MapStyle.Meadow, port);

            bool hostWelcomed = false;
            bool hostReceivedInput = false;
            bool hostReceivedAim = false;
            bool clientReceivedStartTeam = false;
            bool clientReceivedDifficulty = false;
            bool clientReceivedSpawn = false;
            bool clientReceivedInventory = false;
            bool clientReceivedBurnTimer = false;
            bool clientReceivedMeteor = false;
            bool clientReceivedMapEvent = false;
            bool clientReceivedVoidState = false;
            bool clientReceivedSnapshot = false;
            bool clientReceivedKillFeed = false;
            PlayerStateMessage? snapshotPlayer = null;

            while (!timeout.IsCancellationRequested)
            {
                while (host.TryDequeue(out NetworkEnvelope hostMessage))
                {
                    if (hostMessage.Type == "hello")
                    {
                        host.SendTo(hostMessage.ClientId, new NetworkEnvelope
                        {
                            Type = "welcome",
                            Welcome = new WelcomeMessage
                            {
                                PlayerId = hostMessage.ClientId,
                                Team = TeamColor.Blue,
                                MapStyle = MapStyle.Meadow,
                                Difficulty = GameDifficulty.Hard
                            }
                        });
                        host.SendTo(hostMessage.ClientId, new NetworkEnvelope
                        {
                            Type = "start_match",
                            StartMatch = new StartMatchMessage
                            {
                                MapStyle = MapStyle.Meadow,
                                Team = TeamColor.Green,
                                Difficulty = GameDifficulty.Hard,
                                HasSpawn = true,
                                SpawnX = 321f,
                                SpawnY = 654f
                            }
                        });
                        hostWelcomed = true;
                    }
                    else if (hostMessage.Type == "input")
                    {
                        hostReceivedInput = true;
                        hostReceivedAim = hostMessage.Input?.AimX == 0f &&
                                          Math.Abs((hostMessage.Input?.AimY ?? 0f) + 1f) < 0.01f;
                        host.SendTo(hostMessage.ClientId, new NetworkEnvelope
                        {
                            Type = "snapshot",
                            Snapshot = new SnapshotMessage
                            {
                                Time = 12f,
                                MapEventKind = MapEventKind.Sandstorm,
                                MapEventPhase = MapEventPhase.Active,
                                MapEventTimer = 5f,
                                MapEventDuration = 12f,
                                MapEventDirectionX = 1f,
                                BlockRevision = 1,
                                BlocksIncluded = true,
                                Blocks = new[]
                                {
                                    new PlacedBlockMessage
                                    {
                                        X = 100,
                                        Y = 100,
                                        Width = 44,
                                        Height = 44,
                                        Team = TeamColor.Green,
                                        PackedColor = TeamPalette.Color(TeamColor.Green).PackedValue,
                                        BurnTimer = 12f
                                    }
                                },
                                Projectiles = new[]
                                {
                                    new ProjectileStateMessage
                                    {
                                        X = 1200f,
                                        Y = 800f,
                                        Kind = ProjectileKind.Meteor,
                                        Life = 2.2f,
                                        Fuse = 1.2f
                                    }
                                },
                                Players = new[]
                                {
                                    new PlayerStateMessage
                                    {
                                        NetworkId = hostMessage.ClientId,
                                        Name = "客户端玩家",
                                        Team = TeamColor.Blue,
                                        X = 640f,
                                        Y = 360f,
                                        Health = 100f,
                                        MaxHealth = 100f,
                                        Alive = true,
                                        IsFalling = true,
                                        FallTimer = 0.8f,
                                        GoldenApples = 2,
                                        HasScissors = true,
                                        HasBow = true,
                                        Arrows = 16,
                                        Tnt = 1,
                                        Fireballs = 2
                                    }
                                },
                                KillFeed = new[]
                                {
                                    new KillFeedStateMessage
                                    {
                                        KillerName = "Killer",
                                        TargetName = "Target",
                                        KillerColor = TeamPalette.Color(TeamColor.Green).PackedValue,
                                        TargetColor = TeamPalette.Color(TeamColor.Blue).PackedValue,
                                        Age = 1f,
                                        Duration = 4f
                                    }
                                }
                            }
                        });
                    }
                }

                while (client.TryDequeue(out NetworkEnvelope clientMessage))
                {
                    if (clientMessage.Type == "welcome")
                    {
                        clientReceivedDifficulty = clientMessage.Welcome?.Difficulty == GameDifficulty.Hard;
                        client.SendToHost(new NetworkEnvelope
                        {
                            Type = "input",
                            Input = new InputMessage { MoveX = 1f, AimX = 0f, AimY = -1f, Attack = true }
                        });
                    }
                    else if (clientMessage.Type == "start_match")
                    {
                        clientReceivedStartTeam = clientMessage.StartMatch?.Team == TeamColor.Green;
                        clientReceivedDifficulty &= clientMessage.StartMatch?.Difficulty == GameDifficulty.Hard;
                        clientReceivedSpawn = clientMessage.StartMatch?.HasSpawn == true &&
                                              Math.Abs(clientMessage.StartMatch.SpawnX - 321f) < 0.01f &&
                                              Math.Abs(clientMessage.StartMatch.SpawnY - 654f) < 0.01f;
                    }
                    else if (clientMessage.Type == "snapshot")
                    {
                        snapshotPlayer = clientMessage.Snapshot?.Players.FirstOrDefault();
                        clientReceivedSnapshot = snapshotPlayer != null;
                        clientReceivedInventory = snapshotPlayer?.GoldenApples == 2 &&
                                                  snapshotPlayer.HasScissors &&
                                                  snapshotPlayer.HasBow &&
                                                  snapshotPlayer.Arrows == 16 &&
                                                  snapshotPlayer.Tnt == 1 &&
                                                  snapshotPlayer.Fireballs == 2;
                        PlacedBlockMessage? block = clientMessage.Snapshot?.Blocks.FirstOrDefault();
                        clientReceivedBurnTimer = block != null && Math.Abs(block.BurnTimer - 12f) < 0.01f;
                        clientReceivedMeteor = clientMessage.Snapshot?.Projectiles.Any(
                            projectile => projectile.Kind == ProjectileKind.Meteor) == true;
                        clientReceivedVoidState = snapshotPlayer?.IsFalling == true &&
                                                  Math.Abs((snapshotPlayer?.FallTimer ?? 0f) - 0.8f) < 0.01f;
                        clientReceivedMapEvent = clientMessage.Snapshot?.MapEventKind == MapEventKind.Sandstorm &&
                                                 clientMessage.Snapshot.MapEventPhase == MapEventPhase.Active &&
                                                 Math.Abs(clientMessage.Snapshot.MapEventTimer - 5f) < 0.01f;
                        KillFeedStateMessage? killFeed = clientMessage.Snapshot?.KillFeed.FirstOrDefault();
                        clientReceivedKillFeed = killFeed?.KillerName == "Killer" &&
                                                 killFeed.TargetName == "Target" &&
                                                 Math.Abs(killFeed.Duration - 4f) < 0.01f;
                    }
                }

                if (hostWelcomed && hostReceivedInput && hostReceivedAim && clientReceivedStartTeam &&
                    clientReceivedDifficulty && clientReceivedSpawn && clientReceivedInventory &&
                    clientReceivedBurnTimer && clientReceivedMeteor && clientReceivedMapEvent &&
                    clientReceivedVoidState && clientReceivedSnapshot && clientReceivedKillFeed)
                {
                    break;
                }

                await Task.Delay(20, timeout.Token);
            }

            if (!hostWelcomed || !hostReceivedInput || !hostReceivedAim || !clientReceivedStartTeam ||
                !clientReceivedDifficulty || !clientReceivedSpawn || !clientReceivedInventory ||
                !clientReceivedBurnTimer || !clientReceivedMeteor || !clientReceivedMapEvent ||
                !clientReceivedVoidState || !clientReceivedSnapshot || !clientReceivedKillFeed ||
                snapshotPlayer == null)
            {
                throw new InvalidOperationException(
                    $"LAN handshake test did not complete. HOST_WELCOMED={hostWelcomed} INPUT={hostReceivedInput} " +
                    $"AIM={hostReceivedAim} START_TEAM={clientReceivedStartTeam} DIFFICULTY={clientReceivedDifficulty} " +
                    $"SPAWN={clientReceivedSpawn} INVENTORY={clientReceivedInventory} BURN={clientReceivedBurnTimer} " +
                    $"METEOR={clientReceivedMeteor} MAP_EVENT={clientReceivedMapEvent} VOID={clientReceivedVoidState} " +
                    $"SNAPSHOT={clientReceivedSnapshot} KILL_FEED={clientReceivedKillFeed}");
            }
            if (Math.Abs(snapshotPlayer.X - 640f) > 0.01f || Math.Abs(snapshotPlayer.Y - 360f) > 0.01f)
            {
                throw new InvalidOperationException("Snapshot player position was not transferred correctly.");
            }
        }
        finally
        {
            host.Stop();
            client.Stop();
        }
    }

    private static async Task TestClientReceivesDisconnectWhenHostStopsAsync()
    {
        const int port = 25567;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        LanNetworkSession host = new();
        LanNetworkSession client = new();

        try
        {
            host.StartHost(port);
            await Task.Delay(150, timeout.Token);

            client.StartClient("127.0.0.1", "断线测试玩家", MapStyle.Meadow, port);

            bool hostSawHello = false;
            while (!timeout.IsCancellationRequested && !(hostSawHello && client.IsConnected))
            {
                while (host.TryDequeue(out NetworkEnvelope hostMessage))
                {
                    if (hostMessage.Type == "hello")
                    {
                        hostSawHello = true;
                    }
                }

                await Task.Delay(20, timeout.Token);
            }

            if (!hostSawHello || !client.IsConnected)
            {
                throw new InvalidOperationException("Client failed to connect to host before disconnect test.");
            }

            host.Stop();

            bool receivedDisconnect = false;
            while (!timeout.IsCancellationRequested)
            {
                while (client.TryDequeue(out NetworkEnvelope clientMessage))
                {
                    if (clientMessage.Type == "disconnect")
                    {
                        receivedDisconnect = true;
                    }
                }

                if (receivedDisconnect && !client.IsConnected)
                {
                    break;
                }

                await Task.Delay(20, timeout.Token);
            }

            if (!receivedDisconnect || client.IsConnected)
            {
                throw new InvalidOperationException(
                    $"Client did not process host disconnect cleanly: receivedDisconnect={receivedDisconnect}, IsConnected={client.IsConnected}");
            }
        }
        finally
        {
            host.Stop();
            client.Stop();
        }
    }

    private static async Task TestProtocolVersionMismatchRejectsClientAsync()
    {
        const int port = 25568;
        const int mismatchedProtocolVersion = LanNetworkSession.CurrentProtocolVersion + 99;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using LanNetworkSession host = new();

        host.StartHost(port);
        await Task.Delay(150, timeout.Token);

        using TcpClient rawClient = new() { NoDelay = true };
        await rawClient.ConnectAsync("127.0.0.1", port, timeout.Token);

        NetworkStream stream = rawClient.GetStream();
        using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), leaveOpen: true)
        {
            AutoFlush = true,
            NewLine = "\n"
        };
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);

        string helloJson = JsonSerializer.Serialize(new NetworkEnvelope
        {
            Type = "hello",
            Hello = new HelloMessage
            {
                Name = "旧版本客户端",
                MapStyle = MapStyle.Meadow,
                ProtocolVersion = mismatchedProtocolVersion
            }
        }, ProtocolJsonOptions);
        await writer.WriteLineAsync(helloJson.AsMemory(), timeout.Token);

        bool hostRejected = false;
        while (!timeout.IsCancellationRequested && !hostRejected)
        {
            while (host.TryDequeue(out NetworkEnvelope hostMessage))
            {
                if (hostMessage.Type == "hello" && hostMessage.Hello != null)
                {
                    if (BedwarsMatchServer.IsProtocolCompatible(hostMessage.Hello.ProtocolVersion))
                    {
                        throw new InvalidOperationException(
                            $"Expected protocol version {hostMessage.Hello.ProtocolVersion} to be incompatible.");
                    }

                    host.RejectAndDisconnect(
                        hostMessage.ClientId,
                        $"协议版本不匹配（主机 v{LanNetworkSession.CurrentProtocolVersion}，客户端 v{hostMessage.Hello.ProtocolVersion}）");
                    hostRejected = true;
                    break;
                }
            }

            if (!hostRejected)
            {
                await Task.Delay(20, timeout.Token);
            }
        }

        if (!hostRejected)
        {
            throw new InvalidOperationException("Host did not receive hello message for protocol version mismatch test.");
        }

        NetworkEnvelope? rejectEnvelope = null;
        while (!timeout.IsCancellationRequested && rejectEnvelope == null)
        {
            string? line = await reader.ReadLineAsync(timeout.Token);
            if (line == null)
            {
                break;
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            NetworkEnvelope? envelope = JsonSerializer.Deserialize<NetworkEnvelope>(line, ProtocolJsonOptions);
            if (envelope?.Type == "ping")
            {
                continue;
            }

            if (envelope?.Type == "reject")
            {
                rejectEnvelope = envelope;
                break;
            }
        }

        if (rejectEnvelope?.Reject == null ||
            rejectEnvelope.Reject.ExpectedProtocolVersion != LanNetworkSession.CurrentProtocolVersion ||
            string.IsNullOrWhiteSpace(rejectEnvelope.Reject.Reason))
        {
            throw new InvalidOperationException(
                $"Client did not receive valid reject envelope: type={rejectEnvelope?.Type}, " +
                $"expectedVersion={rejectEnvelope?.Reject?.ExpectedProtocolVersion}, reason={rejectEnvelope?.Reject?.Reason}");
        }

        bool disconnected = false;
        try
        {
            while (!timeout.IsCancellationRequested)
            {
                string? trailingLine = await reader.ReadLineAsync(timeout.Token);
                if (trailingLine == null)
                {
                    disconnected = true;
                    break;
                }
            }
        }
        catch (IOException)
        {
            disconnected = true;
        }
        catch (SocketException)
        {
            disconnected = true;
        }

        if (!disconnected)
        {
            throw new InvalidOperationException("Host did not close connection after sending reject envelope.");
        }
    }

    private static async Task TestHeartbeatTimeoutDisconnectsSilentPeerAsync()
    {
        const int port = 25569;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using LanNetworkSession host = new(heartbeatIntervalMs: 100, heartbeatTimeoutMs: 350);

        host.StartHost(port);
        await Task.Delay(100, timeout.Token);

        using TcpClient silentClient = new() { NoDelay = true };
        await silentClient.ConnectAsync("127.0.0.1", port, timeout.Token);

        bool hostQueuedDisconnect = false;
        int disconnectedClientId = -1;
        while (!timeout.IsCancellationRequested && !hostQueuedDisconnect)
        {
            while (host.TryDequeue(out NetworkEnvelope hostMessage))
            {
                if (hostMessage.Type == "disconnect" && hostMessage.ClientId > 0)
                {
                    hostQueuedDisconnect = true;
                    disconnectedClientId = hostMessage.ClientId;
                    break;
                }
            }

            if (!hostQueuedDisconnect)
            {
                await Task.Delay(25, timeout.Token);
            }
        }

        if (!hostQueuedDisconnect || disconnectedClientId <= 0)
        {
            throw new InvalidOperationException(
                $"Host did not disconnect silent peer after heartbeat timeout: queued={hostQueuedDisconnect}, clientId={disconnectedClientId}");
        }
    }

    private static void TestMatchServerNameSanitizationAndCommandRateLimit()
    {
        if (!BedwarsMatchServer.IsProtocolCompatible(LanNetworkSession.CurrentProtocolVersion) ||
            BedwarsMatchServer.IsProtocolCompatible(LanNetworkSession.CurrentProtocolVersion + 1) ||
            BedwarsMatchServer.IsProtocolCompatible(0))
        {
            throw new InvalidOperationException("BedwarsMatchServer.IsProtocolCompatible returned unexpected results.");
        }

        string cleaned = BedwarsMatchServer.SanitizePlayerName(" \t\r\nAlice\0\aBob\n ");
        if (cleaned != "AliceBob")
        {
            throw new InvalidOperationException($"Control characters were not stripped cleanly: '{cleaned}'");
        }

        string truncated = BedwarsMatchServer.SanitizePlayerName("12345678901234567890");
        if (truncated != "1234567890123456" || truncated.Length != 16)
        {
            throw new InvalidOperationException($"Long player name was not truncated to 16 characters: '{truncated}' (len={truncated.Length})");
        }

        if (BedwarsMatchServer.SanitizePlayerName(null) != "玩家" ||
            BedwarsMatchServer.SanitizePlayerName("   ") != "玩家" ||
            BedwarsMatchServer.SanitizePlayerName("\r\n\t\0") != "玩家")
        {
            throw new InvalidOperationException("Empty or control-only player name did not fall back to default name.");
        }

        BedwarsMatchServer server = new();
        long baseTicks = 1_000_000L * TimeSpan.TicksPerMillisecond;
        long cooldownTicks = BedwarsMatchServer.CommandCooldownMs * TimeSpan.TicksPerMillisecond;

        if (!server.TryConsumeCommandRateLimit(1, baseTicks))
        {
            throw new InvalidOperationException("First command for client 1 should be allowed.");
        }

        if (server.TryConsumeCommandRateLimit(1, baseTicks + cooldownTicks - 1))
        {
            throw new InvalidOperationException("Command within 100ms cooldown window should be rate-limited.");
        }

        if (!server.TryConsumeCommandRateLimit(2, baseTicks + 10 * TimeSpan.TicksPerMillisecond))
        {
            throw new InvalidOperationException("Rate limit for client 1 should not block client 2.");
        }

        if (!server.TryConsumeCommandRateLimit(1, baseTicks + cooldownTicks))
        {
            throw new InvalidOperationException("Command at/after 100ms cooldown window should be allowed.");
        }

        if (server.TryConsumeCommandRateLimit(1, baseTicks + cooldownTicks + 50 * TimeSpan.TicksPerMillisecond))
        {
            throw new InvalidOperationException("Rapid follow-up command inside new 100ms window should be rejected.");
        }

        if (!server.TryConsumeCommandRateLimit(1, baseTicks + cooldownTicks * 2 + TimeSpan.TicksPerMillisecond))
        {
            throw new InvalidOperationException("Command after second 100ms cooldown window should be allowed.");
        }
    }

    private static async Task TestWorldEventsDiscreteSyncAsync()
    {
        const int port = 25570;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using LanNetworkSession host = new();
        using LanNetworkSession client = new();

        host.StartHost(port);
        await Task.Delay(150, timeout.Token);

        client.StartClient("127.0.0.1", "事件同步玩家", MapStyle.Meadow, port);

        bool hostBroadcasted = false;
        WorldEventsMessage? receivedEvents = null;

        while (!timeout.IsCancellationRequested && receivedEvents == null)
        {
            while (host.TryDequeue(out NetworkEnvelope hostMessage))
            {
                if (hostMessage.Type == "hello" && !hostBroadcasted)
                {
                    host.Broadcast(new NetworkEnvelope
                    {
                        Type = "world_events",
                        WorldEvents = new WorldEventsMessage
                        {
                            BlockRevision = 7,
                            FullBlockSync = false,
                            AddedBlocks = new[]
                            {
                                new PlacedBlockMessage
                                {
                                    X = 220,
                                    Y = 308,
                                    Width = 44,
                                    Height = 44,
                                    Team = TeamColor.Red,
                                    PackedColor = TeamPalette.Color(TeamColor.Red).PackedValue,
                                    BurnTimer = 8.5f
                                }
                            },
                            RemovedBlocks = new[]
                            {
                                new BlockPosMessage { X = 132, Y = 176 }
                            },
                            Particles = new[]
                            {
                                new ParticleStateMessage
                                {
                                    X = 240f,
                                    Y = 320f,
                                    VelocityX = 12f,
                                    VelocityY = -24f,
                                    PackedColor = Color.Orange.PackedValue,
                                    Age = 0.1f,
                                    Duration = 0.6f,
                                    Size = 5f
                                }
                            },
                            FloatingTexts = new[]
                            {
                                new FloatingTextStateMessage
                                {
                                    X = 240f,
                                    Y = 300f,
                                    Text = "+10 铁",
                                    PackedColor = Color.White.PackedValue,
                                    Age = 0.05f,
                                    Duration = 1.2f
                                }
                            }
                        }
                    });
                    hostBroadcasted = true;
                }
            }

            while (client.TryDequeue(out NetworkEnvelope clientMessage))
            {
                if (clientMessage.Type == "world_events" && clientMessage.WorldEvents != null)
                {
                    receivedEvents = clientMessage.WorldEvents;
                    break;
                }
            }

            if (receivedEvents == null)
            {
                await Task.Delay(20, timeout.Token);
            }
        }

        if (!hostBroadcasted || receivedEvents == null)
        {
            throw new InvalidOperationException(
                $"World events broadcast did not reach client: broadcasted={hostBroadcasted}, received={receivedEvents != null}");
        }

        PlacedBlockMessage? added = receivedEvents.AddedBlocks.FirstOrDefault();
        BlockPosMessage? removed = receivedEvents.RemovedBlocks.FirstOrDefault();
        ParticleStateMessage? particle = receivedEvents.Particles.FirstOrDefault();
        FloatingTextStateMessage? floatingText = receivedEvents.FloatingTexts.FirstOrDefault();

        if (receivedEvents.BlockRevision != 7 ||
            receivedEvents.FullBlockSync ||
            receivedEvents.AddedBlocks.Length != 1 ||
            added == null ||
            added.X != 220 ||
            added.Y != 308 ||
            added.Width != 44 ||
            added.Height != 44 ||
            added.Team != TeamColor.Red ||
            Math.Abs(added.BurnTimer - 8.5f) > 0.01f ||
            receivedEvents.RemovedBlocks.Length != 1 ||
            removed == null ||
            removed.X != 132 ||
            removed.Y != 176 ||
            receivedEvents.Particles.Length != 1 ||
            particle == null ||
            Math.Abs(particle.X - 240f) > 0.01f ||
            Math.Abs(particle.VelocityY + 24f) > 0.01f ||
            Math.Abs(particle.Size - 5f) > 0.01f ||
            receivedEvents.FloatingTexts.Length != 1 ||
            floatingText == null ||
            floatingText.Text != "+10 铁" ||
            Math.Abs(floatingText.Duration - 1.2f) > 0.01f)
        {
            throw new InvalidOperationException("WorldEventsMessage fields were not preserved accurately across Broadcast.");
        }
    }
}
