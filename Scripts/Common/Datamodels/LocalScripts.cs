using Godot;
using Kubeo.Scripts.Client;
using Kubeo.Scripts.Server;

namespace Kubeo.Scripts.Common.Datamodels
{
    public sealed partial class LocalScripts : Service
    {
        public override void _Ready()
        {
            if (GameServer.Singleton != null && GameClient.Singleton == null)
            {
                QueueFree();
            }
        }
    }
}