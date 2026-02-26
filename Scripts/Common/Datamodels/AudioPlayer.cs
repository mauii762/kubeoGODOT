using Godot;
using Godot.Collections;

namespace Kubeo.Scripts.Common.Datamodels
{
    public partial class AudioPlayer : Instance
    {
        [Export]
        AudioStreamPlayer audioStreamPlayer = null!;

        private string audio = "kbasset://";

        private bool isChanging = false;

        public AudioPlayer()
        {
            Properties.Add("Audio", new ExposedProperty(() => Audio, value => Audio = (string)value, PropertyValueType.Text, "Audio"));
            Properties.Add("Playing", new ExposedProperty(() => Playing, value => Playing = (bool)value, PropertyValueType.Boolean, "Audio"));
        }

        public override Dictionary Serialize()
        {
            var dic = base.Serialize();

            dic.Add("Audio", Audio);
            dic.Add("Playing", Playing);

            return dic;
        }

        public override void Deserialize(Dictionary instanceInfo)
        {
            if (instanceInfo.TryGetValue("Audio", out Variant audioVar))
            {
                Audio = audioVar.AsString();
            }

            if (instanceInfo.TryGetValue("Playing", out Variant playingVar))
            {
                Playing = playingVar.AsBool();
            }
        }

        public string Audio
        {
            get => audio;
            set
            {
                if (isChanging) return;
                if (!value.StartsWith("kbasset://"))
                {
                    value = $"kbasset://{value}";
                }

                audio = value;
                value = value.Replace("kbasset://", "https://cdn.kubeo.net/img/assets/audio/");
                value += ".ogg";
                HandleSoundLoad(value);
                isChanging = true;
            }
        }

        public bool Playing
        {
            get => audioStreamPlayer.Playing;
            set => audioStreamPlayer.Playing = value;
        }

        private async void HandleSoundLoad(string loc)
        {
            GD.Print(loc);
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
                GD.PrintErr("Response code was not 200 (OK) | For Audio");
                return;
            }

            audioStreamPlayer.Stream = AudioStreamOggVorbis.LoadFromBuffer(responseBody);
            httpRequest.QueueFree();
            isChanging = false;
            GD.Print("loaded");
        }
    }
}