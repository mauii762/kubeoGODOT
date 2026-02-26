using Gizmo3DPlugin;
using Godot;
using Godot.Collections;
using Kubeo.Scripts.Server;
using Kubeo.Scripts.Workshop;
using Kubeo.Scripts.Workshop.Managers;

namespace Kubeo.Scripts.Common.Datamodels
{
    public delegate void PropertyChangedDelegate(string propertyName);

    public partial class Instance : Node3D
    {
        public event PropertyChangedDelegate PropertyChanged;

        protected void RequestSync(string propertyName, Variant GodotVariant)
        {
            if (GameServer.Singleton == null) return;
            if (GetParent() != null)
                GameServer.Singleton?.Rpc("SyncProperty", GetPath().ToString(), propertyName, GodotVariant);
        }

        public new virtual string Name
        {
            get => base.Name;
            set
            {
                RequestSync(nameof(Name), value); // we must request before changing the name

                base.Name = value;
                Explorer.UpdateName(this);

                RaisePropertyChanged(nameof(Name));
            }
        }

        

        public Instance? Parent
        {
            get => GetParent();
            set => SetParent(value);
        }

        public readonly System.Collections.Generic.Dictionary<string, Exposed> Properties = [];

        [MoonSharp.Interpreter.MoonSharpHidden]
        public virtual void Deserialize(Dictionary instanceInfo)
        {
            if (instanceInfo.TryGetValue("Name", out Variant nameValue))
            {
                Name = nameValue.AsString();
            }

            if (instanceInfo.TryGetValue("Children", out Variant childrenValue))
            {
                Importer.LoopChildren(this, childrenValue.AsGodotArray());
            }
        }

        public Instance? FindFirstChild(string childName)
        {
            Node? node = GetNodeOrNull(childName);
            if (node is Instance instance)
                return instance;

            return null;
        }

        public virtual Instance[] GetChildren()
        {
            System.Collections.Generic.List<Instance> children = [];

            for (int i = 0; i < GetChildCount(); i++)
            {
                Node child = GetChild(i);

                if (child is Instance instance)
                    children.Add(instance);
            }

            return [.. children];
        }

        public virtual Dictionary Serialize()
        {
            Dictionary dic = [];

            Array children = [];

            for (int i = 0; i < GetChildCount(); i++)
            {
                Node child = GetChild(i);
                if (child is Instance instance)
                {
                    children.Add(instance.Serialize());
                }
            }

            dic.Add("Name", Name);
            dic.Add("Type", GetType().Name);
            dic.Add("Children", children);

            return dic;
        }

        public Instance()
        {
            Properties.Add("Name", new ExposedProperty(() => Name, value => Name = (string)value, PropertyValueType.Text, "Common"));

            Properties.Add("FindFirstChild", new ExposedMethod((System.Func<object?[], object?>)(args => FindFirstChild((string)args[0]!))));
            Properties.Add("Destroy", new ExposedMethod((System.Action<object?[]>)(_ => Destroy())));
            Properties.Add("IsA", new ExposedMethod((System.Func<object?[], object?>)(args => IsA((string)args[0]!))));
            Properties.Add("SetParent", new ExposedMethod((System.Func<object?[], object?>)(args => SetParent((Instance)args[0]!))));
            Properties.Add("GetParent", new ExposedMethod((System.Func<object?[], object?>)(_ => GetParent())));
            Properties.Add("Clone", new ExposedMethod((System.Func<object?[], object?>)(_ => Clone())));
        }

        public static Instance? New(string type)
        {
            if (!Importer.DatamodelsAllowed.Contains(type))
            {
                GD.PushWarning("Refused to instance a restricted object.");
                return null;
            }

            return GD.Load<PackedScene>($"res://Assets/Prefabs/Datamodels/{type}.tscn").Instantiate<Instance>();
        }

        public virtual void Destroy()
        {
            Explorer.RemoveInstance(this);
            if (this is DynamicInstance dynamicInstance)
            {
                Gizmo3D.Singleton?.Deselect(dynamicInstance);
            }

            PropertiesManager.Singleton?.ClearProperties();
            QueueFree();
        }

        public virtual bool IsA(string type)
        {
            return type switch
            {
                "Instance" => true,
                _ => GetType().Name == type,
            };

        }

        public virtual bool SetParent(Instance? p)
        {
            GetParent()?.RemoveChild(this);
            if (p == null)
            {
                return true;
            }
            
            p.AddChild(this, true);
            return false;
        }

        public new virtual Instance? GetParent()
        {
            var p = (this as Node).GetParent();

            if (p is Instance instance)
                return instance;

            return null;
        }

        public virtual Instance? Clone()
        {
            var info = Serialize();
            var parent = (this as Node).GetParent();

            if (parent is null)
            {
                return null;
            }

            return Importer.ProcessObject(parent, info);
        }

        public void RaisePropertyChanged(string name)
        {
            PropertyChanged?.Invoke(name);
        }
    }
}