using System;
using Godot;
using Godot.Collections;

namespace Kubeo.Scripts.Common.Datamodels
{
    public partial class Box : UiInstance
    {
        public Color Color
        {
            get => (Instance.GetThemeStylebox("panel") as StyleBoxFlat)!.BgColor;
            set => (Instance.GetThemeStylebox("panel") as StyleBoxFlat)!.BgColor = value;
        }

        public float CornerRadius
        {
            get => (Instance.GetThemeStylebox("panel") as StyleBoxFlat)!.CornerRadiusBottomLeft;
            set
            {
                (Instance.GetThemeStylebox("panel") as StyleBoxFlat)!.CornerRadiusBottomLeft = (int)Math.Round(value);
                (Instance.GetThemeStylebox("panel") as StyleBoxFlat)!.CornerRadiusBottomRight = (int)Math.Round(value);
                (Instance.GetThemeStylebox("panel") as StyleBoxFlat)!.CornerRadiusTopLeft = (int)Math.Round(value);
                (Instance.GetThemeStylebox("panel") as StyleBoxFlat)!.CornerRadiusTopRight = (int)Math.Round(value);
            }
        }

        public override Dictionary Serialize()
        {
            var dic = base.Serialize();

            dic.Add("Color", new Godot.Collections.Array() { Color.R, Color.G, Color.B, Color.A });
            dic.Add("CornerRadius", CornerRadius);
            
            return dic;
        }

        public override void Deserialize(Dictionary instanceInfo)
        {
            if (instanceInfo.TryGetValue("Color", out Variant colorVar))
            {
                var arr = colorVar.AsGodotArray();
                Color = new(arr[0].As<float>(), arr[1].As<float>(), arr[2].As<float>(), arr[3].As<float>());
            }

            if (instanceInfo.TryGetValue("CornerRadius", out Variant cornerRadius))
            {
                CornerRadius = cornerRadius.As<float>();
            }
        }

        public Box()
        {
            Properties.Add("Color", new ExposedProperty(() => Color, value => Color = (Color)value, PropertyValueType.Color, "Design"));
            Properties.Add("CornerRadius", new ExposedProperty(() => CornerRadius, value => CornerRadius = (float)value, PropertyValueType.Float, "Design"));
        }
    }
}