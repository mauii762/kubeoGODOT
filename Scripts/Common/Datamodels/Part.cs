using System.Diagnostics;
using Gizmo3DPlugin;
using Godot;
using Godot.Collections;
using Kubeo.Scripts.Client;
using Kubeo.Scripts.Common.Buckets;
using Kubeo.Scripts.Common.Datamodels.Events;
using Kubeo.Scripts.Common.Datamodels.PartEnums;
using Kubeo.Scripts.Server;

namespace Kubeo.Scripts.Common.Datamodels
{
	public partial class Part : DynamicInstance
	{
		public const string WedgeCollisionShape = "res://Assets/CollisionShapes/Wedge.tres";

		[Export]
		public required CollisionShape3D collisionShape3D;

		public LuaEvent Clicked = new();
		public LuaEvent MouseEnter = new();
		public LuaEvent MouseExit = new();

		public int RenderingBucketInstanceId = -1;

		private Color Cached = new("#FFF");

		private bool isDeleting = false;

		public Color Color
		{
			get => Cached;
			set
			{
				Cached = value;
				RenderBucket.Singleton.UpdateColor(this, Cached);

				RequestSync(nameof(Color), value);
			}
		}

		private PartShape PrivatePartShape = PartShape.Cube;
		private PartMaterial PrivateMaterial = PartMaterial.Studs;

		public PartShape Shape
		{
			get => PrivatePartShape;
			set
			{
				if (value == PrivatePartShape) return;
				RenderBucket.Singleton.RemovePart(this);
				PrivatePartShape = value;
				RenderingBucketInstanceId = -1;
				RenderingBucketInstanceId = RenderBucket.Singleton.BuildPart(this);

				// Update collision shape
				switch (value)
				{
					case PartShape.Cube:
						{
							collisionShape3D.Shape = new BoxShape3D();
							break;
						}

					case PartShape.Cylinder:
						{
							collisionShape3D.Shape = new CylinderShape3D()
							{
								Height = 1.0f,
							};
							break;
						}

					case PartShape.Wedge:
						{
							collisionShape3D.Shape = GD.Load<ConcavePolygonShape3D>(WedgeCollisionShape);
							break;
						}

					case PartShape.Sphere:
						{
							collisionShape3D.Shape = new SphereShape3D();
							break;
						}
				}
			}
		}

		public PartMaterial Material
		{
			get => PrivateMaterial;
			set
			{
				PrivateMaterial = value;

				if (RenderingBucketInstanceId != -1)
				{
					RenderBucket.Singleton.UpdateMaterialData(this);

				}
			}
		}

		public override void Destroy()
		{
			isDeleting = true;
			RenderBucket.Singleton.RemovePart(this);
			RenderingBucketInstanceId = -1;
			base.Destroy();
		}


		public override Dictionary Serialize()
		{
			var dic = base.Serialize();

			Array colorSerialized = [Color.R, Color.G, Color.B];

			dic.Add("Color", colorSerialized);
			dic.Add("Collisions", Collisions);
			dic.Add("Shape", Shape.ToString());
			dic.Add("Material", Material.ToString());
			return dic;
		}

		public override void _PhysicsProcess(double delta)
		{
			if (RenderingBucketInstanceId != -1 && !isDeleting)
			{
				RenderBucket.Singleton.UpdateTransform(this, GlobalTransform);
			}

		}

		public override void _Ready()
		{
			RenderingBucketInstanceId = RenderBucket.Singleton.BuildPart(this);

			if (GameClient.Singleton == null && GameServer.Singleton == null)
				return;
			
			rigidBody3D.MouseEntered += () => MouseEnter.Invoke();
			rigidBody3D.MouseExited += () => MouseExit.Invoke();

			rigidBody3D.InputEvent += (camera, inputEvent, eventPosition, normal, shape_idx) =>
			{
				if (inputEvent is InputEventMouseButton inputEventMouseButton && inputEventMouseButton.ButtonIndex == MouseButton.Left && inputEventMouseButton.Pressed)
					Clicked.Invoke();
			};
		}

		public override void Deserialize(Dictionary instanceInfo)
		{
			base.Deserialize(instanceInfo);

			if (instanceInfo.TryGetValue("Color", out Variant colorVariant))
			{
				Array colorArray = colorVariant.AsGodotArray();
				Color = new(colorArray[0].As<float>(), colorArray[1].As<float>(), colorArray[2].As<float>());
			}

			if (instanceInfo.TryGetValue("Collisions", out Variant collisionBool))
			{
				Collisions = collisionBool.AsBool();
			}

			if (instanceInfo.TryGetValue("Shape", out Variant shapeVar))
			{
				if (System.Enum.TryParse(shapeVar.AsString(), out PartShape result))
				{
					Shape = result;
				}
			}

			if (instanceInfo.TryGetValue("Material", out Variant materialVar))
			{
				if (System.Enum.TryParse(materialVar.AsString(), out PartMaterial result))
				{
					Material = result;
				}
			}
		}

		private bool _Collisions = true;

		public bool Collisions
		{
			get => _Collisions;
			set
			{
				_Collisions = value;
				if (Gizmo3D.Singleton == null)
					collisionShape3D.Disabled = !_Collisions;
			}
		}

		public Part()
		{
			Properties.Add("Clicked", new ExposedProperty(() => Clicked, null!, PropertyValueType.None, isHidden: true));
			Properties.Add("MouseEnter", new ExposedProperty(() => MouseEnter, null!, PropertyValueType.None, isHidden: true));
			Properties.Add("MouseExit", new ExposedProperty(() => MouseExit, null!, PropertyValueType.None, isHidden: true));

			Properties.Add("Color", new ExposedProperty(() => Color, value => Color = (Color)value, PropertyValueType.Color, "Material"));
			Properties.Add("Collisions", new ExposedProperty(() => Collisions, value => Collisions = (bool)value, PropertyValueType.Boolean, "Physics"));
			Properties.Add("Shape", new ExposedProperty(() => Shape,
			value =>
			{
				if (!System.Enum.TryParse(value.ToString(), out PartEnums.PartShape partShape))
				{
					GD.Print("Illegal lookup");
					return;
				}

				Shape = partShape;
			}
			, PropertyValueType.Options, "Shape",
			enumOptions: ["Cube", "Wedge", "Sphere", "Cylinder"]));

			Properties.Add("Material", new ExposedProperty(() => Material,
			value =>
			{

				if (!System.Enum.TryParse(value.ToString(), out PartMaterial result))
				{
					GD.Print("Illegal lookup");
					return;
				}

				Material = result;
			}
			, PropertyValueType.Options, "Material",
			enumOptions: ["Studs", "Brick", "Grass", "Fabric", "Wood", "Concrete", "DiamondPlate"]));
		}
	}
}
