using System.Linq;
using Godot;
using Godot.Collections;
using Kubeo.Scripts.Client;
using Kubeo.Scripts.Common.Datamodels;
using Kubeo.Scripts.Server;
using Kubeo.Scripts.Workshop;

namespace Kubeo.Scripts.Common
{
    public static class Importer
    {

        public readonly static System.Collections.Generic.HashSet<string> DatamodelsAllowed =
        [
            "Part",
            "Spawnpoint",
            "Sun",
            "PointLight",
            "LocalScript",
            "Script",
            "Mesh"
        ];

        public static readonly System.Collections.Generic.List<Spawnpoint> Spawnpoints = [];
        public static void LoopChildren(Node CorrespondingNode, Array ChildrenArray)
        {
            foreach (Dictionary dictionary in ChildrenArray.Select(v => (Dictionary)v))
            {
                ProcessObject(CorrespondingNode, dictionary);
            }
        }

        public static Spawnpoint? GetRandomSpawnPoint()
        {
            if (Spawnpoints.Count == 0)
                return null;
            
            int randomIndex = (int)GD.Randi() % Spawnpoints.Count;
            return Spawnpoints[randomIndex];
        }

        public static readonly System.Collections.Generic.HashSet<string> ServicesImportSkip = ["messagingservice"];

        public static bool Import(string JSONContent)
        {
            if (JSONContent.Length == 0)
            {
                return false;
            }

            Dictionary DeserializedResult = Json.ParseString(JSONContent).As<Dictionary>();

            if (DeserializedResult == null || Game.Singleton == null)
                return false;

            if (DeserializedResult["Name"].AsString() != "Game")
                return false;

            Array GameDeserialized = DeserializedResult["Children"].AsGodotArray();

            Dictionary<string, Instance> MappedNodes = new()
            {
                {"workspace", Game.Singleton.GetNode<Workspace>("Workspace")},
                {"environment", Game.Singleton.GetNode<Datamodels.Environment>("Environment")},
                {"players", Game.Singleton.GetNode<Players>("Players")},
                {"localscripts", Game.Singleton.GetNode<LocalScripts>("LocalScripts")},
                {"scripts", Game.Singleton.GetNode<Datamodels.Scripts>("Scripts")},
                {"playergui", Game.Singleton.GetNode<PlayerGui>("PlayerGui")},
            };

            foreach (Dictionary ServiceDeserialized in GameDeserialized.Select(v => (Dictionary)v))
            {
                string Service = ServiceDeserialized["Type"].AsString().ToLower();

                if (Service == "playergui" && GameServer.Singleton != null) continue;
                if (ServicesImportSkip.Contains(Service)) continue;

                GD.Print("Processing service: " + Service);
                var correspondingMappedNode = MappedNodes[Service];

                if (GameServer.Singleton != null || GameClient.Singleton != null)
                {
                    if (correspondingMappedNode == null)
                        continue;
                }
                correspondingMappedNode.Deserialize(ServiceDeserialized);
            }

            Explorer.Singleton?.Populate();
            return true;
        }

        public static Instance? ProcessObject(Node ParentObject, Dictionary objectData)
        {
            if (objectData.Count == 0)
                return null;

            string? objectType = objectData["Type"].AsString();

            if (!DatamodelsAllowed.Contains(objectType))
            {
                return null;
            }

            if ((objectType == "Script" && GameClient.Singleton != null) || (objectType == "LocalScript" && GameServer.Singleton != null))
            {
                return null;
            }

            Instance? CorrespondingInstance = Instance.New(objectType);

            if (CorrespondingInstance == null)
            {
                return null;
            }

            if (CorrespondingInstance is Spawnpoint spawnpoint)
            {
                Spawnpoints.Add(spawnpoint);
            }

            ParentObject.AddChild(CorrespondingInstance, true);
            CorrespondingInstance.Deserialize(objectData);

            return CorrespondingInstance;
        }
    }
}