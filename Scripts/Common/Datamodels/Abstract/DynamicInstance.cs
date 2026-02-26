using Godot;
using Godot.Collections;
using Kubeo.Scripts.Common.Datamodels.Events;

namespace Kubeo.Scripts.Common.Datamodels
{
	public partial class DynamicInstance : Instance
	{
		[Export]
		public required RigidBody3D rigidBody3D;

		public LuaEvent Touched = new();
		public LuaEvent TouchEnded = new();

		public DynamicInstance()
		{
			Properties.Add("Position", new ExposedProperty(() => Position, value => Position = (Vector3)value, PropertyValueType.Vec3, "Transform", instance: this));
			Properties.Add("Scale", new ExposedProperty(() => Scale, value => Scale = (Vector3)value, PropertyValueType.Vec3, "Transform", instance: this));
			Properties.Add("Rotation", new ExposedProperty(() => RotationDegrees, value => RotationDegrees = (Vector3)value, PropertyValueType.Vec3, "Transform", instance: this));

			Properties.Add("Touched", new ExposedProperty(() => Touched, null!, PropertyValueType.None, isHidden: true));
			Properties.Add("TouchEnded", new ExposedProperty(() => TouchEnded, null!, PropertyValueType.None, isHidden: true));

			Properties.Add("Anchored", new ExposedProperty(() => Anchored, value => Anchored = (bool)value, PropertyValueType.Boolean, "Physics", instance: this));
		}

		public virtual bool Anchored
		{
			get => rigidBody3D.Freeze;
			set
			{
				rigidBody3D.Freeze = value;
				RaisePropertyChanged(nameof(Anchored));
				RequestSync(nameof(Anchored), value);
			}
		}

		public new virtual Vector3 Position
		{
			get => base.Position;
			set
			{
				base.Position = value;
				RaisePropertyChanged(nameof(Position));
				RequestSync(nameof(Position), value);
			}
		}

		public new virtual Vector3 Scale
		{
			get => base.Scale;
			set
			{
				base.Scale = value;
				RaisePropertyChanged(nameof(Scale));
				RequestSync(nameof(Scale), value);
			}
		}

		public new virtual Vector3 Rotation
		{
			get => base.Rotation;
			set
			{
				RotationDegrees = value;
				RaisePropertyChanged(nameof(Rotation));
				RequestSync(nameof(Rotation), value);
			}
		}

		public override bool IsA(string type)
		{
			return type switch
			{
				"Instance" => true,
				"DynamicInstance" => true,
				_ => GetType().Name == type,
			};
		}


		public override Dictionary Serialize()
		{
			var dic = base.Serialize();

			Array positionSerialized = [Position.X, Position.Y, Position.Z];
			Array scaleSerialized = [Scale.X, Scale.Y, Scale.Z];
			Array rotationSerialized = [RotationDegrees.X, RotationDegrees.Y, RotationDegrees.Z];

			dic.Add("Position", positionSerialized);
			dic.Add("Scale", scaleSerialized);
			dic.Add("Rotation", rotationSerialized);

			dic.Add("Anchored", Anchored);
			return dic;
		}

		public override void Deserialize(Dictionary instanceInfo)
		{
			base.Deserialize(instanceInfo);

			if (instanceInfo.TryGetValue("Position", out Variant positionVariant))
			{
				Array positionArray = positionVariant.AsGodotArray();

				Position = new(positionArray[0].As<float>(), positionArray[1].As<float>(), positionArray[2].As<float>());
			}

			if (instanceInfo.TryGetValue("Scale", out Variant scaleVariant))
			{
				Array scaleArray = scaleVariant.AsGodotArray();
				Scale = new(System.Math.Abs(scaleArray[0].As<float>()), System.Math.Abs(scaleArray[1].As<float>()), System.Math.Abs(scaleArray[2].As<float>()));
			}

			if (instanceInfo.TryGetValue("Rotation", out Variant rotationVariant))
			{
				Array rotationArray = rotationVariant.AsGodotArray();
				RotationDegrees = new(rotationArray[0].As<float>(), rotationArray[1].As<float>(), rotationArray[2].As<float>());
			}
		}

	}
}
