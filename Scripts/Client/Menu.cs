using Godot;
using Kubeo.Scripts.Client.Managers;

namespace Kubeo.Scripts.Client
{
    public sealed partial class Menu : Control
    {
        public static Menu Singleton { get; private set; } = null!;

        public override void _Ready()
        {
            Singleton = this;

            GetNode<TouchScreenButton>("Panel/VBoxContainer/Leave/TouchScreenButton").Pressed += () => GetTree().Quit();

            GetNode<TouchScreenButton>("Panel/VBoxContainer/Respawn/TouchScreenButton").Pressed += () =>
            {
                GameClient.Singleton.LocalPlayer.Health = 0;
                Trigger();
                ReleaseFocus();
                return;
            };

            GetNode<TouchScreenButton>("Panel/VBoxContainer/Settings/TouchScreenButton").Pressed += () =>
            {
                SettingsManager.Singleton.Trigger();
                Trigger();
                ReleaseFocus();
                return;
            };
        }

        public void Trigger()
        {
            Visible = !Visible;
        }

        public override void _UnhandledInput(InputEvent @event)
        {
            if (Input.IsActionJustReleased("WEscape"))
            {
                Trigger();
            }
        }
    }
}