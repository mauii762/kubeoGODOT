using System;
using System.Text;
using System.Threading.Tasks;
using Godot;
using Kubeo.Scripts.Client.Managers;
using Kubeo.Scripts.Common;
using Kubeo.Scripts.Common.Datamodels;
using Kubeo.Scripts.Workshop.Managers;

namespace Kubeo.Scripts.Workshop
{
	public partial class Workshop : Node
	{
		[Export]
		ConfirmationDialog TempConfirmationDialog = null!;

		public static Workshop Singleton { get; private set; } = null!;

		public override async void _Ready()
		{
			try
			{
				Singleton = this; 

				LoadingManager.Singleton.SetTitle("Loading");
				LoadingManager.Singleton.SetStatus("Fetching world info..");
				PhysicsServer3D.SetActive(false);
				if(1 + 1 == 3)
				// if (!Launch.Arguments.TryGetValue("auth", out string? authToken))
				{
					
					LoadingManager.Singleton.SetStatus("Please launch the workshop through the website. Quitting in 5 seconds.");
					await ToSignal(GetTree().CreateTimer(5.0f), "timeout");
					GetTree().Quit();
					
				}
				else
				{
					HttpRequest httpRequest = new()
					{
						UseThreads = true,
					};
					AddChild(httpRequest);
					httpRequest.Request($"https://og.kubeo.lol/api/client/worldKey.php?key=1"); //{authToken}
					Variant[] result = await ToSignal(httpRequest, "request_completed");
					int responseCode = (int)result[1];
					byte[] body = (byte[])result[3];

					switch (responseCode)
					{
						case 200:
							{
								LoadingManager.Singleton.SetStatus("Validating recieved map data..");
								try
								{
									Importer.Import(Encoding.UTF8.GetString(body));
								}
								catch (Exception exc)
								{
									GD.PushError(exc.Message);
								}

								LoadingManager.Singleton.FinishedLoading();
								break;
							}

						case 404:
							{
								LoadingManager.Singleton.SetStatus("No map relating to the game was found on the server? An internal error might have occured. Please report.");
								break;
							}
					}

					httpRequest.QueueFree();
				}
			}
			catch (Exception ex)
			{
				GD.PushError($"An error occurred in _Ready: {ex.Message}");
			}
		}

		private string lastSave = string.Empty;

		private void QuitWorkshop()
		{
			GetTree().Quit();
		}

		public override void _Notification(int what)
		{
			if (what == NotificationWMCloseRequest)
			{
				TempConfirmationDialog.DialogText = "Are you sure you want to exit the workshop? Any unsaved progress will be lost!";

				TempConfirmationDialog.Confirmed -= QuitWorkshop;
				TempConfirmationDialog.Confirmed += QuitWorkshop;

				TempConfirmationDialog.PopupCentered();
			}
		}


		public override void _Input(InputEvent inputEvent)
		{
			{
				if (Input.IsActionJustReleased("KFullscreen"))
				{
					if (DisplayServer.WindowGetMode() == DisplayServer.WindowMode.ExclusiveFullscreen)
					{
						DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
						return;
					}

					DisplayServer.WindowSetMode(DisplayServer.WindowMode.ExclusiveFullscreen);
				}

				if (Input.IsActionJustReleased("WSave"))
				{
					Save();
				}
			}
		}

		public async void Save()
		{
			string serializedMap = Json.Stringify(Game.Singleton.Serialize());
			if (OS.HasFeature("editor"))
			{
				GD.PushWarning("Saving is not allowed in debug.");
				//GD.Print(serializedMap);
				return;
			}
			
			if (serializedMap == lastSave)
			{
				GD.Print("No changes, hence no push was done");
				return;
			}

			lastSave = serializedMap;

			byte[] fileData = Encoding.UTF8.GetBytes(serializedMap);

			string boundary = "---------------------------" + DateTime.Now.Ticks.ToString("x");
			string url = "https://og.kubeo.lol/client/kbmap.php";

			var body = new System.IO.MemoryStream();
			var writer = new System.IO.StreamWriter(body, new UTF8Encoding(false));

			writer.Write($"--{boundary}\r\n");
			writer.Write("Content-Disposition: form-data; name=\"auth\"\r\n");
			writer.Write("\r\n");
			writer.Write($"{Launch.Arguments["auth"]}\r\n");

			writer.Write($"--{boundary}\r\n");
			writer.Write("Content-Disposition: form-data; name=\"map\"; filename=\"map.kbmap\"\r\n");
			writer.Write("Content-Type: application/octet-stream\r\n");
			writer.Write("\r\n");
			writer.Flush();

			body.Write(fileData, 0, fileData.Length);

			writer.Write($"\r\n--{boundary}--\r\n");
			writer.Flush();

			byte[] bodyBytes = body.ToArray();
			writer.Close();
			body.Close();

			string[] headers =
			[
				$"Content-Type: multipart/form-data; boundary={boundary}"
			];

			HttpRequest httpRequest = new()
			{
				UseThreads = true,
				Timeout = 30.0f
			};

			AddChild(httpRequest);

			DebugLabel.Singleton.doingWhat = "Publishing..";

			GD.Print($"Uploading {bodyBytes.Length} bytes");

			string bodyString = Encoding.UTF8.GetString(bodyBytes);
			httpRequest.Request(url, headers, HttpClient.Method.Post, bodyString);

			Variant[] result = await ToSignal(httpRequest, "request_completed");

			int error = (int)result[0];
			int responseCode = (int)result[1];
			byte[] responseBody = (byte[])result[3];

			if (responseBody.Length < 0)
			{
				GD.Print("Empty response body");
			}

			if (error != 0)
			{
				GD.PrintErr($"Request failed with HTTPRequest error: {error}");
			}
			else if (responseCode != 200)
			{
				GD.PrintErr($"Upload failed with HTTP {responseCode}");
				GD.PrintErr(System.Text.Encoding.UTF8.GetString(responseBody));
			}
			else
			{
				GD.Print("Upload successful!");
				DebugLabel.Singleton.doingWhat = "Published!";
			}

			httpRequest.QueueFree();
		}
	}
}
