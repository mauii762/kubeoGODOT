using System;
using Godot;
using MoonSharp.Interpreter;
using MoonSharp.Interpreter.Interop;

namespace Kubeo.Scripts.Common.Datamodels.Descriptors
{
    public class InstanceDescriptor : IUserDataDescriptor
    {
        public string Name => Type.Name;

        public Type Type => typeof(Part);

        public string AsString(object obj)
            => $"{obj.GetType().Name}";

        public DynValue Index(MoonSharp.Interpreter.Script script, object obj, DynValue index, bool isDirectIndexing)
        {
            Instance instance = (Instance)obj;
            if (index.Type == DataType.String)
            {
                if (instance.Properties.TryGetValue(index.String, out Exposed? val) && val is not null)
                {
                    if (val is ExposedProperty exposedProperty)
                        return DynValue.FromObject(script, exposedProperty.Getter());

                    if (val is ExposedMethod exposedMethod)
                    {
                        return DynValue.NewCallback((context, args) =>
                        {
                            object[] convertedArgs = new object[args.Count];

                            if (args.Count > 1)
                            {
                                for (int i = 1; i < args.Count; i++)
                                {
                                    convertedArgs[i - 1] = args[i].ToObject(); // since the object at first in the array is the object itself. A call with `:` pushes the object itself too!
                                }
                            }


                            return DynValue.FromObject(script, exposedMethod.Invoke(convertedArgs));
                        });
                    }
                }
                else
                {
                    Instance? _instance = instance.FindFirstChild(index.String);
                    if (_instance != null)
                        return UserData.Create(_instance);
                }
            }
            return DynValue.Nil;
        }

        public bool IsTypeCompatible(Type type, object obj)
        {
            return typeof(Type).IsAssignableFrom(type);
        }

        public DynValue MetaIndex(MoonSharp.Interpreter.Script script, object obj, string metaname)
        {
            return DynValue.Nil;
        }

        public bool SetIndex(MoonSharp.Interpreter.Script script, object obj, DynValue index, DynValue value, bool isDirectIndexing)
        {
            Instance instance = (Instance)obj;
            if (instance != null && index.Type == DataType.String)
            {
                if (instance.Properties.TryGetValue(index.String, out Exposed? exposed) && exposed != null)
                {
                    if (exposed is ExposedProperty exposedProperty)
                    {
                        exposedProperty.Setter(value.ToObject());
                        return true;
                    }
                }
            }


            return false;
        }
    }
}