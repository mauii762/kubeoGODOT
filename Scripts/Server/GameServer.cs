using Godot;
using Godot.Collections; // Godot.Dictionary and Godot.Array
using Kubeo.Scripts.Common;
using Kubeo.Scripts.Common.Datamodels;
using Kubeo.Scripts.Server.Managers;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Kubeo.Scripts.Server
{
	public sealed partial class GameServer : Node
	{
		[Export]
		public PackedScene ServerPlayer;

		private int CurrentPlayers = 0;
		private ENetMultiplayerPeer Peer = new();

		private readonly List<long> AwaitingPeers = new();
		private readonly System.Collections.Generic.Dictionary<long, Player> AuthorizedPeers = new();
		private readonly HashSet<int> JoinedUsers = new();

		private const int MAX_PEERS = 9;

		private string MapContents = string.Empty;

		private Timer? existenceTimer;
		private double timeSinceLastExistenceTick = 0.0;
		private const double EXISTENCE_TICK_INTERVAL = 1.0;

		public static GameServer Singleton { get; private set; } = null!;

		public override void _Ready()
		{
			Singleton = this;

			existenceTimer = GetNodeOrNull<Timer>("ExistenceTick");
			if (existenceTimer != null)
				existenceTimer.Timeout += ExistenceTick;
			else
			{
				GD.PushWarning("[GameServer] ExistenceTick Timer not found. Using manual fallback.");
				SetProcess(true);
			}

			LoadMap();
			InitializeServer();
		}

		private void LoadMap()
		{
			try
			{
				string mapFileName = Launch.Arguments.GetValueOrDefault("map-file", "default");
				string path = $"user://maps/{mapFileName}.kbmap";

				switch (OS.GetName())
				{
					case "Linux":
					case "FreeBSD":
					case "NetBSD":
					case "OpenBSD":
					case "BSD":
						if (!Launch.Arguments.ContainsKey("playtest"))
							path = $"/var/www/kubeo/worlds/{mapFileName}.kbmap";
						break;
				}

				using FileAccess fileAccess = FileAccess.Open(path, FileAccess.ModeFlags.Read);
				if (fileAccess == null)
					throw new Exception("Failed to open map file.");

				MapContents = fileAccess.GetAsText();
				Importer.Import(MapContents);
			}
			catch (Exception e)
			{
				GD.PushWarning($"[GameServer] Could not load map: {e.Message}. Using empty map fallback.");
				MapContents = string.Empty;
			}
		}

		private void InitializeServer()
		{
			try
			{
				int port = int.Parse(Launch.Arguments.GetValueOrDefault("port", "3214"));
				Peer.CreateServer(port, MAX_PEERS);
				Peer.Host.Compress(ENetConnection.CompressionMode.Zlib);
				Multiplayer.MultiplayerPeer = Peer;

				if (Multiplayer is SceneMultiplayer sceneMultiplayer)
					sceneMultiplayer.ServerRelay = true;

				Multiplayer.PeerConnected += PeerConnected;
				Multiplayer.PeerDisconnected += PeerDisconnected;

				GD.Print($"[GameServer] Server started on port {port}.");
			}
			catch (Exception e)
			{
				GD.PushWarning($"[GameServer] Failed to create server: {e.Message}");
			}
		}

		public override void _Process(double delta)
		{
			if (existenceTimer == null)
			{
				timeSinceLastExistenceTick += delta;
				if (timeSinceLastExistenceTick >= EXISTENCE_TICK_INTERVAL)
				{
					ExistenceTick();
					timeSinceLastExistenceTick = 0.0;
				}
			}
		}

		private void ExistenceTick()
		{
			if (AuthorizedPeers.Count == 0)
			{
				if (MatchmakingManager.Singleton != null && !Launch.Arguments.ContainsKey("playtest"))
					MatchmakingManager.Singleton.CloseServer();

				GetTree()?.Quit();
			}
		}

		private void PeerConnected(long rpcId) => AwaitingPeers.Add(rpcId);

		private void PeerDisconnected(long rpcId)
		{
			if (AuthorizedPeers.TryGetValue(rpcId, out Player? plr))
			{
				plr?.QueueFree();
				CurrentPlayers--;
				AuthorizedPeers.Remove(rpcId);
				if (plr != null) JoinedUsers.Remove(plr.PlayerId);

				if (!Launch.Arguments.ContainsKey("playtest"))
					InternalRequestsManager.Singleton?.PlayerCountUpdate(
						"dec",
						int.Parse(Launch.Arguments.GetValueOrDefault("map-file", "test"))
					);
			}

			AwaitingPeers.Remove(rpcId);
			Rpc("RemovePlayer", rpcId);
		}

		[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
		public async void Authorize(string authKey)
		{
			long rpcId = Multiplayer.GetRemoteSenderId();

			if (CurrentPlayers >= MAX_PEERS)
			{
				GD.PushWarning("[GameServer] Max players reached, rejecting connection.");
				Multiplayer.MultiplayerPeer.DisconnectPeer((int)rpcId);
				return;
			}

			CurrentPlayers++;
			var currentAuthPeers = new System.Collections.Generic.Dictionary<long, Player>(AuthorizedPeers);

			Player plr = ServerPlayer?.Instantiate<Player>() ?? new Player();
			plr.PlayerController.ServerUniqueId = (int)rpcId;
			plr.Name = rpcId.ToString();

			try
			{
				if (Launch.Arguments.ContainsKey("playtest"))
				{
					plr.Username = $"Username{CurrentPlayers}";
					plr.PlayerId = CurrentPlayers;
					plr.IsZeus = true;

					AwaitingPeers.Remove(rpcId);
					AuthorizedPeers[rpcId] = plr;
					AddPlayerToScene(plr);

					plr.AvatarData = await InternalRequestsManager.Singleton.GetUserAvatar(CurrentPlayers);

					RpcId(rpcId, "LoadMap", MapContents);
				}
				else
				{
					var playerInfo = await InternalRequestsManager.Singleton.GetUserInfoFromAuthToken(authKey);

					plr.Username = playerInfo.Username;
					plr.PlayerId = playerInfo.UserId;
					plr.IsAdmin = playerInfo.IsAdmin;
					plr.IsAthena = playerInfo.IsAthena;
					plr.IsZeus = playerInfo.IsZeus;

					if (JoinedUsers.Contains(playerInfo.UserId))
					{
						GD.PushWarning("[GameServer] Player already joined, rejecting duplicate.");
						CurrentPlayers--;
						Multiplayer.MultiplayerPeer.DisconnectPeer((int)rpcId);
						return;
					}

					JoinedUsers.Add(playerInfo.UserId);
					AwaitingPeers.Remove(rpcId);
					AuthorizedPeers[rpcId] = plr;

					InternalRequestsManager.Singleton?.PlayerCountUpdate(
						"inc",
						int.Parse(Launch.Arguments.GetValueOrDefault("map-file", "test"))
					);

					AddPlayerToScene(plr);
					plr.AvatarData = await InternalRequestsManager.Singleton.GetUserAvatar(plr.PlayerId);

					RpcId(rpcId, "LoadMap", MapContents);
				}
			}
			catch (Exception e)
			{
				GD.PushWarning($"[GameServer] Player authorization failed: {e.Message}");
				CurrentPlayers--;
				Multiplayer.MultiplayerPeer.DisconnectPeer((int)rpcId);
				return;
			}

			// Sync existing players to new player
			foreach (var (existingRpcId, existingPlayer) in currentAuthPeers)
			{
				if (rpcId == existingRpcId) continue;

				RpcId(rpcId, "AddPlayer", existingRpcId, existingPlayer.PlayerId, existingPlayer.Username,
					  existingPlayer.IsZeus, existingPlayer.IsAthena, existingPlayer.IsAdmin);

				RpcId(rpcId, "UpdatePlayerAvatar", existingRpcId, existingPlayer.AvatarData);
			}

			foreach (var (existingRpcId, _) in currentAuthPeers)
			{
				if (rpcId == existingRpcId) continue;

				RpcId(existingRpcId, "AddPlayer", rpcId, plr.PlayerId, plr.Username,
					  plr.IsZeus, plr.IsAthena, plr.IsAdmin);

				RpcId(existingRpcId, "UpdatePlayerAvatar", rpcId, plr.AvatarData);
			}

			RpcId(rpcId, "AddPlayer", rpcId, plr.PlayerId, plr.Username,
				  plr.IsZeus, plr.IsAthena, plr.IsAdmin);

			RpcId(rpcId, "UpdatePlayerAvatar", rpcId, plr.AvatarData);
			RpcId(rpcId, "FinishLoading");

			if (MatchmakingManager.Singleton != null && !Launch.Arguments.ContainsKey("playtest"))
				MatchmakingManager.Singleton.UpdateState((AuthorizedPeers.Count + AwaitingPeers.Count) >= 8);
		}

		private void AddPlayerToScene(Player plr)
		{
			Game.Singleton?.GetNode("Players")?.AddChild(plr);
		}

		[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
		public void ChatSend(string content)
		{
			long rpcSenderId = Multiplayer.GetRemoteSenderId();
			if (!AuthorizedPeers.TryGetValue(rpcSenderId, out Player? plr)) return;
			if (string.IsNullOrWhiteSpace(content) || content.Length > 500) return;

			Rpc("ChatRecieved", plr.Username, content);
		}

		[Rpc(MultiplayerApi.RpcMode.AnyPeer)] public void AddPlayer(long playerRpc, int userId, string playerName, bool isZeus, bool IsAthena, bool isAdmin) { }
		[Rpc(MultiplayerApi.RpcMode.AnyPeer)] public void RemovePlayer(long playerRpc) { }
		[Rpc(MultiplayerApi.RpcMode.AnyPeer)] public void UpdatePlayerAvatar(long playerRpc, Godot.Collections.Dictionary avatarData) { }
		[Rpc(MultiplayerApi.RpcMode.AnyPeer)] public void LoadMap(string contents) { }
		[Rpc(MultiplayerApi.RpcMode.AnyPeer)] public void ChatRecieved(string username, string content) { }
		[Rpc(MultiplayerApi.RpcMode.AnyPeer)] public void SyncProperty(string nodePath, string propertyName, Variant godotValue) { }
		[Rpc(MultiplayerApi.RpcMode.AnyPeer)] public void FinishLoading() { }
		[Rpc(MultiplayerApi.RpcMode.AnyPeer)] public void MessagingServiceServerSent(string eventName, Godot.Collections.Array objects) { }
	}
}
