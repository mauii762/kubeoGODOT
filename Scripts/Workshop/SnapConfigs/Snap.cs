using Gizmo3DPlugin;
using Godot;

namespace Kubeo.Scripts.Workshop.SnapConfigs
{

    public partial class Snap : HBoxContainer
    {
        public enum SnapType
        {
            Move,
            Scale,
            Rotation
        }

        SpinBox ValueBox;
        CheckBox EnabledValue;

        [Export]
        public SnapType snapType = SnapType.Move;

        public override void _Ready()
        {
            ValueBox = GetNode<SpinBox>("SpinBox");
            EnabledValue = GetNode<CheckBox>("CheckBox");

            EnabledValue.Toggled += (to) =>
            {
                Gizmo3D.Singleton.Snapping = to;
                ValueBox.Editable = to;
            };
            
            ValueBox.ValueChanged += (to) =>
            {
                switch (snapType)
                {
                    case SnapType.Move:
                        {
                            Gizmo3D.Singleton.TranslateSnap = (float)to;
                            break;
                        }

                    case SnapType.Scale:
                        {
                            Gizmo3D.Singleton.ScaleSnap = (float)to;
                            break;
                        }

                    case SnapType.Rotation:
                        {
                            Gizmo3D.Singleton.RotateSnap = (float)to;
                            break;
                        }
                }
            };
        }
    }
}