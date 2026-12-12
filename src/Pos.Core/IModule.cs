namespace Pos.Core.Modules
{
    /// <summary>
    /// Module contract, the same idea as Aronium.Modularity: the shell scans Modules/*/*.dll,
    /// instantiates the module and lets it contribute a main view to the navigation.
    /// </summary>
    public interface IModule
    {
        /// <summary>Display name shown in the navigation.</summary>
        string Title { get; }
        /// <summary>Icon key from the shell icon dictionary.</summary>
        string IconKey { get; }
        /// <summary>Sort position in the navigation (POS shell items use 0..10, modules 20+).</summary>
        int SortOrder { get; }
        /// <summary>Creates the module's main view (a WPF UserControl).</summary>
        object CreateView();
        /// <summary>Called once after the shell is ready; register services/lists here.</summary>
        void OnStartup();
    }

    /// <summary>Base class with a no-op OnStartup, so simple modules only fill the properties.</summary>
    public abstract class ModuleBase : IModule
    {
        public abstract string Title { get; }
        public abstract string IconKey { get; }
        public abstract int SortOrder { get; }
        public abstract object CreateView();
        public virtual void OnStartup() { }
    }
}
