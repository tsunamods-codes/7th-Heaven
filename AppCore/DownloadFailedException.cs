using System;

namespace AppCore
{
    public sealed class DownloadFailedException : Exception
    {
        public bool ReportToDiscord { get; }

        public DownloadFailedException(Exception innerException, bool reportToDiscord = false)
            : base(
                reportToDiscord
                    ? "Failed to download - Please report this in the Tsunamods Discord"
                    : "Failed to download",
                innerException
            )
        {
            ArgumentNullException.ThrowIfNull(innerException);
            ReportToDiscord = reportToDiscord;
        }
    }
}
