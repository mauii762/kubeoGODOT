using Godot;
using Godot.Collections;
using Kubeo.Scripts.Client;
using Kubeo.Scripts.Client.Managers;
using Kubeo.Scripts.Server;
using System;

namespace Kubeo.Scripts.Common.Datamodels
{
    public sealed partial class Player : DynamicInstance
    {
        private int PrivateEquippedTool = -1;

        [Export]
        public int EquippedTool
        {
            get => PrivateEquippedTool;

            set
            {
                if (value == -1 && PrivateEquippedTool != -1)
                {
                    ToolHolder.GetNode<MeshInstance3D>(PrivateEquippedTool.ToString()).Visible = !true;
                }
                else
                {
                    ToolHolder.GetNode<MeshInstance3D>(value.ToString()).Visible = true;
                }
                
                PrivateEquippedTool = value;
            }
        }

        [Export]
        public PlayerController PlayerController = null!;

        [Export]
        public Label3D UsernameLabel = null!;

        [Export]
        private Sprite3D FacePlane = null!;

        [Export]
        public Dictionary<string, MeshInstance3D> Bodyparts = [];

        [Export]
        Sprite3D ChatBubble = null!;

        [Export]
        RichTextLabel ChatBubbleLabel = null!;

        [Export]
        Node3D ToolHolder = null!;

        private int HealthCache = 100;

        [Export]
        public int Health
        {
            get => HealthCache;
            set
            {
                value = Mathf.Clamp(value, 0, 100);
                HealthCache = value;
                if (value == 0)
                {
                    // kill
                    PlayerController.Visible = false;
                    HandleDeath();
                }
            }
        }

        private async void HandleDeath()
        {
            await ToSignal(GetTree().CreateTimer(3.0f), "timeout");

            Spawnpoint? spawnpoint = Importer.GetRandomSpawnPoint();
            if (spawnpoint == null)
            {
                PlayerController.GlobalPosition = new();
            }
            else
            {
                PlayerController.GlobalPosition = spawnpoint.GlobalPosition;
            }

            PlayerController.Visible = !false;
            Health = 100;
        }

        public string Username = string.Empty;
        public int PlayerId;

        public bool IsZeus = false;
        public bool IsAdmin = false;
        public bool IsAthena = false;


        // Only for the internal codebases and not for moonsharp
        public Dictionary AvatarData = [];

        public async void LoadAppearance(Dictionary AvatarInfo)
        {
            AvatarData = AvatarInfo;

            if (GameServer.Singleton != null) return;
            if (!AvatarInfo.TryGetValue("colors", out Variant colors))
            {
                GD.PushWarning("No appearance data was recieved?");
                return;
            }

            Dictionary<string, string> bodyColors = colors.AsGodotDictionary<string, string>();

            bodyColors.Add("left_hand", bodyColors["left_arm"]);
            bodyColors.Add("right_hand", bodyColors["right_arm"]);

            bodyColors.Add("left_foot", bodyColors["left_leg"]);
            bodyColors.Add("right_foot", bodyColors["right_leg"]);

            foreach ((string bodyPart, string partColor) in bodyColors)
            {
                if (Bodyparts.TryGetValue(bodyPart, out MeshInstance3D? part))
                {
                    if (part == null) continue;

                    (part.GetSurfaceOverrideMaterial(0) as StandardMaterial3D)!.AlbedoColor = Color.FromHtml($"#{partColor}");
                }
            }

            Array<int> hats = AvatarInfo["items"].AsGodotDictionary()["hats"].AsGodotArray<int>();

            foreach (int hatId in hats)
            {
                if (hatId == 0) continue;
                var meshinst = new MeshInstance3D
                {
                    Mesh = await CacheManager.Singleton.DownloadAndCacheMeshItem(hatId),
                };

                meshinst.SetSurfaceOverrideMaterial(0, new StandardMaterial3D()
                {
                    AlbedoTexture = ImageTexture.CreateFromImage(await CacheManager.Singleton.DownloadAndCacheTexture(hatId)),
                });

                meshinst.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                meshinst.Position = new(.0f, -0.00374f, -0f);
                meshinst.RotationDegrees = new(83.8f, -0.2f, -0.2f);
                meshinst.Scale = new(0.01f, 0.01f, 0.01f);

                Bodyparts["head"].AddChild(meshinst);
            }

            // load shirt
            int shirtId = AvatarInfo["items"].AsGodotDictionary()["shirt"].As<int>();
            if (shirtId != 0)
            {
                var texture = ImageTexture.CreateFromImage(await CacheManager.Singleton.DownloadAndCacheTexture(shirtId));
                (Bodyparts["torso"].GetSurfaceOverrideMaterial(0) as StandardMaterial3D)!.AlbedoTexture = texture;
                (Bodyparts["left_arm"].GetSurfaceOverrideMaterial(0) as StandardMaterial3D)!.AlbedoTexture = texture;
                (Bodyparts["right_arm"].GetSurfaceOverrideMaterial(0) as StandardMaterial3D)!.AlbedoTexture = texture;
            }

            // load pant
            int pantsId = AvatarInfo["items"].AsGodotDictionary()["pants"].As<int>();
            if (pantsId != 0)
            {
                var texture = ImageTexture.CreateFromImage(await CacheManager.Singleton.DownloadAndCacheTexture(pantsId));
                (Bodyparts["left_leg"].GetSurfaceOverrideMaterial(0) as StandardMaterial3D)!.AlbedoTexture = texture;
                (Bodyparts["right_leg"].GetSurfaceOverrideMaterial(0) as StandardMaterial3D)!.AlbedoTexture = texture;
            }

            // load face
            int faceId = AvatarInfo["items"].AsGodotDictionary()["face"].As<int>();
            if (faceId != 0)
            {
                FacePlane.Texture = ImageTexture.CreateFromImage(await CacheManager.Singleton.DownloadAndCacheTexture(faceId));
            }

            // load tool
            int toolId = AvatarInfo["items"].AsGodotDictionary()["tool"].As<int>();
            if (toolId != 0)
            {
                return;
                var meshinst = new MeshInstance3D
                {
                    Mesh = await CacheManager.Singleton.DownloadAndCacheMeshItem(toolId),
                    Visible = false,
                    Name = toolId.ToString(),
                    Scale = new(0.007f, 0.007f, 0.007f),
                    RotationDegrees = new(0, 7.6f, -169.2f),
                };

                meshinst.SetSurfaceOverrideMaterial(0, new StandardMaterial3D()
                {
                    AlbedoTexture = ImageTexture.CreateFromImage(await CacheManager.Singleton.DownloadAndCacheTexture(toolId)),
                });

                ToolHolder.AddChild(meshinst);

                if (this == GameClient.Singleton.LocalPlayer)
                    InventoryManager.Singleton?.BuildTool(toolId, meshinst);
            }
        }


        public async void PushChatBubble(string text)
        {
            ChatBubble.Visible = true;
            text = text.Replace("[img=16]", "[img=40]");
            ChatBubbleLabel.Text = text;

            

            var ChatBubbleTimer = GetTree().CreateTimer(4.0f);
            await ToSignal(ChatBubbleTimer, "timeout");
            ChatBubble.Visible = false;
        }
    }
}