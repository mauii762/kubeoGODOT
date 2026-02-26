using System.Collections.Generic;
using Gizmo3DPlugin;
using Godot;
using Kubeo.Scripts.Common.Datamodels;
using static Gizmo3DPlugin.Gizmo3D;

namespace Kubeo.Scripts.Workshop
{
    public sealed partial class HistoryManager : Node
    {
        public static HistoryManager Singleton { get; private set; } = null!;

        public struct Action(System.Action doAction, System.Action undoAction)
        {
            public System.Action Do = doAction;
            public System.Action Undo = undoAction;
        }

        private readonly Stack<Action> UndoHistory = new();
        private readonly Stack<Action> RedoHistory = new();

        private readonly Dictionary<DynamicInstance, Vector3> OldPositions = [];

        public override void _Ready()
        {
            return;
            Singleton = this;

            Gizmo3D.Singleton.TransformBegin += _ =>
            {
                OldPositions.Clear();

                foreach ((DynamicInstance dynamicInstance, SelectedItem _) in Gizmo3D.Singleton.GetSelected())
                {
                    OldPositions[dynamicInstance] = dynamicInstance.Position;
                }
            };

            Gizmo3D.Singleton.TransformEnd += mode =>
            {
                foreach ((DynamicInstance dynamicInstance, Vector3 oldPos) in OldPositions)
                {
                    Vector3 newPos = dynamicInstance.Position;

                    if (newPos != oldPos)
                    {
                        var moveAction = new Action(
                            () => dynamicInstance.Position = newPos,
                            () => dynamicInstance.Position = oldPos
                        );

                        Execute(moveAction);
                    }
                }

                OldPositions.Clear();
            };
        }

        public void Execute(Action action)
        {
            action.Do();
            UndoHistory.Push(action);
            RedoHistory.Clear();
        }

        public void Undo()
        {
            if (UndoHistory.Count == 0) return;

            var action = UndoHistory.Pop();
            action.Undo();
            RedoHistory.Push(action);
        }

        public void Redo()
        {
            if (RedoHistory.Count == 0) return;

            var action = RedoHistory.Pop();
            action.Do();
            UndoHistory.Push(action);
        }
    }
}
