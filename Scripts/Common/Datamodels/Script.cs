using Godot;
using Godot.Collections;
using Kubeo.Scripts.Server;

namespace Kubeo.Scripts.Common.Datamodels
{
    public sealed partial class Script : BaseScript
    {
        public override void _Ready()
        {
            if (GameServer.Singleton != null)
            {
                
            }
        }
    }
}