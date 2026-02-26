/*
using Godot;
using Kubeo.Scripts.Common;
using Kubeo.Scripts.Server;
using System;
using System.Threading.Tasks;

namespace Kubeo.Scripts.Client.Managers
{
	public sealed partial class MatchmakingManager : Node
	{
		public static MatchmakingManager Singleton { get; private set; } = null!;

		private ENetMultiplayerPeer Peer = null!;
		private SceneMultiplayer sceneMultiplayer = null!;
		private string auth = string.Empty;

		public override void _EnterTree()
		{
			Singleton = this;
		}

		public void ConnectToMatchmaker(string authToken)
		{
			// Safety check: Don't let a GameServer try to act like a Client
			if (GameServer.Singleton != null)
			{
				GD.PushWarning("[MatchmakingManager] Game server attempted to call Client ConnectToMatchmaker. Ignoring.");
				return;
			}

			auth = authToken;
			Peer = new ENetMultiplayerPeer();
			sceneMultiplayer = new SceneMultiplayer();

			// Connect Signals
			sceneMultiplayer.ConnectedToServer += ConnectedToServer;
			sceneMultiplayer.ConnectionFailed += ConnectionFailed;
			sceneMultiplayer.ServerDisconnected += ServerDisconnected;

			// 1. Attempt to create the client
			Error result = Peer.CreateClient(Config.MatchmakerAddress, Config.MatchmakerPort, 1);
			
			if (result != Error.Ok)
			{
				GD.PushError($"[MatchmakingManager] Failed to create ENet client: {result}");
				LoadingManager.Singleton.SetStatus("Network Error: Could not initialize client.");
				return;
			}

			// 2. IMPORTANT: MATCH THE COMPRESSION (Zlib)
			// This MUST match the GameServer and Matchmaker settings
			if (Peer.Host != null)
			{
				Peer.Host.Compress(ENetConnection.CompressionMode.Zlib);
			}

			// 3. Set the custom MultiplayerAPI for this node
			sceneMultiplayer.MultiplayerPeer = Peer;
			GetTree().SetMultiplayer(sceneMultiplayer, GetPath());

			GD.Print($"[MatchmakingManager] Connecting to Matchmaker at {Config.MatchmakerAddress}:{Config.MatchmakerPort}...");
		}

		public override void _Process(double delta)
		{
			// We must manually poll our custom SceneMultiplayer to process network events
			if (sceneMultiplayer?.MultiplayerPeer != null && 
				sceneMultiplayer.MultiplayerPeer.GetConnectionStatus() != MultiplayerPeer.ConnectionStatus.Disconnected)
			{
				sceneMultiplayer.Poll();
			}
		}

		private void ConnectedToServer()
		{
			GD.Print("[MatchmakingManager] Successfully connected to Matchmaker.");
			LoadingManager.Singleton.SetStatus("Connected to the matchmaking server. Requesting server info.");

			// Request server info using the auth token from the website/command line
			RpcId(1, "GetServerInfo", auth);
		}

		private void ServerDisconnected()
		{
			GD.Print("[MatchmakingManager] Matchmaker disconnected.");
			LoadingManager.Singleton.SetStatus("The matchmaking server faced an internal error.");
		}

		private async void ConnectionFailed()
		{
			GD.PrintErr("[MatchmakingManager] Connection to Matchmaker failed (check IP/Port/Zlib).");
			LoadingManager.Singleton.SetStatus("Failed to connect to Matchmaker. Quitting in 3 seconds...");
			await ToSignal(GetTree().CreateTimer(3.0f), "timeout");
			GetTree().Quit();
		}

		// RPC Methods
		[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
		public void LoadServerInfo(int port)
		{
			GD.Print($"[MatchmakingManager] Received GameServer Port: {port}");

			// Cleanup signals before switching to the GameServer connection
			sceneMultiplayer.ConnectedToServer -= ConnectedToServer;
			sceneMultiplayer.ConnectionFailed -= ConnectionFailed;
			sceneMultiplayer.ServerDisconnected -= ServerDisconnected;

			// Disconnect from Matchmaker
			if (Peer != null)
			{
				Peer.Close();
			}

			// If we got a valid port, tell GameClient to connect to that GameServer
			if (port != -1) 
			{
				GameClient.Singleton?.ProceedConnectionToGameServer(port);
			}
			else
			{
				LoadingManager.Singleton.SetStatus("No servers available. Please try again later.");
			}

			// Clean up this manager as it's no longer needed
			Singleton = null!;
			QueueFree();
		}

		// Dummy RPC Methods for Godot's System to recognize valid calls
		[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
		public void GetServerInfo(string authToken) { }

		[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
		public void RegisterServer(string serverToken, int serverPort) { }

		[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
		public void CloseServer() { }

		[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
		public void UpdateFullState(bool state) { }

		[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
		public void SendHeartbeat() { }
	}
}
*/
