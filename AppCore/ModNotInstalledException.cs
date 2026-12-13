using System;

namespace AppCore
{
    public sealed class ModNotInstalledException : Exception
    {
        public string ModName { get; }

        public ModNotInstalledException(string modName)
            : base($"{modName} not installed")
        {
            ModName = modName;
        }
    }
}
