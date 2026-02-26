using Godot;
using System;
using System.Threading.Tasks;

namespace Kubeo.Scripts.Client.Managers
{
    public sealed partial class CacheManager : Node
    {
        [Export]
        Node ObjParser = null!;

        public static CacheManager Singleton { get; private set; } = null!;

        private const string CdnBase = "https://cdn.kubeo.net/img/assets/";

        public async Task<Mesh> DownloadAndCacheMeshItem(int hatId)
        {
            Mesh GetExistingMesh() => ObjParser.Call("load_obj", $"user://cache/meshes/{hatId}.obj").As<Mesh>();
            MakeDir();

            if (FileAccess.FileExists($"user://cache/meshes/{hatId}.obj"))
            {
                return GetExistingMesh();
            }

            HttpRequest httpRequest = new()
            {
                UseThreads = true,
                DownloadFile = $"user://cache/meshes/{hatId}.obj"
            };

            AddChild(httpRequest);
            httpRequest.Request($"{CdnBase}{hatId}.obj");

            await ToSignal(httpRequest, "request_completed");
            httpRequest.QueueFree();

            return GetExistingMesh();
        }

        public async Task<Image> DownloadAndCacheTexture(int textId)
        {
            Image GetExistingImage() => Image.LoadFromFile($"user://cache/textures/{textId}.png");
            MakeDir();

            if (FileAccess.FileExists($"user://cache/textures/{textId}.png"))
            {
                return GetExistingImage();
            }

            HttpRequest httpRequest = new()
            {
                UseThreads = true,
                DownloadFile = $"user://cache/textures/{textId}.png"
            };

            AddChild(httpRequest);
            httpRequest.Request($"{CdnBase}{textId}.png");

            await ToSignal(httpRequest, "request_completed");
            httpRequest.QueueFree();

            return GetExistingImage();
        }

        public override void _Ready()
        {
            Singleton = this;
        }

        private static void MakeDir()
        {
            if (!DirAccess.DirExistsAbsolute("user://cache"))
            {
                DirAccess.MakeDirRecursiveAbsolute("user://cache/meshes/");
                DirAccess.MakeDirRecursiveAbsolute("user://cache/textures/");
            }
        }

    }
}