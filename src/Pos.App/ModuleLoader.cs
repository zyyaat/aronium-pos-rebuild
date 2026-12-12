using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Pos.Core;
using Pos.Core.Modules;

namespace Pos.App
{
    /// <summary>
    /// Scans Modules/*/*.dll and instantiates IModule implementations. Loading is tolerant — a
    /// broken module is logged and skipped, mirroring the original shell's behavior minus the
    /// vendor signature gate (this build owns its own binaries).
    /// </summary>
    public class ModuleLoader
    {
        private static readonly Type ModuleType = typeof(IModule);
        private readonly string _root;

        public List<IModule> Modules { get; } = new List<IModule>();

        public ModuleLoader(string root)
        {
            _root = root;
        }

        public void Load()
        {
            if (!Directory.Exists(_root))
            {
                Log.Info("no Modules folder at " + _root);
                return;
            }

            foreach (string dll in Directory.EnumerateFiles(_root, "*.dll", SearchOption.AllDirectories)
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    Assembly assembly = Assembly.LoadFrom(dll);
                    foreach (Type type in assembly.GetTypes())
                    {
                        if (!ModuleType.IsAssignableFrom(type) || type.IsAbstract || type.IsInterface)
                            continue;
                        var module = (IModule)Activator.CreateInstance(type);
                        module.OnStartup();
                        Modules.Add(module);
                        Log.Info("module loaded: " + type.FullName + " from " + dll);
                    }
                }
                catch (Exception exception)
                {
                    Log.Warn("module skipped: " + dll + " (" + exception.Message + ")");
                }
            }

            Modules.Sort((a, b) => a.SortOrder.CompareTo(b.SortOrder));
        }
    }
}
