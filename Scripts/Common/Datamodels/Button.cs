using Godot;

namespace Kubeo.Scripts.Common.Datamodels
{
    public sealed partial class Button : UiInstance
    {
        public string Text
        {
            get => (Instance as Godot.Button)!.Text;
            set => (Instance as Godot.Button)!.Text = value;
        }

        public Color TextColor
        {
            get => (Color)(Instance as Godot.Button)!.Get("theme_override_colors/font_color");
            set => (Instance as Godot.Button)!.Set("theme_override_colors/font_color", value);
        }

        public Color BgColor
        {
            get => (Instance.GetThemeStylebox("normal") as StyleBoxFlat)!.BgColor;
            set => (Instance.GetThemeStylebox("normal") as StyleBoxFlat)!.BgColor = value;
        }

        public Button()
        {
            Properties.Add("Text", new ExposedProperty(() => Text, value => Text = (string)value, PropertyValueType.Text, "Button"));

            Properties.Add("TextColor", new ExposedProperty(() => TextColor, value => TextColor = (Color)value, PropertyValueType.Color, "Button"));
            Properties.Add("BgColor", new ExposedProperty(() => BgColor, value => BgColor = (Color)value, PropertyValueType.Color, "Button"));
        }
    }
}