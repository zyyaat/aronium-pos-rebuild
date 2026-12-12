using Pos.Core.Modules;

namespace Pos.Modules.Products
{
    public class ProductsModule : ModuleBase
    {
        public override string Title { get { return "المنتجات"; } }
        public override string IconKey { get { return "IconProducts"; } }
        public override int SortOrder { get { return 20; } }

        public override object CreateView()
        {
            return new ProductsView();
        }
    }
}
