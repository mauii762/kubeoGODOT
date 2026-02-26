using Godot;
using Godot.Collections;
using Kubeo.Scripts.Client;
using Kubeo.Scripts.Server;
using Kubeo.Scripts.Workshop;
using Kubeo.Scripts.Workshop.Gizmos;

namespace Kubeo.Scripts.Common.Datamodels
{
    public partial class UiInstance : Instance
    {
        [Export]
        public Control Instance = null!;

        private bool isWorkshop = false;

        public Vector2 RectPosition
        {
            get => Instance.GlobalPosition;
            set
            {
                Instance.GlobalPosition = value;
                RaisePropertyChanged(nameof(RectPosition));
            }
        }

        public Vector2 RectSize
        {
            get => Instance.Size;
            set
            {
                Instance.Size = value;
                RaisePropertyChanged(nameof(RectSize));
            }
        }

        public new float Rotation
        {
            get => Instance.RotationDegrees;
            set
            {
                Instance.RotationDegrees = value;
                RaisePropertyChanged(nameof(Rotation));
            }
        }

        public UiInstance()
        {
            Properties.Add("RectPosition", new ExposedProperty(() => RectPosition, value => RectPosition = (Vector2)value, PropertyValueType.Vec2, "Transform", instance: this));
            Properties.Add("RectSize", new ExposedProperty(() => RectSize, value => RectSize = (Vector2)value, PropertyValueType.Vec2, "Transform", instance: this));
            Properties.Add("Rotation", new ExposedProperty(() => Rotation, value => Rotation = (float)value, PropertyValueType.Float, "Transform", instance: this));
        }

        private void OnGuiInput(InputEvent inputEvent)
        {
            if (!isWorkshop) return;
            if (inputEvent is InputEventMouseButton inputEventMouseButton)
            {
                if (inputEventMouseButton.Pressed && inputEventMouseButton.ButtonIndex == MouseButton.Left && GameClient.Singleton == null && GameServer.Singleton == null)
                {
                    Explorer.Singleton.HandleSelection(this);
                    Gizmo2D.Singleton.SetInstance(this);
                    GetViewport().SetInputAsHandled();
                }
            }
        }

        public override void Deserialize(Dictionary instanceInfo)
        {
            if (instanceInfo.TryGetValue("RectPosition", out Variant vec2ArrayPos))
            {
                RectPosition = new(vec2ArrayPos.AsGodotArray()[0].AsInt64(), vec2ArrayPos.AsGodotArray()[1].AsInt64());
            }

            if (instanceInfo.TryGetValue("RectSize", out Variant vec2ArraySize))
            {
                RectSize = new(vec2ArraySize.AsGodotArray()[0].AsInt64(), vec2ArraySize.AsGodotArray()[1].AsInt64());
            }

            if (instanceInfo.TryGetValue("Rotation", out Variant rotationFloat))
            {
                Rotation = rotationFloat.AsInt64();
            }
        }

        public override Dictionary Serialize()
        {
            var dic = base.Serialize();
            dic.Add("RectPosition", new Array() { RectPosition.X, RectPosition.Y });
            dic.Add("RectSize", new Array() { RectSize.X, RectSize.Y });
            dic.Add("Rotation", Rotation);
            return dic;
        }



        public override void _Ready()
        {
            if (GameClient.Singleton == null && GameServer.Singleton == null)
                isWorkshop = true;
            
            ChildEnteredTree += node =>
            {
                if (node is UiInstance uiInstance)
                {
                    uiInstance.Instance.GetParent().RemoveChild(uiInstance.Instance);
                    Instance.AddChild(uiInstance.Instance);
                }
            };
            Instance.GuiInput += OnGuiInput;

            RemoveChild(Instance);
            PlayerGui.Singleton.Holder?.AddChild(Instance);

            
        }

    }
}