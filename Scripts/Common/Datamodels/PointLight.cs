using Godot;
using Godot.Collections;
using Kubeo.Scripts.Client;
using Kubeo.Scripts.Server;

namespace Kubeo.Scripts.Common.Datamodels
{
    public sealed partial class PointLight : DynamicInstance
    {
        [Export]
        SpotLight3D spotLight3D = null!;

        [Export]
        CollisionShape3D CollisionShape3D = null!;

        [Export]
        Sprite3D icon = null!;

        public float Range
        {
            get => spotLight3D.SpotRange;
            set => spotLight3D.SpotRange = value;
        }

        public float Angle
        {
            get => spotLight3D.SpotAngle;
            set => spotLight3D.SpotAngle = value;
        }

        public float Intensity
        {
            get => spotLight3D.LightEnergy;
            set => spotLight3D.LightEnergy = value;
        }

        public override Dictionary Serialize()
		{
			var dic = base.Serialize();

			dic.Add("Intensity", Intensity);
            dic.Add("Angle", Angle);
            dic.Add("Range", Range);
			return dic;
		}

        public override void Deserialize(Dictionary instanceInfo)
        {
            base.Deserialize(instanceInfo);

            if (instanceInfo.TryGetValue("Intensity", out Variant IntensityVariant))
            {
                Intensity = IntensityVariant.As<float>();
            }

            if (instanceInfo.TryGetValue("Range", out Variant RangeVariant))
            {
                Range = RangeVariant.As<float>();
            }
            
            if (instanceInfo.TryGetValue("Angle", out Variant AngleVariant))
            {
                Angle = AngleVariant.As<float>();
            }
		}

        public override void _Ready()
        {
            if (GameClient.Singleton != null || GameServer.Singleton != null)
            {
                CollisionShape3D.QueueFree();
                icon.QueueFree();
                icon = null!;
            }
        }

        public PointLight()
        {
            Properties.Add("Intensity", new ExposedProperty(() => Intensity, value => Intensity = (float)value, PropertyValueType.Float, "Light"));
            Properties.Add("Angle", new ExposedProperty(() => Angle, value => Angle = (float)value, PropertyValueType.Float, "Light"));
            Properties.Add("Range", new ExposedProperty(() => Range, value => Range = (float)value, PropertyValueType.Float, "Light"));
        }
    }
}