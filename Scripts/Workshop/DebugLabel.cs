using System;
using Godot;

namespace Kubeo.Scripts.Workshop
{
    public sealed partial class DebugLabel : Label
    {
        public static DebugLabel Singleton { get; set; } = null!;
        public string doingWhat = "Idle";

        public override void _EnterTree()
        {
            Singleton = this;
        }

        public void Timeout()
        {
            Text = $"Version: {ProjectSettings.GetSetting("application/config/version")} | {Math.Round(Engine.GetFramesPerSecond(), 1)} FPS | {Engine.GetVersionInfo()["string"]} | {doingWhat}";
        }
    }
}