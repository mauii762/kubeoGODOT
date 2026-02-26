using Godot;

namespace Kubeo.Scripts.Client
{
    public sealed partial class LeaderboardItem : Node
    {
        [Export]
        Node BadgesContainer = null!;

        [Export]
        Label Username = null!;

        [Export]
        public required Texture2D IsAdminTex, IsBabyZeusTex, IsZeusTex;

        public void SetUser(string username, bool isZeus, bool isBabyZeus, bool isAdmin)
        {
            Username.Text = username;

            if (isAdmin)
            {
                BadgesContainer.AddChild(new TextureRect()
                {
                    Texture = IsAdminTex,
                    ExpandMode = TextureRect.ExpandModeEnum.FitWidthProportional,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                });
            }

            if (isBabyZeus)
            {
                BadgesContainer.AddChild(new TextureRect()
                {
                    Texture = IsBabyZeusTex,
                    ExpandMode = TextureRect.ExpandModeEnum.FitWidthProportional,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                });
            }

            if (isZeus)
            {
                BadgesContainer.AddChild(new TextureRect()
                {
                    Texture = IsZeusTex,
                    ExpandMode = TextureRect.ExpandModeEnum.FitWidthProportional,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                });

            }
        }
    }
}