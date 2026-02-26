using System.Collections.Generic;
using Godot;
using Kubeo.Scripts.Common.Datamodels;
using Kubeo.Scripts.Workshop.Camera;
using Kubeo.Scripts.Workshop.Managers;

namespace Kubeo.Scripts.Workshop
{
	public sealed partial class CodeEditor : CodeEdit
	{
		[Export]
		private Window Parent = null!;
		private CodeHighlighter CodeHighlighter = null!;

		/// <summary>
		/// The Script which this editor is currently editing.
		/// </summary>
		public BaseScript Script = null!;

		private string OriginalTitle = string.Empty;
		private bool HasUnsavedChanges = false;

		public static readonly List<string> LuaKeywords = [
			"and",
			"break",
			"do",
			"else",
			"elseif",
			"end",
			"false",
			"for",
			"function",
			"if",
			"in",
			"local",
			"nil",
			"not",
			"or",
			"repeat",
			"return",
			"then",
			"true",
			"until",
			"while",
			"type",
			"typeof"
		];

		public static readonly Dictionary<string, string> LuaGlobalFunctions = new() {
			{"print", "print("},
			{"wait", "wait("},
			{"typeof", "typeof("}
		};

		public static readonly List<string> KubeoDefinedGlobal = [
			"Game",
			"Workspace",
		];

		public override void _Ready()
		{
			OriginalTitle = Parent.Title;

			// Syntax highlighting
			CodeHighlighter = (CodeHighlighter)SyntaxHighlighter;

			foreach (string item in LuaKeywords)
			{
				CodeHighlighter.AddKeywordColor(item, Color.FromString("D77C79", Colors.White));
			}

			foreach (string item in KubeoDefinedGlobal)
			{
				CodeHighlighter.AddKeywordColor(item, Color.FromString("8fffdb", Colors.White));
			}

			CodeHighlighter.AddColorRegion("\"", "\"", Color.FromString("CE9178", Colors.White), false);

			CodeHighlighter.AddColorRegion("'", "'", Color.FromString("CE9178", Colors.White), false);

			CodeHighlighter.AddColorRegion("--", "", Color.FromString("6A9955", Colors.White), true);
			CodeHighlighter.AddColorRegion("--[[", "]]", Color.FromString("6A9955", Colors.White), false);

			Parent.FocusEntered += () =>
			{
				MainCamera.Singleton.IsBusyInOtherWindow = true;
			};

			Parent.FocusExited += () =>
			{
				MainCamera.Singleton.IsBusyInOtherWindow = false;
			};

			TextChanged += OnTextChanged;
			Parent.CloseRequested += CloseRequested;

			Text = Script.Source;
			HasUnsavedChanges = false;
		}

		private void OnTextChanged()
		{
			if (!HasUnsavedChanges)
			{
				HasUnsavedChanges = true;
				UpdateTitle();
			}
		}

		private void UpdateTitle()
		{
			Parent.Title = HasUnsavedChanges ? $"{OriginalTitle} (*)" : OriginalTitle;
		}

		public override void _GuiInput(InputEvent @event)
		{
			if (@event is InputEventKey inputEventKey && inputEventKey.Pressed)
			{
				if (inputEventKey.CtrlPressed && inputEventKey.Keycode == Key.S)
				{
					SaveScript();
					AcceptEvent();

				}
			}

			if (Input.IsActionJustReleased("WIncreaseCodeEditor"))
			{
				var CurrentEditorFontSize = GetThemeFontSize("font_size");
				if (CurrentEditorFontSize == 50)
				{
					return;
				}

				AddThemeFontSizeOverride("font_size", CurrentEditorFontSize + 1);
			}

			if (Input.IsActionJustReleased("WDecreaseCodeEditor"))
			{
				var CurrentEditorFontSize = GetThemeFontSize("font_size");
				if (CurrentEditorFontSize == 10)
				{
					return;
				}

				AddThemeFontSizeOverride("font_size", CurrentEditorFontSize - 1);
			}
		}

		private void SaveScript()
		{
			Script.Save(Text);
			HasUnsavedChanges = false;
			UpdateTitle();
		}

		public void CloseRequested()
		{
			// Save before closing if there are unsaved changes
			if (HasUnsavedChanges)
			{
				SaveScript();
			}

			CodeEditorManager.Singleton.CloseScript(Script);
			Parent.QueueFree();
		}
	}
}