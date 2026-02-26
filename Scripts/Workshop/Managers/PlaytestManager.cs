using Kubeo.Scripts.Common.Datamodels;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Godot;

namespace Kubeo.Scripts.Workshop.Managers
{
	public sealed partial class PlaytestManager : Node
	{
		private string BinaryPath = string.Empty;

		private readonly List<int> RunningInstances = new();

		private Godot.Button playtestButton = null!;

		[Export]
		public required CompressedTexture2D Stop, Play;

		private bool Playtesting = false;

		public override void _Ready()
		{
			BinaryPath = GetExecutableBinaryPath();

			playtestButton = GetNode<Godot.Button>("../Interface/Left/VBoxContainer/Panel3/VBoxContainer/Play");
			playtestButton.Pressed += TogglePlaytest;

			GetNode<Godot.Button>("../Interface/Left/VBoxContainer/Panel3/VBoxContainer/HideUi").Pressed += () =>
			{
				PlayerGui.Singleton.Visible = !PlayerGui.Singleton.Visible;
			};

			GD.Print($"[PlaytestManager] Ready. Binary path: {BinaryPath}");
		}

		private string GetExecutableBinaryPath()
		{
			string path = OS.GetExecutablePath();

			if (OS.GetName() == "macOS" && path.EndsWith(".app"))
			{
				string appName = System.IO.Path.GetFileNameWithoutExtension(path);
				path = $"{path}/Contents/MacOS/{appName}";
			}

			return path;
		}

		public void TogglePlaytest()
		{
			GD.Print("[PlaytestManager] Play button clicked.");

			if (Playtesting)
			{
				GD.Print("[PlaytestManager] Stopping playtest...");
				Playtesting = false;

				if (!OS.HasFeature("editor"))
					TerminateSessions();

				playtestButton.Icon = Play;
				return;
			}

			DirAccess.MakeDirRecursiveAbsolute("user://maps");

			using FileAccess fileAccess = FileAccess.Open("user://maps/test.kbmap", FileAccess.ModeFlags.Write);

			if (fileAccess == null)
			{
				GD.PushWarning(FileAccess.GetOpenError());
				return;
			}

			string serialized = Json.Stringify(Game.Singleton.Serialize());
			fileAccess.StoreString(serialized);
			fileAccess.Flush();

			GD.Print("[PlaytestManager] Map saved for playtest.");

			if (OS.HasFeature("editor"))
			{
				GD.Print("[PlaytestManager] Running inside editor. Switching to GameServerScene.");

				Launch.Arguments.Clear();
				Launch.Arguments["game-server"] = "";

				GetTree().ChangeSceneToPacked(Launch.Singleton.GameServerScene);
			}
			else
			{
				RunServer();
				RunClient();
			}

			Playtesting = true;
			playtestButton.Icon = Stop;
		}

		private void RunServer()
		{
			string[] args =
			{
				"--game-server",
				"--port=3214",
				"--headless",
				"--map-file=test",
				"--playtest"
			};

			int pid = OS.CreateProcess(BinaryPath, args);

			if (pid != -1)
			{
				RunningInstances.Add(pid);
				GD.Print($"[PlaytestManager] Server started. PID: {pid}");
			}
			else
			{
				GD.PushError("[PlaytestManager] Failed to start server.");
			}
		}

		private void RunClient()
		{
			string[] args =
			{
				"--client",
				"--playtest"
			};

			int pid = OS.CreateProcess(BinaryPath, args);

			if (pid != -1)
			{
				RunningInstances.Add(pid);
				GD.Print($"[PlaytestManager] Client started. PID: {pid}");
			}
			else
			{
				GD.PushError("[PlaytestManager] Failed to start client.");
			}
		}

		public static void TerminateProcess(int pid)
		{
			try
			{
				if (OS.IsProcessRunning(pid))
				{
					Process process = Process.GetProcessById(pid);
					process.Kill(true);
					GD.Print($"[PlaytestManager] Process {pid} terminated.");
				}
			}
			catch (Exception ex)
			{
				GD.PrintErr($"[PlaytestManager] Error terminating process {pid}: {ex.Message}");
			}
		}

		public override void _PhysicsProcess(double _delta)
		{
			if (!Playtesting)
				return;

			List<int> toRemove = new();

			foreach (int pid in RunningInstances)
			{
				if (!OS.IsProcessRunning(pid))
					toRemove.Add(pid);
			}

			foreach (int pid in toRemove)
				RunningInstances.Remove(pid);
		}

		public void TerminateSessions()
		{
			GD.Print("[PlaytestManager] Terminating playtest sessions...");

			List<int> toRemove = new();

			foreach (int pid in RunningInstances)
			{
				if (OS.IsProcessRunning(pid))
					TerminateProcess(pid);
				else
					toRemove.Add(pid);
			}

			foreach (int pid in toRemove)
				RunningInstances.Remove(pid);
		}
	}
}
