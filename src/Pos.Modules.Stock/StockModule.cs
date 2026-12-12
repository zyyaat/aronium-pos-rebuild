using Pos.Core.Modules;

namespace Pos.Modules.Stock
{
    public class StockModule : ModuleBase
    {
        public override string Title { get { return "المخزون"; } }
        public override string IconKey { get { return "IconStock"; } }
        public override int SortOrder { get { return 21; } }

        public override object CreateView()
        {
            return new StockView();
        }
    }
}
