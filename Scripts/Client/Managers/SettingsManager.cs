using Godot;
using Kubeo.Scripts.Common.Buckets;

namespace Kubeo.Scripts.Client.Managers
{
    public sealed partial class SettingsManager : Control
    {
        public static SettingsManager Singleton { get; private set; } = null!;

        [Export]
        public required CheckBox ShadowsCheckbox, FullscreenCheckbox, SimplifiedCloudsCheckbox, AntiAliasingCheckbox, OpenGLCheckbox;

        [Export]
        TouchScreenButton touchScreenButton = null!;

        private const string PavilionLocation = @"C:\Users\P A V I L I O N\AppData\Roaming\Godot\app_userdata\Kubeo Installer\installed\client\";

        public override void _Ready()
        {
            Singleton = this;

            // we need to load settings

            SimplifiedCloudsCheckbox.Toggled += (toggle_mode) =>
            {
                Common.Datamodels.Environment.Singleton.SimplifiedClouds = toggle_mode;
            };

            ShadowsCheckbox.Toggled += (toggle_mode) =>
            {
                RenderBucket.Singleton.CubeMultiMesh.CastShadow = toggle_mode ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
            };

            FullscreenCheckbox.Toggled += (toggle_mode) =>
            {
                if (DisplayServer.WindowGetMode() == DisplayServer.WindowMode.ExclusiveFullscreen)
                {
                    DisplayServer.WindowSetMode(DisplayServer.WindowMode.Maximized);
                    return;
                }

                DisplayServer.WindowSetMode(DisplayServer.WindowMode.ExclusiveFullscreen);
            };

            AntiAliasingCheckbox.Toggled += (toggle_mode) =>
            {
                GetViewport().Msaa3D = !toggle_mode ? Viewport.Msaa.Disabled : Viewport.Msaa.Msaa4X;
            };

            {
                string location = OS.GetExecutablePath().GetBaseDir();

                string str = "[rendering]\nrenderer/rendering_method=\"gl_compatibility\"";

                OpenGLCheckbox.Toggled += (toggle_mode) =>
                {
                    if (OS.HasFeature("editor"))
                    {
                        location = PavilionLocation;
                    }

                    string path = System.IO.Path.Combine(location, "override.cfg");

                    using var file = FileAccess.Open(path, FileAccess.ModeFlags.Write);

                    if (toggle_mode)
                        file.StoreString(str);
                    else
                        file.StoreString(string.Empty); // clears if unchecked
                };
            }


            touchScreenButton.Pressed += () => Trigger();
        }

        public void Trigger()
            => Visible = !Visible;
    }
}