using System;
using Gizmo3DPlugin;
using Godot;
using Kubeo.Scripts.Common.Datamodels;
using Kubeo.Scripts.Workshop.Managers;

namespace Kubeo.Scripts.Workshop.Gizmos
{
    public sealed partial class Gizmo2D : Control
    {
        private UiInstance? PrivateSelectedInstance = null;

        public static Gizmo2D Singleton { get; private set; } = null!;

        public bool Editing { get; set; } = false;

        [Export]
        public UiInstance? SelectedInstance
        {
            get => PrivateSelectedInstance;
            set
            {
                Gizmo3D.Singleton.ClearSelection();
                if (PrivateSelectedInstance != null)
                {
                    PrivateSelectedInstance.Instance.MouseFilter = MouseFilterEnum.Stop;
                }

                Visible = value is not null;
                PrivateSelectedInstance = value;

                if (Visible)
                {
                    value!.Instance.MouseFilter = MouseFilterEnum.Ignore;
                }
            }
        }

        private bool isDrag = false;
        private Vector2 dragOffset;

        [Export]
        private Godot.Button? TLScale, TRScale, BRScale, BLScale;

        private bool isTLDrag, isTRDrag, isBRDrag, isBLDrag;
        private Vector2 initialMousePos;
        private Vector2 initialInstancePos;
        private Vector2 initialInstanceSize;

        private const float MinSize = 8f;
        private const float GizmoPadding = 15f;

        public void SetInstance(UiInstance uiInstance)
        {
            PropertiesManager.Singleton.ClearProperties();
            PropertiesManager.Singleton.LoadProperties(uiInstance);
            SelectedInstance = uiInstance;
        }

        public void ClearSelection()
        {
            SelectedInstance = null;
        }

        public override void _Ready()
        {
            Singleton = this;

            void RegisterHandle(Godot.Button? handle, Action<Vector2> scaleAction, Action<bool> setDrag, Func<bool> getDrag)
            {
                handle!.GuiInput += (inputEvent) =>
                {
                    if (inputEvent is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left)
                    {
                        if (mb.Pressed)
                        {
                            Editing = true;
                            setDrag(true);
                            initialMousePos = mb.GlobalPosition;
                            initialInstancePos = SelectedInstance.RectPosition;
                            initialInstanceSize = SelectedInstance.RectSize;
                        }
                        else
                        {
                            Editing = false;
                            setDrag(false);
                        }
                    }

                    if (inputEvent is InputEventMouseMotion motion && getDrag())
                    {
                        Vector2 delta = motion.GlobalPosition - initialMousePos;
                        scaleAction(delta);
                        Editing = true;
                    }
                };
            }

            // TL handle
            RegisterHandle(TLScale, delta =>
            {
                Vector2 newSize = initialInstanceSize - delta;
                newSize = new Vector2(Mathf.Max(newSize.X, MinSize), Mathf.Max(newSize.Y, MinSize));
                Vector2 newPos = initialInstancePos + (initialInstanceSize - newSize);
                SelectedInstance.RectSize = newSize;
                SelectedInstance.RectPosition = newPos;

                SelectedInstance?.RaisePropertyChanged("RectPosition");
                SelectedInstance?.RaisePropertyChanged("RectSize");
                SelectedInstance?.RaisePropertyChanged("Rotation");
            }, v => isTLDrag = v, () => isTLDrag);

            // TR handle
            RegisterHandle(TRScale, delta =>
            {
                Vector2 newSize = new(initialInstanceSize.X + delta.X, initialInstanceSize.Y - delta.Y);
                newSize = new Vector2(Mathf.Max(newSize.X, MinSize), Mathf.Max(newSize.Y, MinSize));
                Vector2 newPos = new(initialInstancePos.X, initialInstancePos.Y + (initialInstanceSize.Y - newSize.Y));
                SelectedInstance.RectSize = newSize;
                SelectedInstance.RectPosition = newPos;

                SelectedInstance?.RaisePropertyChanged("RectPosition");
                SelectedInstance?.RaisePropertyChanged("RectSize");
                SelectedInstance?.RaisePropertyChanged("Rotation");
            }, v => isTRDrag = v, () => isTRDrag);

            // BR handle
            RegisterHandle(BRScale, delta =>
            {
                Vector2 newSize = initialInstanceSize + delta;
                newSize = new Vector2(Mathf.Max(newSize.X, MinSize), Mathf.Max(newSize.Y, MinSize));
                SelectedInstance.RectSize = newSize;
                SelectedInstance.RectPosition = initialInstancePos;

                SelectedInstance?.RaisePropertyChanged("RectPosition");
                SelectedInstance?.RaisePropertyChanged("RectSize");
                SelectedInstance?.RaisePropertyChanged("Rotation");
            }, v => isBRDrag = v, () => isBRDrag);

            // BL handle
            RegisterHandle(BLScale, delta =>
            {
                Vector2 newSize = new(initialInstanceSize.X - delta.X, initialInstanceSize.Y + delta.Y);
                newSize = new Vector2(Mathf.Max(newSize.X, MinSize), Mathf.Max(newSize.Y, MinSize));
                Vector2 newPos = new(initialInstancePos.X + (initialInstanceSize.X - newSize.X), initialInstancePos.Y);
                SelectedInstance.RectSize = newSize;
                SelectedInstance.RectPosition = newPos;

                SelectedInstance?.RaisePropertyChanged("RectPosition");
                SelectedInstance?.RaisePropertyChanged("RectSize");
                SelectedInstance?.RaisePropertyChanged("Rotation");
            }, v => isBLDrag = v, () => isBLDrag);
        }

        public override void _GuiInput(InputEvent inputEvent)
        {
            if (inputEvent is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left)
            {
                if (mb.Pressed)
                {
                    isDrag = true;
                    Editing = true;
                    dragOffset = mb.GlobalPosition - SelectedInstance.RectPosition;
                }
                else
                {
                    Editing = false;
                    isDrag = false;
                }
            }

            if (inputEvent is InputEventMouseMotion motion && isDrag)
            {
                SelectedInstance.RectPosition = motion.GlobalPosition - dragOffset;
                Editing = true;
            }
        }

        public override void _PhysicsProcess(double delta)
        {
            if (SelectedInstance is not null)
                UpdateGizmo();
        }

        private void UpdateGizmo()
        {
            Size = SelectedInstance!.RectSize + new Vector2(GizmoPadding * 2, GizmoPadding * 2);
            GlobalPosition = SelectedInstance.RectPosition - new Vector2(GizmoPadding, GizmoPadding);
        }
    }
}
