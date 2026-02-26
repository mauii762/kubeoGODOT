using Godot;
using MoonSharp.Interpreter;

namespace Kubeo.Scripts.Common.Datamodels.Proxy
{
    public sealed class Vector3Proxy
    {
        public static Vector3 New(float x = 0.0f, float y = 0.0f, float z = 0.0f)
        {
            return new(x, y, z);
        }
    }
}