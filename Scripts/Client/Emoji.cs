using System.Threading.Tasks;
using Godot;
using Kubeo.Scripts.Client.Managers;

namespace Kubeo.Scripts.Client
{
    public sealed partial class Emoji : TextureRect
    {
        [Export]
        int EmojiId = -1;

        [Export]
        string EmojiName = string.Empty;

        private const string EmojiBase = "res://Assets/Icons/Emojis/";

        public override void _GuiInput(InputEvent @event)
        {
            if (@event is InputEventMouseButton inputEventMouseButton)
            {
                if (inputEventMouseButton.ButtonIndex == MouseButton.Left && inputEventMouseButton.Pressed)
                {
                    //ChatManager.Singleton.MessageInput.GrabFocus();
                    ChatManager.Singleton.MessageInput.Text += $":{EmojiName}:";
                }
            }
        }
    }
}