using Godot;
using System.Collections.Generic;
using Kubeo.Scripts.Server;
using MoonSharp.Interpreter;

namespace Kubeo.Scripts.Common.Datamodels
{
    public sealed class NetworkEvent
    {

    }

    public sealed partial class MessagingService : Service
    {
        public static MessagingService Singleton { get; set; } = null!;
        private readonly Dictionary<string, List<DynValue>> NetworkEventCallbacks = [];

        private static object[]? Deserialize(Godot.Collections.Array variants)
        {
            List<object> list = [];
            foreach (Variant variant in variants)
            {
                if (variant.Obj is string str)
                {
                    list.Add(str);
                }

                if (variant.Obj is int integer)
                {
                    list.Add(list);
                }

                if (variant.Obj is bool boolean)
                {
                    list.Add(boolean);
                }

                if (variant.Obj is float floaty)
                {
                    list.Add(floaty);
                }
            }

            return [.. list];
        }
        
        private static Godot.Collections.Array Serialize(params object[] parameters)
        {
            var dic = new Godot.Collections.Array();

            foreach (object Obj in parameters)
            {
                if (Obj is string s)
                {
                    dic.Add(s);
                    continue;
                }

                if (Obj is int integer)
                {
                    dic.Add(integer);
                    continue;
                }

                if (Obj is bool boolean)
                {
                    dic.Add(boolean);
                    continue;
                }

                if (Obj is float floaty)
                {
                    dic.Add(floaty);
                    continue;
                }

                throw new ScriptRuntimeException("Unsupported type.");
            }

            return dic;
        }

        /// <summary>
        /// Called by godot when the node is ready
        /// </summary>
        public override void _Ready()
        {
            Singleton = this;
        }

        public MessagingService()
        {
            Properties.Add("PushToClients", new ExposedMethod((System.Func<object?[], object?>)(args => PushToClients((string)args[0]!, args[1]!))));
            Properties.Add("On", new ExposedMethod((System.Action<object?[]>)(args => On((string)args[0]!, args[1]!))));
        }

        public bool PushToClient(Player player, string eventName, params object[] parameters)
        {
            if (GameServer.Singleton == null)
                throw new ScriptRuntimeException("Cannot call `PushToClient` from a client.");

            if (!IsInstanceValid(player))
                return false;

            int rpcId = player.GetMultiplayerAuthority();

            // serialize
            Godot.Collections.Array serialized = Serialize(parameters);

            return true;
        }

        public bool PushToClients(string eventName, params object[] parameters)
        {
            if (GameServer.Singleton == null)
                throw new ScriptRuntimeException("Cannot call `PushToClient` from a client.");
            
            Godot.Collections.Array serialized = Serialize(parameters);
            GameServer.Singleton.Rpc("MessagingServiceServerSent", eventName, serialized);

            return true;
        }

        /// <summary>
        /// Establishes a signal for whenever that eventName is 
        /// triggered.
        /// </summary>
        /// <param name="eventName"></param>
        /// <param name="callback"></param>
        public void On(string eventName, object callbackObject)
        {
            GD.Print("On");
            DynValue callback;

            if (callbackObject is DynValue dynValue)
            {
                callback = dynValue;
            }
            else if (callbackObject is Closure closure)
            {
                callback = DynValue.NewClosure(closure);
            }
            else
            {
                GD.Print("Unable to process");
                return;
            }

            if (NetworkEventCallbacks.TryGetValue(eventName, out List<DynValue>? callbacks) && callbacks is not null)
            {
                // already exists so we can just add to the List:
                callbacks.Add(callback);
                return;
            }

            // we insert the event
            NetworkEventCallbacks[eventName] = [callback];
            GD.Print("Inserted new event.");
        }


        /// <summary>
        /// Internal method called when we recieve a godot rpc relating to the 
        /// messaging service event.
        /// </summary>
        /// <param name="eventName"></param>
        /// <param name="parameters"></param>
        /// <exception cref="ScriptRuntimeException"></exception>
        public void RecievedEvent(string eventName, Godot.Collections.Array parameters)
        {
            if (!NetworkEventCallbacks.TryGetValue(eventName, out List<DynValue>? callbacks) || callbacks == null)
            {
                throw new ScriptRuntimeException($"No event was subscribed for event named {eventName}");
            }

            foreach (DynValue callback in callbacks)
            {
                callback.Function.Call(Deserialize(parameters));
            }
        }
    }
}