using Godot;
using Godot.Collections;

namespace Kubeo.Scripts.Common.Datamodels
{
	public partial class Players : Service
	{
		public static Players Singleton { get; set; } = null!;

		private float PrivateWalkspeed = 5.7f;
		public float Walkspeed
		{
			get => PrivateWalkspeed;
			set
			{
				if (value <= 0 || value >= 100)
				{
					return;
				}

				PrivateWalkspeed = value;
			}
		}

		private float PrivateJumpPower = 13f;

		public float JumpPower
		{
			get => PrivateJumpPower;
			set
			{
				if (value <= 0 || value >= 100)
				{
					return;
				}

				PrivateJumpPower = value;
			}
		}

		public override Dictionary Serialize()
		{
			var dic = base.Serialize();

			dic.Add("Walkspeed", Walkspeed);
			dic.Add("JumpPower", JumpPower);
			return dic;
		}

		public override void Deserialize(Dictionary instanceInfo)
		{
			base.Deserialize(instanceInfo);

			if (instanceInfo.TryGetValue("Walkspeed", out Variant walkspeedVariant))
			{
				Walkspeed = walkspeedVariant.As<float>();
			}

			if (instanceInfo.TryGetValue("JumpPower", out Variant jumpPowerVariant))
			{
				JumpPower = jumpPowerVariant.As<float>();
			}
		}

		public Player? GetPlayer(string playerName)
		{
			Node? node = GetNodeOrNull(playerName);

			if (node is Player player)
				return player;

			return null;
		}

		public Players()
		{
			Properties.Add("Walkspeed", new ExposedProperty(() => Walkspeed, value => Walkspeed = (float)value, PropertyValueType.Float, "Character"));
			Properties.Add("JumpPower", new ExposedProperty(() => JumpPower, value => JumpPower = (float)value, PropertyValueType.Float, "Character"));
		}

        public override void _Ready()
        {
			Singleton = this;
        }
	}
}
