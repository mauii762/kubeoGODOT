using System;
using System.Collections.Generic;
using Godot;

namespace Kubeo.Scripts.Common.Datamodels
{
	public partial class Game : Service
	{
		public static Game Singleton { get; private set; } = null!;

		[Export]
		Instance workspace, players;

		public Game()
		{
			Singleton = this;

			Properties.Add("GetService", new ExposedMethod((System.Func<object?[], object?>)(args => GetService((string)args[0]!))));
		}

		public Service? GetService(string name)
		{
			Instance? instance = FindFirstChild(name);

			if (instance is Service service)
				return service;

			return null;
		}
	}
}
