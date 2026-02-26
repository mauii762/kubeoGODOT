using Godot;
using System;
using Godot.Collections;
using Kubeo.Scripts.Server.Configs;
using System.Text;
using System.Threading.Tasks;

namespace Kubeo.Scripts.Server.Managers
{
    public sealed partial class InternalRequestsManager : Node
    {
        public sealed class PlayerInfo(string username, int userid, bool isZeus, bool isAthena, bool isAdmin)
        {
            public readonly string Username = username;
            public readonly int UserId = userid;
            public readonly bool IsAdmin = isAdmin;
            public readonly bool IsZeus = isZeus;
            public readonly bool IsAthena = isAthena;
        }

        public static InternalRequestsManager Singleton { get; private set; } = null!;

        public override void _Ready()
        {
            Singleton = this;
        }

        public async Task<PlayerInfo> GetUserInfoFromAuthToken(string authToken)
        {
            HttpRequest GodotHttpRequest = new()
            {
                UseThreads = true
            };

            AddChild(GodotHttpRequest);
            GodotHttpRequest.Request($"{ApiConfig.ClientApiBase}reqToken.php?auth={authToken}");

            var result = await ToSignal(GodotHttpRequest, "request_completed");

            int responseCode = (int)result[1];
            byte[] body = (byte[])result[3];

            if (responseCode != 200)
            {
                GodotHttpRequest.QueueFree();
                throw new Exception($"InternalRequestsManager: Got {responseCode} when expected 200! (User Auth)");
            }

            Dictionary jsonContent = Json.ParseString(Encoding.UTF8.GetString(body)).AsGodotDictionary();

            int userId = jsonContent["user_id"].AsInt32();

            GodotHttpRequest.Request($"{ApiConfig.ClientApiBase}verify.php?id={userId}");
            result = await ToSignal(GodotHttpRequest, "request_completed");

            responseCode = (int)result[1];
            body = (byte[])result[3];

            if (responseCode != 200)
            {
                throw new Exception($"InternalRequestsManager: Got {responseCode} when expected 200! (User Info)");
            }
            GodotHttpRequest.QueueFree();
            jsonContent = Json.ParseString(Encoding.UTF8.GetString(body)).AsGodotDictionary();
            GD.Print(jsonContent);
            return new(jsonContent["username"].AsString(), userId, jsonContent["membershipType"].AsInt32() == 2, jsonContent["membershipType"].AsInt32() == 1, jsonContent["admin"].AsInt32() == 1);
        }

        public async void PlayerCountUpdate(string actionType, int worldId)
        {
            string secret = "41d1ca961107d28ad6e40c8ff0455db3c298f08dc643f81592d4e0eec88f85dc32a5f62f742db17a66bf4f14046a24fe813dafdc211f283562ceeaf0015d28";

            HttpRequest GodotHttpRequest = new()
            {
                UseThreads = true
            };

            AddChild(GodotHttpRequest);
            GodotHttpRequest.Request($"{ApiConfig.ClientApiBase}playerCountHandle.php?id={worldId}&secret={secret}&action={actionType}");

            var result = await ToSignal(GodotHttpRequest, "request_completed");

            int responseCode = (int)result[1];
            byte[] body = (byte[])result[3];

            if (responseCode != 200)
            {
                GD.PushWarning("Player update failed with code 200!");
            }

            GodotHttpRequest.QueueFree();
        }

        public async Task<Dictionary> GetUserAvatar(int id)
        {
            HttpRequest GodotHttpRequest = new()
            {
                UseThreads = true
            };

            AddChild(GodotHttpRequest);
            GodotHttpRequest.Request($"{ApiConfig.ClientApiBase}user_token.php?id={id}");

            var result = await ToSignal(GodotHttpRequest, "request_completed");

            int responseCode = (int)result[1];
            byte[] body = (byte[])result[3];
            GodotHttpRequest.QueueFree();
            if (responseCode == 200)
            {
                string text = Encoding.UTF8.GetString(body);

                return Json.ParseString(text).AsGodotDictionary();
            }

            // TODO: For production this should not throw an exception but instead report to the admins!
            throw new Exception($"InternalRequestsManager: Got {responseCode} when expected 200!");
        }
    }
}