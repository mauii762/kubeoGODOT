using Godot;
using Godot.Collections;
using System;

namespace Kubeo.Scripts.Common
{
    public sealed partial class SettingsManager : Node
    {
        public static SettingsManager Singleton { get; private set; } = null!;

        private Dictionary<string, string> LoadedSettings = [];

        public override void _Ready()
        {
            Singleton = this;

            if (FileAccess.FileExists("user://settings.json"))
            {
                return;
            }

            using var settingsFile = FileAccess.Open("user://settings.json", FileAccess.ModeFlags.Write);
            if (settingsFile == null)
            {
                GD.PushError("Failed to create the settings file!");
                return;
            }
        }

        
    }
}