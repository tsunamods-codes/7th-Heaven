/*
  This source is subject to the Microsoft Public License. See LICENSE.TXT for details.
  The original developer is Iros <irosff@outlook.com>
*/

using System;
using System.Collections.Generic;
using System.Xml.Serialization;
using AppWrapper;

namespace Iros.Workshop
{
    public class ModVersion
    {
        public ModVersion()
        {
            // ensure lists are not null on creation
            PatchLinks = new List<string>();
            Links = new List<string>();
        }

        public int DownloadSize { get; set; }

        [System.Xml.Serialization.XmlElement("Link")]
        public List<string> Links { get; set; }

        [System.Xml.Serialization.XmlElement("ApplyPatch")]
        public List<string> PatchLinks { get; set; }
        public string ExtractSubFolder { get; set; }
        public string ExtractInto { get; set; }

        public decimal Version { get; set; }
        public DateTime ReleaseDate { get; set; }
        public GameVersions CompatibleGameVersions { get; set; }

        [XmlElement("PreviewImage")]
        public List<LocalizedText> PreviewImageTranslations { get; set; } =
            new List<LocalizedText>();

        [XmlIgnore]
        public string PreviewImage
        {
            get => LocalizedText.Resolve(PreviewImageTranslations);
            set => LocalizedText.SetDefault(PreviewImageTranslations, value);
        }

        [XmlElement("ReleaseNotes")]
        public List<LocalizedText> ReleaseNotesTranslations { get; set; } =
            new List<LocalizedText>();

        [XmlIgnore]
        public string ReleaseNotes
        {
            get => LocalizedText.Resolve(ReleaseNotesTranslations);
            set => LocalizedText.SetDefault(ReleaseNotesTranslations, value);
        }
    }
}
