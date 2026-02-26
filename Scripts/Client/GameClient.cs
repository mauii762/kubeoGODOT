using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Kubeo.Scripts.Client.Managers;
using Kubeo.Scripts.Common;
using Kubeo.Scripts.Common.Datamodels;

namespace Kubeo.Scripts.Client
{
	public sealed partial class GameClient : Node
	{
		private ENetMultiplayerPeer Peer = new();

		[Export]
		private Label UsernameDisplay = null!;

		[Export]
		private PackedScene PlayerScene = null!;

		public Player LocalPlayer = null!;

		[Export]
		private VBoxContainer LeaderboardContainer = null!;

		[Export]
		private PackedScene PlayerLeaderboardScene = null!;

		public static GameClient Singleton { get; private set; } = null!;

		private static readonly HashSet<string> AllowedPropertyChanges = ["position", "rotation"];

		private readonly Dictionary<long, Player> PlayersConnected = [];
		private readonly Dictionary<string, Player> PlayersConnectedUsername = [];

		private const string testingAuthKey = "";

		private const int PlaytestPort = 3214;

		public override void _Ready()
		{
			Singleton = this;

			LoadingManager.Singleton.SetStatus("Connecting to the matchmaking server..");

			if (Launch.Arguments.ContainsKey("playtest"))
			{
				GD.Print("Proceeding with playtest..");
				ProceedConnectionToGameServer(PlaytestPort);
				return;
			}

			if (!Launch.Arguments.TryGetValue("auth", out string? authKey))
			{
				GD.PushError("Expected `auth` inside the launch arguments.");
				LoadingManager.Singleton.SetStatus("Please launch from the website.");
				return;
			}

			MatchmakingManager.Singleton.ConnectToMatchmaker(authKey!);
		}

		public override void _Input(InputEvent _)
		{
			if (Input.IsActionJustPressed("CSlash"))
			{
				ChatManager.Singleton.MessageInput.GrabFocus();
			}
		}


		public override void _Notification(int what)
		{
			if (what == NotificationWMCloseRequest)
			{
				GetTree().Quit();
			}
		}

		public void ProceedConnectionToGameServer(int port)
		{
			Peer.CreateClient(Launch.Arguments.ContainsKey("playtest") ? "127.0.0.1" : Config.GameserverAddress, port);
			Peer.Host.Compress(ENetConnection.CompressionMode.Zlib);
			Multiplayer.MultiplayerPeer = Peer;

			Multiplayer.ConnectionFailed += ConnectionToServerFailed;
			Multiplayer.ConnectedToServer += ConnectedToServer;

			Multiplayer.ServerDisconnected += DisconnectedFromServer;
		}

		private void ConnectionToServerFailed()
		{
			LoadingManager.Singleton.Show();
			LoadingManager.Singleton.SetTitle("Disconnected");
			LoadingManager.Singleton.SetStatus("The client couldnt to connect to the game-server.");
		}

		private void DisconnectedFromServer()
		{
			LocalPlayer?.QueueFree();

			foreach ((_, Player plr) in PlayersConnected)
			{
				plr?.QueueFree();
			}

			LoadingManager.Singleton.PopupDisconnect();
		}

		private void ConnectedToServer()
		{
			LoadingManager.Singleton.SetStatus("Connected to main server. Awaiting on authorization.");

			if (Launch.Arguments.ContainsKey("playtest"))
			{
				RpcId(1, "Authorize", testingAuthKey);
				return;
			}

			RpcId(1, "Authorize", Launch.Arguments["auth"]);
		}


