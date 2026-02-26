using Godot;
using Kubeo;
using Kubeo.Scripts.Common;
using System;
using System.Collections.Generic;

namespace Kubeo.Scripts.Workshop.Properties
{
    public sealed partial class PropertyGroup : Node
    {
        [Export]
        public required PackedScene StringProperty, BoolProperty, ColorProperty, Vector3Property, FloatProperty, OptionsProperty, Vector2Property;

        [Export]
        VBoxContainer Holder = null!;

        [Export]
        Label GroupTitle = null!;

        private bool IsCollapsed = false;

        public Dictionary<string, PropertyItem> LoadedProperties = [];

        public override void _Ready()
        {
            GetNode<Button>("Control/Button").Pressed += () =>
            {
                foreach ((_, PropertyItem propertyItem) in LoadedProperties)
                {
                    propertyItem.Visible = !propertyItem.Visible;

                    GetNode<Panel>("Control/Button/Panel").Rotation = propertyItem.Visible ? 0 : Mathf.DegToRad(-90.0f);
                }
            };
        }

        public void BuildProperty(ExposedProperty exposedProperty, string propertyTitle)
        {

            PropertyItem propertyItem = null!;

            switch (exposedProperty.PropertyValueType)
            {
                case PropertyValueType.Text:
                    {
                        propertyItem = StringProperty.Instantiate<PropertyItem>();
                        break;
                    }

                case PropertyValueType.Boolean:
                    {
                        propertyItem = BoolProperty.Instantiate<PropertyItem>();
                        break;
                    }

                case PropertyValueType.Int:
                case PropertyValueType.Float:
                    {
                        propertyItem = FloatProperty.Instantiate<PropertyItem>();
                        break;
                    }

                case PropertyValueType.Color:
                    {
                        propertyItem = ColorProperty.Instantiate<PropertyItem>();
                        break;
                    }

                case PropertyValueType.Vec3:
                    {
                        propertyItem = Vector3Property.Instantiate<PropertyItem>();
                        break;
                    }
                
                case PropertyValueType.Vec2:
                    {
                        propertyItem = Vector2Property.Instantiate<PropertyItem>();
                        break;
                    }

                case PropertyValueType.Options:
                    {
                        propertyItem = OptionsProperty.Instantiate<PropertyItem>();
                        break;
                    }
            }

            var property = propertyItem;
            Holder.AddChild(property);

            property.SetTitle(propertyTitle);

            property.Init(exposedProperty);
            
            LoadedProperties.Add(propertyTitle, propertyItem);
        }

        public void SetGroupName(string name)
            => GroupTitle.Text = name;
    }
}