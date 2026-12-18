using System;
using System.Collections.Generic;
using System.Linq;
using AppCore;
using AppUI;

namespace AppUI.Classes
{
    public static class ResourceHelper
    {
        public static string ModDescription(
            Iros.Workshop.Mod mod,
            bool includeLegacyDefault = false
        )
        {
            return (
                (mod.IsDefaultDescription || includeLegacyDefault)
                && string.Equals(
                    mod.Description,
                    ModImporter.DefaultDescription,
                    StringComparison.Ordinal
                )
            )
                ? Get(StringKey.ImportedModDescription)
                : mod.Description;
        }

        public static string DownloadItemName(DownloadItem item)
        {
            if (!item.ItemNameTranslationKey.HasValue)
                return item.ItemName;

            if (item.ItemNameTranslationArguments != null)
                return string.Format(
                    Get(item.ItemNameTranslationKey.Value),
                    item.ItemNameTranslationArguments
                        .Select(argument =>
                            argument is StringKey key ? Get(key) : argument
                        )
                        .ToArray()
                );

            return item.ItemName.Replace(
                $"[{item.ItemNameTranslationKey}]",
                Get(item.ItemNameTranslationKey.Value)
            );
        }

        public static string ExceptionMessage(Exception exception)
        {
            if (exception is ModNotInstalledException missingMod)
                return string.Format(Get(StringKey.PatchModNotInstalled), missingMod.ModName);

            if (exception is DownloadFailedException download)
            {
                string details = download.InnerException is AggregateException aggregate
                    ? string.Join("; ", aggregate.InnerExceptions.Select(ExceptionMessage))
                    : ExceptionMessage(download.InnerException);
                return string.Format(
                    Get(
                        download.ReportToDiscord
                            ? StringKey.DownloadFailedReportWithDetails
                            : StringKey.DownloadFailedWithDetails
                    ),
                    details
                );
            }

            if (exception is not AppWrapper.IrosArcException archive || !archive.Error.HasValue)
                return exception.Message;

            StringKey key = archive.Error.Value switch
            {
                AppWrapper.IroArchiveError.SignatureMismatch => StringKey.IroErrorSignature,
                AppWrapper.IroArchiveError.InvalidHeaderVersion => StringKey.IroErrorVersion,
                AppWrapper.IroArchiveError.EmptyArchive => StringKey.IroErrorEmpty,
                AppWrapper.IroArchiveError.InvalidEntryFlags => StringKey.IroErrorEntryFlags,
                AppWrapper.IroArchiveError.InvalidCompressionFlags =>
                    StringKey.IroErrorCompressionFlags,
                _ => throw new ArgumentOutOfRangeException(nameof(exception), archive.Error, null),
            };
            return string.Format(Get(key), archive.Arguments);
        }

        public static string FormatIroCreateProgress(
            AppWrapper.IroCreateProgress progress,
            object[] arguments
        )
        {
            StringKey key = progress switch
            {
                AppWrapper.IroCreateProgress.WroteHeader => StringKey.IroCreateWroteHeader,
                AppWrapper.IroCreateProgress.WrittenFile => StringKey.IroCreateWrittenFile,
                AppWrapper.IroCreateProgress.Complete => StringKey.IroCreateComplete,
                AppWrapper.IroCreateProgress.AddingDeletedEntries =>
                    StringKey.IroCreateAddingDeleted,
                AppWrapper.IroCreateProgress.AddingNewEntries => StringKey.IroCreateAddingNew,
                AppWrapper.IroCreateProgress.CheckingFile => StringKey.IroCreateCheckingFile,
                _ => throw new ArgumentOutOfRangeException(nameof(progress), progress, null),
            };
            return string.Format(Get(key), arguments);
        }

        public static string Get(StringKey key)
        {
            try
            {
                return App.Current.Resources[key.ToString()].ToString().Replace("\\n", "\n");
            }
            catch (Exception)
            {
                return "";
            }
        }

        /// <summary>
        /// Mod name followed by the versions a compatibility rule names, for example
        /// "Archeology (1.3 or later)" or "Archeology (1.0, 1.3 to 2.0)".
        /// Just the name when the rule names no versions.
        /// </summary>
        public static string NameWithVersionRules(string modName, AppWrapper.CompatEntry entry)
        {
            var parts = new List<string>();
            if (entry.Versions != null)
                parts.AddRange(entry.Versions.Select(AppWrapper.ModVersionComparer.ToText));

            bool hasMin = AppWrapper.ModVersionComparer.TryParse(entry.MinVersion, out _);
            bool hasMax = AppWrapper.ModVersionComparer.TryParse(entry.MaxVersion, out _);
            if (hasMin && hasMax)
                parts.Add(
                    string.Format(
                        Get(StringKey.ModVersionFromTo),
                        entry.MinVersion,
                        entry.MaxVersion
                    )
                );
            else if (hasMin)
                parts.Add(string.Format(Get(StringKey.ModVersionOrLater), entry.MinVersion));
            else if (hasMax)
                parts.Add(string.Format(Get(StringKey.ModVersionOrEarlier), entry.MaxVersion));

            if (parts.Count == 0)
                return modName;

            return $"{modName} ({string.Join(", ", parts)})";
        }

        /// <summary>
        /// Maps the translated mod category to the respective english version
        /// </summary>
        public static Dictionary<string, string> ModCategoryTranslations
        {
            get
            {
                return new Dictionary<string, string>()
                {
                    { ResourceHelper.Get(StringKey.Miscellaneous), "Miscellaneous" },
                    { ResourceHelper.Get(StringKey.Animations), "Animations" },
                    { ResourceHelper.Get(StringKey.BattleModels), "Battle Models" },
                    { ResourceHelper.Get(StringKey.BattleTextures), "Battle Textures" },
                    { ResourceHelper.Get(StringKey.FieldModels), "Field Models" },
                    { ResourceHelper.Get(StringKey.FieldTextures), "Field Textures" },
                    { ResourceHelper.Get(StringKey.Gameplay), "Gameplay" },
                    { ResourceHelper.Get(StringKey.Media), "Media" },
                    { ResourceHelper.Get(StringKey.Minigames), "Minigames" },
                    { ResourceHelper.Get(StringKey.SpellTextures), "Spell Textures" },
                    { ResourceHelper.Get(StringKey.UserInterface), "User Interface" },
                    { ResourceHelper.Get(StringKey.WorldModels), "World Models" },
                    { ResourceHelper.Get(StringKey.WorldTextures), "World Textures" },
                    { ResourceHelper.Get(StringKey.ModShaders), "Shaders" },
                    { ResourceHelper.Get(StringKey.Unknown), "Unknown" },
                };
            }
        }
    }
}
