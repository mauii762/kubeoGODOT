using Gizmo3DPlugin;
using Godot;
using Kubeo;
using Kubeo.Scripts.Common;
using Kubeo.Scripts.Common.Datamodels;
using Kubeo.Scripts.Workshop.Properties;
using System;
using System.Collections.Generic;

namespace Kubeo.Scripts.Workshop.Managers
{
    public sealed partial class PropertiesManager : ScrollContainer
    {
        [Export]
        PackedScene PropertyGroupScene = null!;

        [Export]
        VBoxContainer PropertiesGroupHolder = null!;

        private readonly Dictionary<string, PropertyGroup> PropertyGroupsLoaded = [];

        public static PropertiesManager Singleton { get; private set; } = null!;

        public override void _Ready()
        {
            Singleton = this;
        }

        public void LoadProperties(Instance instance)
        {
            if (Gizmo3D.Singleton.GetSelected().Count > 1)
            {
                ClearProperties();
                return;
            }
            Visible = true;
            foreach ((string propertyName, Exposed exposed) in instance.Properties)
            {
                if (exposed is not ExposedProperty exposedProperty || exposedProperty.PropertyGroup == string.Empty || exposedProperty.IsHidden)
                {
                    continue;
                }

                if (!PropertyGroupsLoaded.TryGetValue(exposedProperty.PropertyGroup!, out PropertyGroup? propertyGroup))
                {
                    BuildPropertyGroup(exposedProperty.PropertyGroup);
                    propertyGroup = PropertyGroupsLoaded[exposedProperty.PropertyGroup];
                }

                propertyGroup.BuildProperty(exposedProperty, propertyName);
            }
        }

        private void BuildPropertyGroup(string propertyGroupName)
        {
            var group = PropertyGroupScene.Instantiate<PropertyGroup>();

            PropertiesGroupHolder.AddChild(group);

            group.SetGroupName(propertyGroupName);

            PropertyGroupsLoaded.Add(propertyGroupName, group);
        }

        public void ClearProperties()
        {
            Visible = false;
            foreach ((string _, PropertyGroup propertyGroup) in PropertyGroupsLoaded)
            {
                propertyGroup.QueueFree();
            }

            PropertyGroupsLoaded.Clear();
        }
    }
}