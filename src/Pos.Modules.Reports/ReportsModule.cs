using Pos.Core.Modules;

namespace Pos.Modules.Reports
{
    public class ReportsModule : ModuleBase
    {
        public override string Title { get { return "التقارير"; } }
        public override string IconKey { get { return "IconReports"; } }
        public override int SortOrder { get { return 23; } }

        public override object CreateView()
        {
            return new ReportsView();
        }
    }
}
