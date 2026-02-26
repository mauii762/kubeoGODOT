using Godot;
using System;
using System.Collections.Generic;
using Kubeo.Scripts.Common.Datamodels;
using Gizmo3DPlugin;
using Kubeo.Scripts.Workshop.Managers;
using Kubeo.Scripts.Workshop.Gizmos;
using System.Linq;

namespace Kubeo.Scripts.Workshop
{
    public partial class Explorer : Tree
    {
        public static Dictionary<Instance, TreeItem> TreeItemStore { get; private set; } = []!;
        public static readonly Dictionary<TreeItem, Instance> ItemToInstance = [];

        public static Explorer Singleton { get; private set; } = null!;

        private bool _handlingSelection = false;

        // Dictionary: ChildType -> Set of allowed ParentTypes
        private static readonly Dictionary<Type, HashSet<Type>> AllowedParents = new()
        {
            { typeof(LocalScript), new() { typeof(LocalScripts) } },
            { typeof(Common.Datamodels.Script), new() { typeof(Common.Datamodels.Scripts) } },
            { typeof(Part), new() { typeof(Workspace), typeof(SharedStorage), typeof(Part), typeof(Model) } },
            { typeof(Model), new() { typeof(Workspace), typeof(SharedStorage), typeof(Part), typeof(Model) } },
            { typeof(UiInstance), new() { typeof(UiInstance), typeof(PlayerGui) } }
        };

        public override void _Ready()
        {
            Singleton = this;

            ButtonClicked += TreeItemButtonClicked;
        }

        public void Populate()
        {
            BuildItem(Game.Singleton, null!);
        }

        private bool NoSelect = false;

        public void ExplorerHandleSelection()
        {
            if (NoSelect)
            {
                NoSelect = false;
                return;
            }
            Instance instance = ItemToInstance[GetSelected()];

            if (instance != null)
            {
                HandleSelection(instance, true);
                ReleaseFocus();
            }
        }

        public static void UpdateName(Instance inst)
        {
            if (TreeItemStore.TryGetValue(inst, out TreeItem? treeItem))
            {
                treeItem.SetText(0, inst.Name);
            }
        }

        public static void RemoveInstance(Instance inst)
        {
            if (TreeItemStore.TryGetValue(inst, out TreeItem? treeItem))
            {
                if (treeItem == null) return;

                treeItem?.Free();
                TreeItemStore.Remove(inst);
                ItemToInstance.Remove(treeItem!);
            }
        }

        public override Variant _GetDragData(Vector2 position)
        {
            if (GetSelected() != null)
            {
                TreeItem carrying = GetItemAtPosition(position);

                if (ItemToInstance.TryGetValue(carrying, out Instance? instance) && instance is not null)
                {
                    if (instance is Service)
                        return default;
                }

                FontFile f = ResourceLoader.Load<FontFile>("res://Assets/Fonts/Montserrat-Medium.ttf");
                Label prev = new()
                {
                    Text = GetSelected().GetText(0)
                };
                prev.AddThemeFontOverride("font", f);
                prev.AddThemeFontSizeOverride("font_size", 13);
                SetDragPreview(prev);
                return GetSelected();
            }
            return default;
        }

        public override void _DropData(Vector2 atPosition, Variant data)
        {
            TreeItem droppingWhat = data.As<TreeItem>();
            TreeItem? droppingAt = GetItemAtPosition(atPosition);
            if (droppingAt is null) return;

            if (!ItemToInstance.TryGetValue(droppingWhat, out Instance? droppingWhatInstance) ||
             !ItemToInstance.TryGetValue(droppingAt, out Instance? droppingAtInstance) ||
             droppingWhatInstance == null ||
             droppingAtInstance == null)
            {
                return;
            }

            if (GetDropSectionAtPosition(atPosition) == -1)
            {
                int newIndex = droppingAtInstance.GetIndex() - 1;
                (droppingWhatInstance as Node).GetParent().MoveChild(droppingWhatInstance, newIndex);

                droppingWhat.MoveBefore(droppingAt);
                return;
            }

            if (GetDropSectionAtPosition(atPosition) == 1)
            {
                int newIndex = droppingAtInstance.GetIndex() + 1;
                (droppingWhatInstance as Node).GetParent().MoveChild(droppingWhatInstance, newIndex);

                droppingWhat.MoveAfter(droppingAt);
                return;
            }

            // rearrange the tree items
            droppingWhat.GetParent().RemoveChild(droppingWhat);
            droppingAt.AddChild(droppingWhat);

            // rearrange instances
            Transform3D droppingWhatOriginalTransform = droppingWhatInstance.GlobalTransform;

            (droppingWhatInstance as Node).GetParent().RemoveChild(droppingWhatInstance);
            droppingAtInstance.AddChild(droppingWhatInstance);
            droppingWhatInstance.GlobalTransform = droppingWhatOriginalTransform;
        }

