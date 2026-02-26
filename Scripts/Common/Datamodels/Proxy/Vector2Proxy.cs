using Godot;
using MoonSharp.Interpreter;

namespace Kubeo.Scripts.Common.Datamodels.Proxy
{
    public sealed class Vector2Proxy
    {
        public static Vector2 New(float x = 0.0f, float y = 0.0f)
        {
            return new(x, y);
        }
    }
}