using System;
//using DiscordRPC;
using Godot;

namespace Kubeo.Scripts.Common
{
    internal sealed class ActivityManager : IDisposable
    {
        private const string DISCORD_APP_ID = "";
        //private static DiscordRpcClient DiscordClient = null!;

        public ActivityManager()
        {
            if (OS.GetName() != "Windows" && OS.GetName() != "macOS")
            {
                return;
            }

            // DiscordClient was removed as it was not AOT friendly.
        }

        void IDisposable.Dispose()
        {
            //DiscordClient?.Dispose();
        }
    }
}