		[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
		public void AddPlayer(long playerRpc, int userId, string playerName, bool isZeus, bool isAthena, bool isAdmin)
		{
			if (Multiplayer.GetRemoteSenderId() != 1)
				return;

			if (PlayersConnected.Count == 0)
			{
				LoadingManager.Singleton?.SetStatus("Loading Players..");
			}

			Player plr = PlayerScene.Instantiate<Player>();
			plr.PlayerController.ServerUniqueId = playerRpc;
			plr.PlayerId = userId;
			plr.Name = playerRpc.ToString();

			plr.SetMultiplayerAuthority((int)playerRpc);
			PlayersConnected.Add(playerRpc, plr);
			PlayersConnectedUsername.Add(playerName, plr);

			LeaderboardItem instanced = PlayerLeaderboardScene.Instantiate<LeaderboardItem>();
			instanced.Name = $"{playerRpc}";
			LeaderboardContainer.AddChild(instanced);
			instanced.SetUser(playerName, isZeus, isAthena, isAdmin);

			plr.UsernameLabel.Text = playerName;

			if (playerRpc == GetTree().GetMultiplayer().GetUniqueId())
			{
				LocalPlayer = plr;
				UsernameDisplay.Text = playerName;
				LeaderboardContainer.MoveChild(instanced, 0);
				if (Importer.Spawnpoints.Count > 0)
				{
					int randomIndex = (int)GD.Randi() % Importer.Spawnpoints.Count;
					Spawnpoint randomSpawnpoint = Importer.Spawnpoints[randomIndex];
					plr.Position = randomSpawnpoint.GlobalPosition;
				}
				Game.Singleton.GetNode("Players").CallDeferred("add_child", plr);
			}
			else
			{
				Game.Singleton.GetNode("Players").AddChild(plr);
			}

			CallDeferred(nameof(SetupVisibilityForPlayer), playerRpc);
		}

		private void SetupVisibilityForPlayer(long playerRpc)
		{
			if (!PlayersConnected.TryGetValue(playerRpc, out Player? value) || LocalPlayer == null)
				return;

			if (playerRpc != GetTree().GetMultiplayer().GetUniqueId())
			{
				var localSync = LocalPlayer.PlayerController.GetNodeOrNull<MultiplayerSynchronizer>("kubee/MultiplayerSynchronizer");
				var playerSync = value.PlayerController.GetNodeOrNull<MultiplayerSynchronizer>("kubee/MultiplayerSynchronizer");

				if (localSync != null && playerSync != null)
				{
					localSync.SetVisibilityFor((int)playerRpc, true);
					playerSync.SetVisibilityFor(GetTree().GetMultiplayer().GetUniqueId(), true);
				}
			}
		}

		[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
		public void RemovePlayer(long playerRpc)
		{
			if (Multiplayer.GetRemoteSenderId() != 1)
				return;

			if (PlayersConnected.TryGetValue(playerRpc, out Player? plr))
			{
				plr?.QueueFree();

				PlayersConnected.Remove(playerRpc);
				PlayersConnectedUsername.Remove(plr!.Username);
				LeaderboardContainer.GetNodeOrNull(playerRpc.ToString())?.QueueFree();
			}
		}

		[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
		public void LoadMap(string mapContents)
		{
			if (Multiplayer.GetRemoteSenderId() != 1)
				return;

			LoadingManager.Singleton.SetStatus("Loading map..");
			Importer.Import(mapContents);
		}

		[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
		public void UpdatePlayerAvatar(long playerRpc, Godot.Collections.Dictionary avatarData)
		{
			if (Multiplayer.GetRemoteSenderId() != 1)
				return;

			if (PlayersConnected.TryGetValue(playerRpc, out Player? plr))
			{
				LoadingManager.Singleton?.SetStatus("Loading player avatar..");
				plr?.LoadAppearance(avatarData);
			}
		}

		[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
		public void FinishLoading()
		{
			if (Multiplayer.GetRemoteSenderId() != 1)
				return;

			LoadingManager.Singleton?.FinishedLoading();
		}

		[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
		public void ChatRecieved(string username, string content)
		{
			if (Multiplayer.GetRemoteSenderId() != 1)
			{
				return;
			}

			content = content.Replace("[", "");

			foreach (var kv in ChatManager.EmojiMap)
			{
				string code = kv.Key;
				string path = kv.Value;

				content = content.Replace(code, $"[img=16]{path}[/img]");
			}

			if (PlayersConnectedUsername.TryGetValue(username, out Player? plr))
			{
				plr?.PushChatBubble(content);
			}

			ChatManager.Singleton.Content.AppendText($"[{username}]: {content}\n");

		}

		private readonly Dictionary<string, Instance> CacheNode = [];

		[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
		public void SyncProperty(string nodePath, string propertyName, Variant godotValue)
		{
			void SetInstanceVal(Instance instance)
			{
				if (instance.Properties.TryGetValue(propertyName, out Exposed? val) && val != null && val is ExposedProperty exposedProperty)
				{
					var targetType = exposedProperty.Getter()?.GetType();

					if (targetType == null)
						return;



					exposedProperty.Setter(godotValue.Obj);
				}
			}

			if (Multiplayer.GetRemoteSenderId() != 1)
			{
				return;
			}

			if (CacheNode.TryGetValue(nodePath, out Instance? cacheInstance) && cacheInstance != null)
			{
				if (!IsInstanceValid(cacheInstance))
				{
					CacheNode.Remove(nodePath);
				}
				else
				{
					SetInstanceVal(cacheInstance);
					return;
				}
			}

			Node? node = GetNodeOrNull(nodePath);
			if (node is Instance instance)
			{
				CacheNode[nodePath] = instance;
				SetInstanceVal(instance);
			}
		}

		[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
		public void MessagingServiceServerSent(string eventName, Godot.Collections.Array objects)
		{
			if (Multiplayer.GetRemoteSenderId() != 1)
			{
				return;
			}

			MessagingService.Singleton?.RecievedEvent(eventName, objects);
		}

		// dummy methods
		[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
		public void Authorize(string authKey) { }

		[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
		public void ChatSend(string message) { }
	}
}
