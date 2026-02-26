using Godot;
using Godot.Collections;

namespace Kubeo.Scripts.Common.Datamodels
{
    public sealed partial class Mesh : DynamicInstance
    {
        public static Dictionary<string, byte[]> CachedMeshBuffers { get; set; }  = [];
        
        public Mesh()
        {
            Properties.Add("MeshAsset", new ExposedProperty(() => MeshAsset, value => MeshAsset = (string)value, PropertyValueType.Text, "Audio"));
        }

        private string _MeshAsset = "kbasset://";
        private bool isChanging;

        public string MeshAsset
        {
            get => _MeshAsset;
            set
            {
                if (value.Replace("kbasset://", string.Empty) == string.Empty)
                {
                    return;
                }

                if (isChanging) return;
                if (!value.StartsWith("kbasset://"))
                {
                    value = $"kbasset://{value}";
                }

                _MeshAsset = value;
                value = value.Replace("kbasset://", "https://cdn.kubeo.net/img/assets/");
                HandleMeshLoad(value);
                isChanging = true;
            }
        }

        [Export]
        Node ObjParser = null!;

        [Export]
        MeshInstance3D meshInstance3D;

        private async void HandleMeshLoad(string url)
        {
            // we need to append .obj and .png ourselves

            HttpRequest httpRequest = new()
            {
                UseThreads = true,
            };

            AddChild(httpRequest);

            httpRequest.Request($"{url}.obj");
            Variant[] result = await ToSignal(httpRequest, "request_completed");

            int error = (int)result[0];
            int responseCode = (int)result[1];
            byte[] responseBody = (byte[])result[3];

            if (responseCode != 200)
            {
                return;
            }

            Godot.Mesh GetExistingMesh() => ObjParser.Call("load_obj_from_buffer", System.Text.Encoding.UTF8.GetString(responseBody), new Godot.Collections.Dictionary()).As<Godot.Mesh>();
            meshInstance3D.Mesh = GetExistingMesh();

            // loading the texture
            httpRequest.Request($"{url}.png");
            result = await ToSignal(httpRequest, "request_completed");

            responseCode = (int)result[1];
            responseBody = (byte[])result[3];

            if (responseCode != 200)
            {
                QueueFree();
                return;
            }

            var img = new Image();
            img.LoadPngFromBuffer(responseBody);

            var imgtext = new ImageTexture();
            imgtext.SetImage(img);

            meshInstance3D.MaterialOverride = new StandardMaterial3D()
            {
                AlbedoTexture = imgtext,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            };

            isChanging = false;
        }

        public override Dictionary Serialize()
        {
            var dic = base.Serialize();

            dic.Add("MeshAsset", MeshAsset);
            return dic;
        }

        public override void Deserialize(Dictionary instanceInfo)
        {
            base.Deserialize(instanceInfo);

            if (instanceInfo.TryGetValue("MeshAsset", out Variant meshAsset))
            {
                MeshAsset = meshAsset.AsString();
            }

        }
    }
}