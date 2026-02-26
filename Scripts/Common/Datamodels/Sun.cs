using Godot;
using Godot.Collections;
using Kubeo;
using Kubeo.Scripts.Client;
using Kubeo.Scripts.Server;

namespace Kubeo.Scripts.Common.Datamodels
{
    public sealed partial class Sun : DynamicInstance
    {
        [Export]
        DirectionalLight3D directionalLight3D = null!;

        public float Brightness
        {
            get => directionalLight3D.LightEnergy;
            set => directionalLight3D.LightEnergy = value;
        }

        Sun()
        {
            Properties.Add("Brightness", new ExposedProperty(() => Brightness, value => Brightness = (float)value, PropertyValueType.Float, "Light"));
        }

        public override void Deserialize(Dictionary instanceInfo)
		{
            base.Deserialize(instanceInfo);

			if (instanceInfo.TryGetValue("Brightness", out Variant brightness))
			{
				Brightness = brightness.As<float>();
			}
		}

        public override Dictionary Serialize()
		{
			var dic = base.Serialize();

			dic.Add("Brightness", Brightness);
			return dic;
		}

        public override void _Ready()
        {
            if (GameServer.Singleton != null || GameClient.Singleton != null)
            {
                GetNodeOrNull("Sun/Sprite3D")?.QueueFree();
                GetNodeOrNull("Sun/MeshInstance3D")?.QueueFree();
                GetNodeOrNull("Sun/CollisionShape3D")?.QueueFree();
            }
        }
    }
}