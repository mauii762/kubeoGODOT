using Godot;
using Kubeo.Scripts.Client.Managers;

namespace Kubeo.Scripts.Client
{
    public sealed partial class TopButtons : Control
    {
        public override void _Ready()
        {
            GetNode<TouchScreenButton>("HBoxContainer/Settings/Button").Pressed += () => Menu.Singleton.Trigger();
            GetNode<TouchScreenButton>("HBoxContainer/Chat/Button").Pressed += () => ChatManager.Singleton.Trigger();
        }

    }
}