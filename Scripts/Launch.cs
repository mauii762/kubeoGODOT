using Godot;
using Kubeo.Scripts.Common;
using Kubeo.Scripts.Workshop;
using System.Collections.Generic;

namespace Kubeo.Scripts
{
	public sealed partial class Launch : Node
	{
		[Export]
		public required PackedScene WorkshopScene;

		[Export]
		public required PackedScene GameServerScene;

		[Export]
		public required PackedScene ClientScene;

		// ✅ Global access to this node
		public static Launch Singleton { get; private set; } = null!;

		// ✅ CLI arguments storage
		public static readonly Dictionary<string, string> Arguments = new();

		internal static ActivityManager Activity { get; private set; } = null!;

		/// <summary>
		/// Called by MobileLaunch.gd to add captured authorization.
		/// </summary>
		public void AddMobileAuth(string auth)
		{
			Arguments["auth"] = auth;
		}

		public override void _Ready()
		{
			// ✅ Register singleton
			Singleton = this;

			// Mobile platforms skip CLI parsing
			if (OS.GetName() == "Android" || OS.GetName() == "iOS")
				return;

			// Parse command line arguments
			foreach (string argument in OS.GetCmdlineArgs())
			{
				if (argument.Contains('='))
				{
					string[] keyValue = argument.Split("=", 2);
					string key = keyValue[0].TrimPrefix("--");
					string value = keyValue[1];

					Arguments[key] = value;
				}
				else
				{
					string key = argument.TrimPrefix("--");
					Arguments[key] = "";
				}
			}

			// Create ActivityManager unless running as dedicated server
			if (!Arguments.ContainsKey("game-server"))
				Activity = new ActivityManager();

			GD.Print("[Launch] Arguments detected:");
			foreach (var pair in Arguments)
				GD.Print($"  {pair.Key} = {pair.Value}");

			Transfer();
		}

		private void Transfer()
		{
			if (Arguments.ContainsKey("game-server"))
			{
				GD.Print("[Launch] Loading GameServerScene...");
				GetTree().CallDeferred("change_scene_to_packed", GameServerScene);
				return;
			}

			if (Arguments.ContainsKey("client"))
			{
				GD.Print("[Launch] Loading ClientScene...");
				GetTree().CallDeferred("change_scene_to_packed", ClientScene);
				return;
			}

			if (Arguments.ContainsKey("workshop"))
			{
				GD.Print("[Launch] Loading WorkshopScene...");
				GetTree().CallDeferred("change_scene_to_packed", WorkshopScene);
				return;
			}

			GD.Print("[Launch] No valid arguments provided. Quitting.");
			GetTree().Quit();
		}
	}
}
