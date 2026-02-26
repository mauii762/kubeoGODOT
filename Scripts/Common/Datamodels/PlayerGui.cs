using System.Dynamic;
using Godot;
using Kubeo.Scripts.Common.Datamodels;
using Kubeo.Scripts.Server;

namespace Kubeo.Scripts.Common.Datamodels
{
    public partial class PlayerGui : Service
    {
        [Export]
        public Control Holder = null!;

        public static PlayerGui Singleton { get; set; } = null!;

        public new bool Visible
        {
            get => Holder.Visible;
            set => Holder.Visible = value;
        }

        public override void _EnterTree()
        {
            Singleton = this;
        }

        public override void _Ready()
        {
            
            if (GameServer.Singleton != null)
            {
                QueueFree();
                return;
            }


        }

    }
}