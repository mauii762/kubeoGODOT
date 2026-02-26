using Godot;
using Godot.Collections;

namespace Kubeo.Scripts.Common.Datamodels
{
    public sealed partial class ImageLabel : UiInstance
    {
        private string imageid = "kbasset://default";
        private bool isChanging = false;

        public ImageLabel()
        { 
            Properties.Add("ImageId", new ExposedProperty(() => ImageId, value => ImageId = (string)value, PropertyValueType.Text, "Image"));
        }

        public string ImageId
        {
            get => imageid;
            set
            {
                if (isChanging) return;
                if (string.IsNullOrWhiteSpace(value))
                {
                    // TODO:
                }

                if (!value.StartsWith("kbasset://"))
                {
                    value = $"kbasset://{value}";
                }

                imageid = value;
                value = value.Replace("kbasset://", "https://cdn.kubeo.net/img/assets/images/");
                value += ".png";
                HandleImageLoad(value);
                isChanging = true;
            }
        }

        public override Dictionary Serialize()
        {
            var dic = base.Serialize();
            dic.Add("ImageId", ImageId);
            return dic;
        }

        public override void Deserialize(Dictionary instanceInfo)
        {
            if (instanceInfo.TryGetValue("ImageId", out Variant imageIdVar))
            {
                ImageId = imageIdVar.AsString();
            }
        }

        private async void HandleImageLoad(string loc)
        {
            HttpRequest httpRequest = new()
            {
                UseThreads = true
            };

            AddChild(httpRequest);

            httpRequest.Request(loc);

            Variant[] result = await ToSignal(httpRequest, "request_completed");
            int error = (int)result[0];
            int responseCode = (int)result[1];
            byte[] responseBody = (byte[])result[3];

            if (responseCode != 200)
            {
                GD.PushError("Response code was not OK | ImageLabel");
                return;
            }



            var img = new Image();
            img.LoadPngFromBuffer(responseBody);
            var tex = new ImageTexture();
            tex.SetImage(img);
            (Instance as TextureRect)!.Texture = tex;
            httpRequest.QueueFree();
            isChanging = false;
        }
    }
}