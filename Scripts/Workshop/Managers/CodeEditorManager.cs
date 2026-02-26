using System.Collections.Generic;
using System.Runtime.Serialization.Formatters;
using Godot;
using Kubeo.Scripts.Common.Datamodels;

namespace Kubeo.Scripts.Workshop.Managers
{
    public sealed partial class CodeEditorManager : Node
    {
        private const string FloatingEditorPrefab = "res://Assets/Prefabs/CodeEditorWindow.tscn";

        public static CodeEditorManager Singleton { get; set; } = null!;

        public Dictionary<BaseScript, Window> LoadedScripts = [];

        public override void _Ready()
        {
            Singleton = this;
        }


        /// <summary>
        /// Opens the given script into another window of code editor if doesnt exist, a new window is made else
        /// the window gets shown with focus grabbed.
        /// </summary>
        /// <param name="baseScript"></param>
        public void OpenScript(BaseScript baseScript)
        {
            if (LoadedScripts.TryGetValue(baseScript, out Window? scriptWindow) && scriptWindow != null)
            {
                GD.Print("Already opened!");
                scriptWindow.Show();
                scriptWindow.GrabFocus();
                return;
            }

            Window newScriptWindow = GD.Load<PackedScene>(FloatingEditorPrefab).Instantiate<Window>();
            
            LoadedScripts.Add(baseScript, newScriptWindow);
            var editor = newScriptWindow.GetNode<CodeEditor>("CodeEdit");
            editor.Script = baseScript;

            AddChild(newScriptWindow);
            newScriptWindow.Title = $"{baseScript.Name}.lua - Kubeo Script Editor";
        }

        public void CloseScript(BaseScript baseScript)
        {
            LoadedScripts.Remove(baseScript);
        }
    }
}