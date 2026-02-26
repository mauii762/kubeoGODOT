using Godot;
using Godot.Collections;
using Kubeo.Scripts.Common;
using System;

namespace Kubeo.Scripts.Client.Managers
{
	public partial class MatchmakingManager : Node
	{
		private ENetConnection? eNetConnection;
		private ENetPacketPeer? localPeer;
		private ENetPacketPeer.PeerState lastState = ENetPacketPeer.PeerState.Disconnected;

		public static MatchmakingManager? Singleton { get; private set; }

		private string AuthorizationToken = string.Empty;

		public override void _EnterTree()
		{
			if (Singleton != null && Singleton != this)
			{
				GD.PushWarning("[MatchmakingManager] Duplicate instance detected. Freeing this.");
				QueueFree();
				return;
			}
			Singleton = this;
		}

		public override void _Ready()
		{
			SetProcess(true);
		}

		public override void _ExitTree()
		{
			DisposeConnection();
			if (Singleton == this)
				Singleton = null;
		}

		public void ConnectToMatchmaker(string authKey)
		{
			if (string.IsNullOrEmpty(authKey))
			{
				GD.PushWarning("[MatchmakingManager] Empty authorization key.");
				return;
			}

			AuthorizationToken = authKey;

			DisposeConnection();

			eNetConnection = new ENetConnection();
			bool created = eNetConnection.CreateHost(maxChannels: 6);
			GD.Print($"[MatchmakingManager] ENet Host created: {created}");

			eNetConnection.Compress(ENetConnection.CompressionMode.Zlib);
			localPeer = eNetConnection.ConnectToHost(Config.MatchmakerAddress, Config.MatchmakerPort, 6);
		}

		public override void _Process(double delta)
		{
			if (eNetConnection == null || localPeer == null) return;

			var serviceResult = eNetConnection.Service();
			var currentState = localPeer.GetState();

			if (currentState != lastState)
			{
				HandlePeerStateChange(currentState);
				lastState = currentState;
			}

			if (serviceResult.Count < 4)
				return;

			var eventType = serviceResult[0].As<ENetConnection.EventType>();

			if (eventType == ENetConnection.EventType.Receive)
			{
				int channelId = serviceResult[3].AsInt32();
				ENetPacketPeer? sender = serviceResult[1].As<ENetPacketPeer>();

				if (channelId == 1 && sender != null && sender == localPeer)
				{
					var packet = localPeer.GetPacket();
					if (packet == null)
					{
						GD.PushWarning("[MatchmakingManager] Received null packet.");
						return;
					}

					int port = GD.BytesToVar(packet).AsInt32();
					if (port != -1)
					{
						GD.Print($"[MatchmakingManager] Received game server port: {port}");
						GameClient.Singleton?.ProceedConnectionToGameServer(port);
					}

					DisposeConnection();
					QueueFree();
				}
			}
		}

		private void HandlePeerStateChange(ENetPacketPeer.PeerState state)
		{
			switch (state)
			{
				case ENetPacketPeer.PeerState.Connecting:
					GD.Print("[MatchmakingManager] Connecting to matchmaking server...");
					LoadingManager.Singleton?.SetStatus("Connecting to the matchmaking server...");
					break;

				case ENetPacketPeer.PeerState.Connected:
					GD.Print("[MatchmakingManager] Connected to matchmaking server.");
					LoadingManager.Singleton?.SetStatus("Connected to the matchmaking server. Requesting server info.");
					localPeer!.Send(1, GD.VarToBytes(AuthorizationToken), (int)ENetPacketPeer.FlagReliable);
					break;

				case ENetPacketPeer.PeerState.Disconnected:
					GD.PrintErr("[MatchmakingManager] Disconnected from matchmaking server.");
					LoadingManager.Singleton?.SetStatus("The matchmaking server faced an internal error. Please report to the developers.");
					DisposeConnection();
					break;
			}
		}

		private void DisposeConnection()
		{
			if (localPeer != null)
			{
				localPeer.Disconnect();
				localPeer = null;
			}

			if (eNetConnection != null)
			{
				eNetConnection.Destroy();
				eNetConnection = null;
			}
		}

		/// <summary>
		/// To be called by GameServer to notify matchmaking manager to close.
		/// </summary>
		public void CloseServer()
		{
			GD.Print("[MatchmakingManager] Closing matchmaking server as no players are connected.");
			DisposeConnection();
			GetTree()?.Quit();
		}

		/// <summary>
		/// Called by GameServer to update matchmaking server state (e.g., lobby full).
		/// </summary>
		public void UpdateState(bool isLobbyFull)
		{
			// Implement logic as needed, e.g.:
			GD.Print($"[MatchmakingManager] Lobby full state updated: {isLobbyFull}");
		}
	}
}
