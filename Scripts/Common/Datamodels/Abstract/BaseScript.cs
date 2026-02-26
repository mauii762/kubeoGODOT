using Godot;
using Godot.Collections;
using Kubeo.Scripts.Client;
using Kubeo.Scripts.Server;

namespace Kubeo.Scripts.Common.Datamodels
{
    public partial class BaseScript : Instance
    {
        public string Source { get; private set; } = string.Empty;

        public void Save(string newContents)
        {
            Source = newContents;
        }

        public override Dictionary Serialize()
        {
            var dic = base.Serialize();
            dic.Add("Source", Source);
            return dic;
        }

        public override void Deserialize(Dictionary instanceInfo)
        {
            base.Deserialize(instanceInfo);
            if (instanceInfo.TryGetValue("Source", out Variant sourceString))
            {
                Source = sourceString.AsString();

                // time to execute!

                string src = @$"
                return function()
                    function wait(n) 
                        return coroutine.yield(n)
                    end

                    {Source}
                end
                ";

                if (GameClient.Singleton != null || GameServer.Singleton != null)
                {
                    ScriptsManager.Singleton.RunScript(Name, src);
                }
            }
        }
    }
}