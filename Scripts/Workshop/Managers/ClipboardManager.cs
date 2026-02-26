using System.Collections.Generic;
using Gizmo3DPlugin;
using Godot;
using Kubeo.Scripts.Common;
using Kubeo.Scripts.Common.Datamodels;
using Kubeo.Scripts.Workshop.Camera;
using static Gizmo3DPlugin.Gizmo3D;

namespace Kubeo.Scripts.Workshop.Managers
{
    public sealed partial class ClipboardManager : Node
    {
        [Export]
        Godot.Button copyButton = null!;

        [Export]
        Godot.Button pasteButton = null!;

        public static ClipboardManager Singleton { get; set; } = null!;

        private readonly List<Godot.Collections.Dictionary> LastCopied = [];

        public override void _Ready()
        {
            Singleton = this;
            copyButton.Pressed += OnCopyRequested;
            pasteButton.Pressed += OnPasteRequested;
        }

        public void UpdateState(bool to)
        {
            copyButton.Disabled = to;
        }

        public void OnCopyRequested()
        {
            LastCopied.Clear();

            foreach ((DynamicInstance instance, _) in Gizmo3D.Singleton.GetSelected())
            {
                LastCopied.Add(instance.Serialize());
            }

            copyButton.ReleaseFocus();
        }

        public void OnPasteRequested()
        {
            pasteButton.ReleaseFocus();
            if (LastCopied.Count > 0)
            {
                foreach (Godot.Collections.Dictionary instanceSerialization in LastCopied)
                {
                    var item = Importer.ProcessObject(Game.Singleton.GetNode("Workspace"), instanceSerialization)!;
                    Explorer.Singleton.BuildItem(item, Explorer.TreeItemStore[Game.Singleton.GetNode<Instance>("Workspace")]);
                    if (item is DynamicInstance dynamicInstance)
                        MainCamera.Select(dynamicInstance);
                    
                    
                }
            }
        }
    }
}