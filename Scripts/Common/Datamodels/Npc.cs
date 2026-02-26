using Godot;
using Godot.Collections;
using Kubeo.Scripts.Client.Managers;
using Kubeo.Scripts.Server.Managers;

namespace Kubeo.Scripts.Common.Datamodels
{
    public partial class Npc : DynamicInstance
    {
        [Export]
        Label3D TitleLabel;

        public override Vector3 Scale { get => base.Scale; set => _ = value; }


        [Export]
        private Sprite3D FacePlane = null!;

        [Export]
        public Dictionary<string, MeshInstance3D> Bodyparts = [];

        public string Title
        {
            get => TitleLabel.Text;
            set
            {
                if (value != string.Empty && value.Length <= 200)
                {
                    TitleLabel.Text = value;
                }
            }
        }

        private bool isChanging = false;
        private int userId = 0;
        public int UserId
        {
            get => userId;
            set
            {
                if (isChanging) return;
                userId = value;
                LoadAppearance(userId);
            }
        }

        public Dictionary AvatarData = [];

        [Export]
        Texture2D defaultFace = null!;

        public void ClearAppearance()
        {
            for (int i = 0; i < Bodyparts["head"].GetChildCount(); i++)
            {
                var n = Bodyparts["head"].GetChild(i);
                if (n.Name != "Label3D")
                    n?.QueueFree();
            }


            FacePlane.Texture = defaultFace;

            (Bodyparts["torso"].GetSurfaceOverrideMaterial(0) as StandardMaterial3D)!.AlbedoTexture = null;
            (Bodyparts["left_arm"].GetSurfaceOverrideMaterial(0) as StandardMaterial3D)!.AlbedoTexture = null;
            (Bodyparts["right_arm"].GetSurfaceOverrideMaterial(0) as StandardMaterial3D)!.AlbedoTexture = null;

            (Bodyparts["left_leg"].GetSurfaceOverrideMaterial(0) as StandardMaterial3D)!.AlbedoTexture = null;
            (Bodyparts["right_leg"].GetSurfaceOverrideMaterial(0) as StandardMaterial3D)!.AlbedoTexture = null;
        }

        public async void LoadAppearance(int uId)
        {

            try
            {
                isChanging = true;
                ClearAppearance();
                Dictionary AvatarInfo = await InternalRequestsManager.Singleton.GetUserAvatar(uId);
                AvatarData = AvatarInfo;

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


            }
            catch (System.Exception exc)
            {
                GD.Print(exc.Message);
            }
            
            isChanging = false;
        }

        public override void Deserialize(Dictionary instanceInfo)
        {
            base.Deserialize(instanceInfo);
            if (instanceInfo.TryGetValue("Title", out Variant titleValue))
            {
                Title = titleValue.AsString();
            }

            if (instanceInfo.TryGetValue("UserId", out Variant userIdInfo))
            {
                UserId = userIdInfo.As<int>();
            }
        }

        public override Dictionary Serialize()
        {
            var dic = base.Serialize();

            if (dic.ContainsKey("Scale"))
            {
                dic["Scale"] = new Vector3(1, 1, 1);
            }

            dic.Add("Title", Title);
            dic.Add("UserId", UserId);
            return dic;
        }

        public Npc()
        {
            Properties.Add("Title", new ExposedProperty(() => Title, value => Title = (string)value, PropertyValueType.Text, "Character"));
            Properties.Add("UserId", new ExposedProperty(() => UserId, value => UserId = (int)value, PropertyValueType.Int, "Character"));
        }
    }
}