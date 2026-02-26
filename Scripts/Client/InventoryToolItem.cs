using System;
using Godot;

namespace Kubeo.Scripts.Client
{
    public sealed partial class InventoryToolItem : Button
    {
        [Export]
        Label Index = null!;

        private bool isEquipped = false;

        public void Set(int idx, MeshInstance3D toolMesh)
        {
            Index.Text = idx.ToString();

            Pressed += () =>
            {
                isEquipped = !isEquipped;
                toolMesh.Visible = isEquipped;
            };
        }
    }
}