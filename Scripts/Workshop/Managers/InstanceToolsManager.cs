using Gizmo3DPlugin;
using Godot;
using Kubeo.Scripts.Common.Datamodels;
using Kubeo.Scripts.Workshop.Camera;
using System;

namespace Kubeo.Scripts.Workshop.Managers
{
    public sealed partial class InstanceToolsManager : Node
    {
        [Export]
        public required Godot.Button AnchorButton, ColorButton, MaterialButton, LockButton;

        public static InstanceToolsManager Singleton { get; private set; } = null!;

        [Export]
        Texture2D LockTexture = null!;

        public override void _Ready()
        {
            Singleton = this;

            AnchorButton.Pressed += HandleAnchor;
            ColorButton.Pressed += HandleColor;
            MaterialButton.Pressed += HandleMaterial;
            LockButton.Pressed += HandleLock;
        }

        public void UpdateButtonState(bool state = false)
        {
            AnchorButton.Disabled = state;
            ColorButton.Disabled = state;
            MaterialButton.Disabled = state;
            LockButton.Disabled = state;
        }

        private void HandleAnchor()
        {
            var selections = Gizmo3D.Singleton.GetSelected();

            foreach ((DynamicInstance dynamicInstance, _) in selections)
            {

            }
        }

        private void HandleColor()
        {

        }

        private void HandleMaterial()
        {

        }

        private void HandleLock()
        {
            var selections = Gizmo3D.Singleton.GetSelected();

            foreach ((DynamicInstance dynamicInstance, _) in selections)
            {
                var treeItem = Explorer.TreeItemStore[dynamicInstance];

                bool isLocked = MainCamera.ExludedInstances.Contains(dynamicInstance.rigidBody3D.GetRid());

                if (isLocked)
                {
                    UnlockItem(treeItem, dynamicInstance);
                }
                else
                {
                    treeItem.AddButton(0, LockTexture, 1);
                    MainCamera.ExludedInstances.Add(dynamicInstance.rigidBody3D.GetRid());
                }
            }
        }

        public static void UnlockItem(TreeItem treeItem, DynamicInstance dynamicInstance)
        {
            treeItem.EraseButton(0, 0);
            MainCamera.ExludedInstances.Remove(dynamicInstance.rigidBody3D.GetRid());
        }
    }
}