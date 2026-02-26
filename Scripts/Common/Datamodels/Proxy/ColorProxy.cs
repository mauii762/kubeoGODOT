using Godot;
using MoonSharp.Interpreter;

namespace Kubeo.Scripts.Common.Datamodels.Proxy
{
    public sealed class ColorProxy
    {
        public static Color New(float r = 0.0f, float g = 0.0f, float b = 0.0f, float a = 0.0f)
        {
            return new(r, g, b, a);
        }

        public static Color FromHtml(string hex)
        {
            return new(hex);
        }
    }
}