        private static bool CanReparent(Instance child, Instance parent)
        {
            Type childType = child.GetType();
            Type parentType = parent.GetType();

            while (childType != null)
            {
                if (AllowedParents.TryGetValue(childType, out var validParents) &&
                    validParents.Any(p => p.IsAssignableFrom(parentType)))
                {
                    return true;
                }

                childType = childType.BaseType;
            }

            return false;
        }


        public override bool _CanDropData(Vector2 atPosition, Variant data)
        {
            TreeItem carrying = data.As<TreeItem>();
            TreeItem to = GetItemAtPosition(atPosition);

            if (carrying == to) return false;

            if (!ItemToInstance.TryGetValue(carrying, out Instance? carryingInstance) || carryingInstance is null)
                return false;

            if (!ItemToInstance.TryGetValue(to, out Instance? toInstance) || toInstance is null)
                return false;

            Type childType = carryingInstance.GetType();
            Type parentType = toInstance.GetType();

           return CanReparent(carryingInstance, toInstance);
        }

        public void HandleSelection(Instance? instance, bool explorer = false)
        {
            if (explorer == false)
            {
                NoSelect = true;
            }

            PropertiesManager.Singleton.ClearProperties();

            if (explorer)
            {
                Gizmo3D.Singleton.ClearSelection();
                Gizmo2D.Singleton.ClearSelection();
            }

            if (instance == null)
            {
                Gizmo3D.Singleton.ClearSelection();
                GetSelected()?.Deselect(0);
                return;
            }

            if (instance is DynamicInstance dynamicInstance)
                Gizmo3D.Singleton.Select(dynamicInstance);

            if (instance is UiInstance uiInstance)
                Gizmo2D.Singleton.SetInstance(uiInstance);

            if (!TreeItemStore.TryGetValue(instance, out TreeItem? treeItem))
            {
                GD.PrintErr("For selection, the corresponding tree-item was not found.");
                return;
            }

            if (explorer == false)
            {
                treeItem?.Select(0);
                ScrollToItem(treeItem);
            }

            PropertiesManager.Singleton.LoadProperties(instance);
        }

        public static void RemoveItem(TreeItem treeItem)
        {
            RemoveItem(ItemToInstance[treeItem]);
        }

        public static void RemoveItem(Instance instance)
        {
            TreeItem treeItem = TreeItemStore[instance];

            treeItem.Free();
            ItemToInstance.Remove(treeItem);
            TreeItemStore.Remove(instance);
        }

        public void BuildItem(Instance instance, TreeItem parent)
        {
            TreeItem treeItem = CreateItem(parent);
            if (instance == null)
                return;

            treeItem.SetTooltipText(0, $"{instance.Name}\nType: {instance.GetType().Name}");
            treeItem.SetText(0, instance.Name);
            TreeItemStore[instance] = treeItem;
            ItemToInstance[treeItem] = instance;

            string InstanceClassType = instance.GetType().Name;

            if (instance is not Game)
                treeItem.SetIcon(0, GD.Load<Texture2D>($"res://Assets/Icons/Datamodels/{InstanceClassType}.svg"));

            Godot.Collections.Array<Node> children = (instance as Node).GetChildren();
            for (int childIndex = 0; childIndex < instance.GetChildCount(); childIndex++)
            {
                Node child = children[childIndex];
                if (child is Instance childAsInstance)
                {
                    BuildItem(childAsInstance, treeItem);
                }
            }
        }

        private void TreeItemButtonClicked(TreeItem treeItem, long column, long buttonIndex, long mbidx)
        {
            var correspondingInstance = ItemToInstance[treeItem];

            switch ((int)buttonIndex)
            {
                case 1:
                    {
                        // Unlock button
                        InstanceToolsManager.UnlockItem(treeItem, (correspondingInstance as DynamicInstance)!); // we can enforce as we know only dynamic instances get locked
                    }
                    break;
            }
        }

        public override void _GuiInput(InputEvent inputEvent)
        {
            if (inputEvent is InputEventMouseButton inputEventMouseButton)
            {
                if (inputEventMouseButton.DoubleClick && inputEventMouseButton.ButtonIndex == MouseButton.Left)
                {
                    var treeItem = GetItemAtPosition(inputEventMouseButton.Position);
                    if (treeItem != null && ItemToInstance.TryGetValue(treeItem, out Instance? val) && val != null && val is BaseScript baseScript)
                    {
                        CodeEditorManager.Singleton.OpenScript(baseScript);
                    }
                }
            }
        }
    }
}