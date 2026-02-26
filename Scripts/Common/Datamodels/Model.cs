using Godot;

namespace Kubeo.Scripts.Common.Datamodels
{
    public sealed partial class Model : DynamicInstance
    {
        public override bool Anchored
        {
            get => true;
            set => _ = value;
        }

        
    }
}