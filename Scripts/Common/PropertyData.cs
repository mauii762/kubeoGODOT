using System;
using Kubeo.Scripts.Common.Datamodels;

namespace Kubeo.Scripts.Common
{
    /// <summary>
    /// Inherited by both, ExposedMethod and ExposedProperty.
    /// </summary>
    public abstract class Exposed{};

    public enum PropertyValueType
    {
        None,
        Text,
        Vec3,
        Vec2,
        Color,
        Boolean,
        Float,
        Int,
        Options,
        Slider,
    }

    public class ExposedProperty(Func<object> getter, Action<object> setter, PropertyValueType? property = null, string? property_group = null, bool is_frozen = false, string[]? enumOptions = null, Instance instance = null!, bool isHidden = false) : Exposed
    {
        public Func<object> Getter { get; } = getter;
        public Action<object> Setter { get; } = setter;

        public Instance Instance { get; } = instance;

        public PropertyValueType? PropertyValueType = property;
        public string PropertyGroup = property_group ?? string.Empty; // The PropertyValueType and PropertyGroup is only utilised by the workshop
        public bool PropertyFrozen = is_frozen;

        public bool IsHidden = isHidden;

        public string[]? EnumOptions = enumOptions;
    }


    public class ExposedMethod(Delegate method) : Exposed
    {
        private readonly Delegate _method = method;

        public object? Invoke(params object?[] args)
        {
            switch (_method)
            {
                case Action<object?[]> action:
                    action.Invoke(args);
                    return null;

                case Func<object?[], object?> func:
                    return func.Invoke(args);

                default:
                    return null; // dont expect any
            }
        }
    }
}