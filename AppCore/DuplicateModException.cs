using System;
using System.Runtime.Serialization;

namespace AppCore
{
    [Serializable]
    public class DuplicateModException : Exception
    {
        public string ModName { get; }
        public decimal? ModVersion { get; }

        public DuplicateModException() { }

        public DuplicateModException(string message)
            : base(message) { }

        public DuplicateModException(string message, string modName, decimal modVersion)
            : base(message)
        {
            ModName = modName;
            ModVersion = modVersion;
        }

        public DuplicateModException(string message, Exception innerException)
            : base(message, innerException) { }
    }
}
