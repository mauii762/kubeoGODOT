using System;
using Gizmo3DPlugin;
using Godot;
using Kubeo.Scripts.Common;
using Kubeo.Scripts.Common.Datamodels;
using Kubeo.Scripts.Workshop.Gizmos;
using Kubeo.Scripts.Workshop.Managers;

namespace Kubeo.Scripts.Workshop.Camera
{
    public partial class MainCamera : Camera3D
    {
        public readonly static Godot.Collections.Array<Rid> ExludedInstances = [];

        public float MinimumSpeed = 0.03f;
        public float MaximumSpeed = 4.0f;
        private double Acceleration = 0.1f;
        private float MouseSensitivity = 0.002f;
        private float PanSensitivity = 0.055f;

        public float TargetSpeed = 0.1f;

        private Vector3 Velocity = Vector3.Zero;
        public bool InUse = false;
        private bool Panning = false;

        public bool ForcedPass = false;

        public bool IsBusyInOtherWindow = false;

        private float _yaw = 0f;
        private float _pitch = 0f;

        public static MainCamera Singleton { get; private set; } = null!;

        public override void _Ready()
        {
            Singleton = this;

            // Enable low processor mode
            ProjectSettings.SetSetting("application/run/low_processor_mode", true);
        }

        public override void _Process(double delta)
        {
            if (IsBusyInOtherWindow) return;
            var focusedControl = GetViewport().GuiGetFocusOwner();
            bool uiHasFocus = focusedControl != null && (focusedControl is LineEdit or TextEdit or SpinBox or CodeEdit);

            Vector3 direction = Vector3.Zero;

            InUse = Input.IsActionPressed("WRightMouseButton");

            if (!uiHasFocus && !Input.IsActionPressed("WCtrl"))
            {
                if (Input.IsActionPressed("WCameraForward")) direction.Z -= 1;
                if (Input.IsActionPressed("WCameraBackward")) direction.Z += 1;
                if (Input.IsActionPressed("WCameraLeft")) direction.X -= 1;
                if (Input.IsActionPressed("WCameraRight")) direction.X += 1;
                if (Input.IsActionPressed("WCameraUp")) direction.Y += 1;
                if (Input.IsActionPressed("WCameraDown")) direction.Y -= 1;
            }

            direction = (Transform.Basis * direction).Normalized();

            Velocity = Velocity.Lerp(direction * TargetSpeed, (float)Acceleration);
            Position += Velocity;
        }

        public override void _UnhandledInput(InputEvent inputEvent)
        {
            if (ForcedPass) return;
            HandleShortcuts();
            if (Input.IsActionPressed("WCtrl")) return;
            if (inputEvent is InputEventMouseButton inputEventMouseButton)
            {
                if (inputEventMouseButton.ButtonIndex == MouseButton.Right)
                {
                    InUse = inputEventMouseButton.Pressed;

                    if (InUse)
                    {
                        Input.MouseMode = Input.MouseModeEnum.Captured;
                    }
                    else
                    {
                        Input.MouseMode = Input.MouseModeEnum.Visible;
                    }
                }

                if (inputEventMouseButton.ButtonIndex == MouseButton.Middle)
                {
                    Panning = inputEventMouseButton.Pressed;

                    if (Panning)
                        Input.SetDefaultCursorShape(Input.CursorShape.Drag);
                    else
                        Input.SetDefaultCursorShape(Input.CursorShape.Arrow);
                }


                if (inputEventMouseButton.ButtonIndex == MouseButton.Left &&
                    inputEventMouseButton.IsReleased() &&
                    !Gizmo3D.Singleton.Editing)
                {
                    if (Gizmo2D.Singleton.SelectedInstance != null && Gizmo2D.Singleton.Editing)
                    {
                        return;
                    }

                    var guiUnderMouse = GetViewport().GuiGetHoveredControl();

                    if (guiUnderMouse != null)
                    {
                        return;
                    }

                    var physicsDirectSpaceState3d = GetWorld3D().DirectSpaceState;
                    var currentCamera = GetViewport().GetCamera3D();
                    var mousePos = GetViewport().GetMousePosition();

                    var origin = currentCamera.ProjectRayOrigin(mousePos);
                    var end = origin + currentCamera.ProjectRayNormal(mousePos) * 1000;
                    var query = PhysicsRayQueryParameters3D.Create(origin, end, exclude: ExludedInstances);
                    var result = physicsDirectSpaceState3d.IntersectRay(query);

                    if (result.Count > 0)
                    {
                        if (!Input.IsActionPressed("WShift"))
                        {
                            Gizmo3D.Singleton.ClearSelection();
                        }

                        Select(result["collider"].As<Node>().GetParent<DynamicInstance>());

                    }
                    else
                    {
                        Gizmo2D.Singleton.ClearSelection();
                        Select(null);
                    }
                }



                if (inputEventMouseButton.ButtonIndex == MouseButton.WheelUp && inputEventMouseButton.IsReleased())
                {
                    TargetSpeed = Math.Clamp(TargetSpeed * 1.2f, MinimumSpeed, MaximumSpeed);
                }

                if (inputEventMouseButton.ButtonIndex == MouseButton.WheelDown && inputEventMouseButton.IsReleased())
                {
                    TargetSpeed = Math.Clamp(TargetSpeed / 1.2f, MinimumSpeed, MaximumSpeed);
                }
            }

            if (inputEvent is InputEventMouseMotion motion)
            {
                if (InUse)
                {
                    _yaw -= motion.Relative.X * MouseSensitivity;
                    _pitch -= motion.Relative.Y * MouseSensitivity;

                    _pitch = Mathf.Clamp(_pitch, -Mathf.Pi / 2, Mathf.Pi / 2);

                    Rotation = new Vector3(_pitch, _yaw, 0f);
                }

                if (Panning)
                {
                    Vector3 pan = (-Transform.Basis.X * motion.Relative.X + Transform.Basis.Y * motion.Relative.Y) * PanSensitivity * TargetSpeed;
                    Position += pan;
                }
            }

        }

        public static void Select(DynamicInstance? dynamicInstance)
        {
            if (dynamicInstance == null)
            {
                InstanceToolsManager.Singleton.UpdateButtonState(true);
                Explorer.Singleton.HandleSelection(null);
                return;
            }

            Gizmo2D.Singleton.ClearSelection();
            InstanceToolsManager.Singleton.UpdateButtonState(); 
            Explorer.Singleton.HandleSelection(dynamicInstance);
        }

        public static void HandleShortcuts()
        {
            if (Input.IsActionJustReleased("WDelete"))
            {
                foreach ((DynamicInstance dynamicInstance, _) in new System.Collections.Generic.Dictionary<DynamicInstance, Gizmo3D.SelectedItem>(Gizmo3D.Singleton.GetSelected()))
                {
                    dynamicInstance.Destroy();
                }
            }

            if (Input.IsActionJustPressed("KWDuplicate"))
            {
                var selections = new System.Collections.Generic.Dictionary<DynamicInstance, Gizmo3D.SelectedItem>(Gizmo3D.Singleton.GetSelected());

                Gizmo3D.Singleton.ClearSelection();
                foreach ((DynamicInstance dynamicInstance, _) in selections)
                {
                    var item = Importer.ProcessObject(dynamicInstance.GetParent(), dynamicInstance.Serialize());

                    if (item == null)
                        return;

                    Explorer.Singleton.BuildItem(item, Explorer.TreeItemStore[dynamicInstance.GetParent<Instance>()]);

                    if (item is DynamicInstance dynamicInstance1)
                    {
                        Select(dynamicInstance1);
                    }

                }
            }
        }
    }
}