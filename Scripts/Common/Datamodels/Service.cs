using Godot;
using Godot.Collections;

namespace Kubeo.Scripts.Common.Datamodels
{
    public partial class Service : Instance
    {
        public override string Name { get => base.Name; set { } }

        public override void Destroy() {}
    }
}