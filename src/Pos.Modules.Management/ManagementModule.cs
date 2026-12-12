using Pos.Core.Modules;

namespace Pos.Modules.Management
{
    public class ManagementModule : ModuleBase
    {
        public override string Title { get { return "الإدارة"; } }
        public override string IconKey { get { return "IconManagement"; } }
        public override int SortOrder { get { return 22; } }

        public override object CreateView()
        {
            return new ManagementView();
        }
    }
}
