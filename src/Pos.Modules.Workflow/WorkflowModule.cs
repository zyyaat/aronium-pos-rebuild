using Pos.Core.Modules;

namespace Pos.Modules.Workflow
{
    /// <summary>
    /// Business-day workflow module: the workday start hour lives here as a first-class
    /// setting, exactly the role the injected customization played in the closed-source app —
    /// but native, editable from the UI, and consistent across every screen by construction.
    /// </summary>
    public class WorkflowModule : ModuleBase
    {
        public override string Title { get { return "سير العمل"; } }
        public override string IconKey { get { return "IconWorkflow"; } }
        public override int SortOrder { get { return 30; } }

        public override object CreateView()
        {
            return new WorkflowView();
        }
    }
}
