using Godot;
using Kubeo.Scripts.Common.Datamodels;
using Kubeo.Scripts.Workshop.Managers;

namespace Kubeo.Scripts.Workshop.TopMenuBar
{
    public partial class FileMenu: PopupMenu
    {
        
        public override void _Ready()
		{
			IdPressed += OnIdPressed;
		}

		private void OnIdPressed(long id)
		{
			switch (id)
			{
				case 0:
					{
						// Save
						Workshop.Singleton.Save();
						return;
					}
					
			}
		}
    }
}