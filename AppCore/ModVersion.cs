/*
  This source is subject to the Microsoft Public License. See LICENSE.TXT for details.
  The original developer is Iros <irosff@outlook.com>
*/

using System;
using System.Collections.Generic;
using AppWrapper;

namespace Iros.Workshop
{
    public class ModVersion
    {
        private string _version = "0";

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

        /// <summary>
        /// Version as written by the mod, such as 1.10 or 1.9.1. "0" when missing or not a version.
        /// Compare versions with <see cref="ModVersionComparer"/>.
        /// </summary>
        public string Version
        {
            get { return _version; }
            set { _version = ModVersionComparer.Normalize(value); }
        }
        public DateTime ReleaseDate { get; set; }
        public GameVersions CompatibleGameVersions { get; set; }

        public string PreviewImage { get; set; }
        public string ReleaseNotes { get; set; }
    }
}
