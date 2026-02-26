using Godot;
using Godot.Collections;
using Kubeo.Scripts.Common.Datamodels;

namespace Kubeo.Scripts.Client.Managers
{
    public sealed partial class InventoryManager : Node
    {
        public static InventoryManager Singleton { get; set; } = null!;

        private readonly Dictionary<int, MeshInstance3D> Tools = [];

        [Export]
        PackedScene InventoryToolItemScene = null!;

        public override void _Ready()
        {
            Singleton = this;
        }

        public void BuildTool(int toolId, MeshInstance3D tool)
        {
            InventoryToolItem btn = InventoryToolItemScene.Instantiate<InventoryToolItem>();

            Tools.Add(toolId, tool);
            AddChild(btn);

            btn.Set(Tools.Count, tool);

            GameClient.Singleton.LocalPlayer.EquippedTool = toolId;
        }
    }
}