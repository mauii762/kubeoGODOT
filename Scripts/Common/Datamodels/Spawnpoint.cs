using Godot;
using Kubeo.Scripts.Client;
using Kubeo.Scripts.Server;
using System;

namespace Kubeo.Scripts.Common.Datamodels
{
    public sealed partial class Spawnpoint : DynamicInstance
    {
        public override void _Ready()
        {
            if (GameClient.Singleton != null || GameServer.Singleton != null)
            {
                GetNodeOrNull("Spawnpoint/CollisionShape3D")?.QueueFree();
            }
        }
    }
}