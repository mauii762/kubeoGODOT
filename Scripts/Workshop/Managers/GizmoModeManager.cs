using Gizmo3DPlugin;
using Godot;
using System;

namespace Kubeo.Scripts.Workshop.Managers
{
    public sealed partial class GizmoModeManager : Node
    {
        public override void _Ready()
        {
            GetNode<Button>("Select").Pressed += () =>
            {
                Gizmo3D.Singleton.Mode = Gizmo3D.ToolMode.All;
            };

            GetNode<Button>("Move").Pressed += () =>
            {
                Gizmo3D.Singleton.Mode = Gizmo3D.ToolMode.Move;
            };

            GetNode<Button>("Scale").Pressed += () =>
            {
                Gizmo3D.Singleton.Mode = Gizmo3D.ToolMode.Scale;
            };

            GetNode<Button>("Rotate").Pressed += () =>
            {
                Gizmo3D.Singleton.Mode = Gizmo3D.ToolMode.Rotate;
            };

            GetNode<Button>("Snap").Pressed += () =>
            {
                GetNode<Control>("Snap/Panel").Visible = !GetNode<Control>("Snap/Panel").Visible;
            };
        }
    }
}