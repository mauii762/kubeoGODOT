using Godot;

namespace Kubeo.Scripts.Common.Datamodels
{
    public sealed partial class TextLabel : UiInstance
    {
        public string Text
        {
            get => (Instance as Label)!.Text;
            set
            {
                (Instance as Label)!.Text = value;
            }
        }

        private FontEnums.Fonts PrivateFont = FontEnums.Fonts.Montserrat;
        private FontEnums.FontWeight PrivateFontWeight = FontEnums.FontWeight.Medium;

        public FontEnums.FontWeight FontWeight
        {
            get => PrivateFontWeight;
            set
            {
                PrivateFontWeight = value;
                UpdateFont();
            }
        }

        public FontEnums.Fonts Font
        {
            get => PrivateFont;
            set
            {
                PrivateFont = value;
                UpdateFont();
            }
        }

        private void UpdateFont()
        {
            var label = (Instance as Label)!;
            FontVariation fontVariation = new()
            {
                BaseFont = GD.Load<Font>($"res://Assets/Fonts/DatamodelFonts/{PrivateFont}.ttf"),
                VariationOpentype = new()
                {
                    { TextServerManager.GetPrimaryInterface().NameToTag("wght"), (float)FontWeight }
                }
            };

            label.AddThemeFontOverride("font", fontVariation);
        }

        public bool Centered
        {
            get => (Instance as Label)!.HorizontalAlignment == HorizontalAlignment.Center;
            set => (Instance as Label)!.HorizontalAlignment = value ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        }

        public Color TextColor
        {
            get => (Color)(Instance as Label)!.Get("theme_override_colors/font_color");
            set => (Instance as Label)!.Set("theme_override_colors/font_color", value);
        }

        public TextLabel()
        {
            Properties.Add("Text", new ExposedProperty(() => Text, value => Text = (string)value, PropertyValueType.Text, "Text"));
            Properties.Add("Centered", new ExposedProperty(() => Centered, value => Centered = (bool)value, PropertyValueType.Boolean, "Text"));
            Properties.Add("TextColor", new ExposedProperty(() => TextColor, value => TextColor = (Color)value, PropertyValueType.Color, "Text"));

            Properties.Add("Font", new ExposedProperty(() => Font,
            value =>
            {
                if (!System.Enum.TryParse(value.ToString(), out FontEnums.Fonts partShape))
                {
                    GD.Print("Illegal lookup");
                    return;
                }

                Font = partShape;
            }
            , PropertyValueType.Options, "Text",
            enumOptions: ["Montserrat", "OpenSans", "NotoSans", "Roboto", "Inter", "Merriweather", "CrimsonText", "RobotoMono", "QuickSand"]));
            
            Properties.Add("FontWeight", new ExposedProperty(() => FontWeight,
			value =>
			{
				if (!System.Enum.TryParse(value.ToString(), out FontEnums.FontWeight partShape))
				{
					GD.Print("Illegal lookup");
					return;
				}

				FontWeight = partShape;
			}
			, PropertyValueType.Options, "Text",
			enumOptions: ["Thin", "ExtraLight", "Light", "Regular", "Medium", "Semibold", "Bold", "ExtraBold", "Black"]));
        }
    }
}