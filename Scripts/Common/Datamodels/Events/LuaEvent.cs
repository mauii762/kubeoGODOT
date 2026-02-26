using System.Collections.Generic;
using Godot;
using MoonSharp.Interpreter;

namespace Kubeo.Scripts.Common.Datamodels.Events
{
    public sealed class LuaEvent
    {
        private readonly List<DynValue> callbacks = [];

        public void Connect(DynValue func)
        {
            if (!callbacks.Contains(func))
            {
                callbacks.Add(func);
            }
        }

        public void Disconnect(DynValue callback)
        {
            callbacks.Remove(callback);
        }

        [MoonSharpHidden]
        public void Invoke(params object[] p)
        {
            List<DynValue> cb = [.. callbacks];
            foreach (DynValue dynValue in cb)
            {
                dynValue.Function.Call(p);
            }
        }
    }

}