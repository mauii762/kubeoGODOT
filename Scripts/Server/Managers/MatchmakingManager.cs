using Godot;
using Kubeo.Scripts.Common;

namespace Kubeo.Scripts.Server.Managers
{
	public sealed partial class MatchmakingManager : Node
	{
		private ENetConnection eNetConnection = null!;
		private ENetPacketPeer localPeer = null!;
		private ENetPacketPeer.PeerState lastState = ENetPacketPeer.PeerState.Disconnected;

		public static MatchmakingManager Singleton { get; private set; } = null!;

		public override void _EnterTree()
		{
			Singleton = this;

			// If we are playtesting locally, we don't need to talk to the global Matchmaker
			if (Launch.Arguments.ContainsKey("playtest"))
			{
				GD.Print("[MatchmakingManager] Playtest mode: Skipping Matchmaker registration.");
				return;
			}

			eNetConnection = new();
			// Create a client host (0 incoming connections allowed as this is a client to the Matchmaker)
			Error hostError = eNetConnection.CreateHost(maxChannels: 6);
			if (hostError != Error.Ok)
			{
				GD.PushError($"[MatchmakingManager] Failed to create ENet host: {hostError}");
				return;
			}

			eNetConnection.Compress(ENetConnection.CompressionMode.Zlib);
			
			GD.Print($"[MatchmakingManager] Connecting to Matchmaker at {Config.MatchmakerAddress}:{Config.MatchmakerPort}");
			localPeer = eNetConnection.ConnectToHost(Config.MatchmakerAddress, Config.MatchmakerPort, 6);
		}

		public override void _Process(double delta)
		{
			// If the connection objects aren't initialized, or we are in playtest, skip
			if (eNetConnection is null || localPeer is null) return;

			// Service the connection to keep it alive and process outgoing/incoming packets
			eNetConnection.Service();
			
			var currentState = localPeer.GetState();

			if (currentState != lastState)
			{
				switch (currentState)
				{
					case ENetPacketPeer.PeerState.Connecting:
						GD.Print("Matchmaker: Connecting..");
						break;

					case ENetPacketPeer.PeerState.Connected:
						GD.Print("Matchmaker: Connected. Sending registration...");

						// Channel 2: Registration
						// Sends [matchmaking-auth (string), port (int)]
						localPeer.Send(2, GD.VarToBytes(new Godot.Collections.Array() { 
							Launch.Arguments["matchmaking-auth"], 
							int.Parse(Launch.Arguments["port"]) 
						}), (int)ENetPacketPeer.FlagReliable);

						// Start the heartbeat loop
						Timer heartbeatTimer = new()
						{
							WaitTime = 3.0f,
							Autostart = true,
						};

						heartbeatTimer.Timeout += () =>
						{
							if (localPeer.GetState() == ENetPacketPeer.PeerState.Connected)
							{
								// Channel 3: Heartbeat
								localPeer.Send(3, GD.VarToBytes(new Godot.Collections.Array() { }), (int)ENetPacketPeer.FlagReliable);
								GD.Print("Matchmaker: Sent server heartbeat.");
							}
						};

						AddChild(heartbeatTimer);
						break;

					case ENetPacketPeer.PeerState.Disconnected:
						GD.Print("Matchmaker: Disconnected from matchmaker server.");
						break;
				}
				lastState = currentState;
			}
		}

		// Called by GameServer.cs when player count changes or server is full (Channel 4)
		public void UpdateState(bool to)
		{
			if (eNetConnection is null || localPeer is null || localPeer.GetState() != ENetPacketPeer.PeerState.Connected) return;
			localPeer.Send(4, GD.VarToBytes(to), (int)ENetPacketPeer.FlagReliable);
		}

		// Called by GameServer.cs when the server is shutting down (Channel 5)
		public void CloseServer()
		{
			if (eNetConnection is null || localPeer is null || localPeer.GetState() != ENetPacketPeer.PeerState.Connected) return;
			localPeer.Send(5, GD.VarToBytes(default), (int)ENetPacketPeer.FlagReliable);
			GD.Print("Matchmaker: Sent close request.");
		}
	}
}
