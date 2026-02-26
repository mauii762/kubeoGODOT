using Godot;
using System;

namespace Kubeo.Scripts.Client.Managers
{
    public sealed partial class LoadingManager : Control
    {
        public static LoadingManager Singleton { get; private set; } = null!;

        [Export]
        private Label LoadingStatus = null!, LoadingTitle = null!;


        public override void _EnterTree()
        {
            Singleton = this;
        }

        public void SetStatus(string status)
        {
            LoadingStatus.Text = status;
        }

        public void SetTitle(string title)
        {
            LoadingTitle.Text = title;
        }

        public void FinishedLoading()
        {
            Visible = false;
        }

        public void PopupDisconnect()
        {
            Visible = true;
            SetTitle("Disconnected");
            SetStatus("The client was disconnected from the server. Please try joining again.");
        }
    }
}