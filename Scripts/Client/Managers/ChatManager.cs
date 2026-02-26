using Godot;
using System;
using System.Collections.Generic;

namespace Kubeo.Scripts.Client.Managers
{
    public sealed partial class ChatManager : Control
    {

        public static ChatManager Singleton { get; private set; } = null!;

        public bool IsChatting { get; private set; } = false;

        [Export]
        public required Button SendMessage, ToggleEmojiBoard;

        [Export]
        public LineEdit MessageInput = null!;

        [Export]
        public RichTextLabel Content = null!;

        [Export]
        Control EmojiBoard = null!;

        public static readonly Dictionary<string, string> EmojiMap = new()
        {
            { ":smile:", "res://Assets/Icons/Emojis/1.png" },
            { ":nerd:", "res://Assets/Icons/Emojis/2.png" },
            { ":starry:", "res://Assets/Icons/Emojis/3.png" },
            { ":cool:", "res://Assets/Icons/Emojis/4.png" },
            { ":meh:", "res://Assets/Icons/Emojis/5.png" },
            // add more
        };


        public override void _Ready()
        {
            Singleton = this;

            SendMessage.Pressed += () => OnMessageSendRequest(MessageInput.Text);
            MessageInput.TextSubmitted += OnMessageSendRequest;

            MessageInput.FocusEntered += () => IsChatting = true;
            MessageInput.FocusExited += () => IsChatting = false;

            ToggleEmojiBoard.Pressed += () =>
            {
                EmojiBoard.Visible = !EmojiBoard.Visible; 
            };
        }

        public void Trigger() =>
            Visible = !Visible;



        private void OnMessageSendRequest(string newText)
        {
            MessageInput.ReleaseFocus();
            SendMessage.ReleaseFocus();

            MessageInput.Clear();

            if (string.IsNullOrWhiteSpace(newText))
            {
                return;
            }

            

            GameClient.Singleton.RpcId(1, "ChatSend", newText);
        }
    }
}