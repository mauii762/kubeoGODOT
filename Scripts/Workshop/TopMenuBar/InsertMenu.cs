using System.Collections.Generic;
using Godot;
using Kubeo;
using Kubeo.Scripts.Common.Datamodels;
using Kubeo.Scripts.Workshop.Camera;
using Kubeo.Scripts.Workshop.Gizmos;

namespace Kubeo.Scripts.Workshop.TopMenuBar
{
	public partial class InsertMenu : PopupMenu
	{
		private PopupMenu PartsMenu = null!;
		private PopupMenu UiMenu = null!;
		private PopupMenu GameplayMenu = null!;
		private PopupMenu LightingMenu = null!;
		private PopupMenu ScriptingMenu = null!;

		public override void _Ready()
		{
			SubmenuPopupDelay = 0;

			var menu = GD.Load<PackedScene>("res://Assets/Prefabs/popUpMenu.tscn");

			AddItem("Building");
			AddItem("UI");
			AddItem("Gameplay");
			AddItem("Lighting");
			AddItem("Scripting");


			var partpop = menu.Instantiate<PopupMenu>();
			partpop.Name = "Building";
			PartsMenu = partpop;
			PartsMenu.AddItem("Part");
			PartsMenu.AddItem("Mesh");
			PartsMenu.AddItem("Folder");
			PartsMenu.AddItem("Model");
			PartsMenu.AddItem("Npc");
			PartsMenu.IndexPressed += OnPartsPressed;
			AddChild(PartsMenu);
			SetItemSubmenu(0, "Building");

			var uipop = menu.Instantiate<PopupMenu>();
			uipop.Name = "UI";
			UiMenu = uipop;
			UiMenu.AddItem("Button");
			UiMenu.AddItem("Box");
			UiMenu.AddItem("TextLabel");
			UiMenu.AddItem("ImageLabel");

			UiMenu.AddItem("HBox");
			UiMenu.AddItem("VBox");

			UiMenu.AddItem("InputBox");

			UiMenu.IndexPressed += OnUIPressed;
			AddChild(UiMenu);
			SetItemSubmenu(1, "UI");

			var gppop = menu.Instantiate<PopupMenu>();
			gppop.Name = "Gameplay";
			GameplayMenu = gppop;
			GameplayMenu.AddItem("SpawnPoint");
			GameplayMenu.AddItem("CheckPoint");
			GameplayMenu.AddItem("AudioPlayer");

			GameplayMenu.IndexPressed += OnUIPressed;
			AddChild(GameplayMenu);
			SetItemSubmenu(2, "Gameplay");

			var lightingppop = menu.Instantiate<PopupMenu>();
			lightingppop.Name = "Lighting";
			LightingMenu = lightingppop;
			LightingMenu.AddItem("Sun");
			LightingMenu.AddItem("PointLight");

			LightingMenu.IndexPressed += OnLightPressed;
			AddChild(LightingMenu);
			SetItemSubmenu(3, "Lighting");

			var scriptingpop = menu.Instantiate<PopupMenu>();
			scriptingpop.Name = "Scripting";
			ScriptingMenu = scriptingpop;
			ScriptingMenu.AddItem("LocalScript");
			ScriptingMenu.AddItem("Script");

			ScriptingMenu.IndexPressed += OnScriptingPressed;
			AddChild(ScriptingMenu);
			SetItemSubmenu(4, "Scripting");
		}

		private static void HandleInstancing(string instanceType)
		{
			var instance = GD.Load<PackedScene>($"res://Assets/Prefabs/Datamodels/{instanceType}.tscn").Instantiate<Instance>();

			if (instance is DynamicInstance dynamicInstance)
			{
				Game.Singleton.GetNode("Workspace").AddChild(instance, true);
				Explorer.Singleton.BuildItem(instance, Explorer.TreeItemStore[Game.Singleton.GetNode<Instance>("Workspace")]);

				MainCamera.Select(dynamicInstance);
			}

			if (instance is UiInstance uiInstance)
			{
				Game.Singleton.GetNode("PlayerGui").AddChild(uiInstance, true);
				Explorer.Singleton.BuildItem(uiInstance, Explorer.TreeItemStore[Game.Singleton.GetNode<Instance>("PlayerGui")]);

				Gizmo2D.Singleton.SetInstance(uiInstance);
			}

			if (instance is LocalScript localScript)
			{
				Game.Singleton.GetNode("LocalScripts").AddChild(localScript, true);
				Explorer.Singleton.BuildItem(localScript, Explorer.TreeItemStore[Game.Singleton.GetNode<Instance>("LocalScripts")]);
			}

			if (instance is Common.Datamodels.Script script)
			{
				Game.Singleton.GetNode("Scripts").AddChild(script, true);
				Explorer.Singleton.BuildItem(script, Explorer.TreeItemStore[Game.Singleton.GetNode<Instance>("Scripts")]);
			}

		}

		private void OnLightPressed(long idx)
		{
			string item = LightingMenu.GetItemText((int)idx);

            HandleInstancing(item);
		}

		private void OnPartsPressed(long idx)
		{
			string item = PartsMenu.GetItemText((int)idx);

            HandleInstancing(item);
		}

		private void OnUIPressed(long idx)
		{
			string item = UiMenu.GetItemText((int)idx);

            HandleInstancing(item);
		}

		private void OnScriptingPressed(long idx)
		{
			string item = ScriptingMenu.GetItemText((int)idx);

            HandleInstancing(item);
		}
	}
}