using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using System.Xml.Serialization;

namespace AppWrapper
{
    public class LocalizedText
    {
        [XmlAttribute("lang")]
        public string Language { get; set; }

        [XmlText]
        public string Text { get; set; }

        public static Func<string> LanguageProvider { get; set; }

        private static string Normalize(string language)
        {
            language = (language ?? "").Trim().ToLowerInvariant();
            if (language == "br" || language == "pt-br")
                return "pt-br";
            language = language.Split('-')[0];
            if (language == "el" || language == "gr")
                return "gr";
            return language;
        }

        public static string Resolve(IEnumerable<LocalizedText> entries, string fallback = null)
        {
            var values = entries?.ToList() ?? new List<LocalizedText>();
            string language = Normalize(LanguageProvider?.Invoke());
            if (language.Length == 0)
                language = "en";

            var match = values.FirstOrDefault(v =>
                !string.IsNullOrWhiteSpace(v.Language) && Normalize(v.Language) == language
            );
            match ??= values.FirstOrDefault(v => string.IsNullOrWhiteSpace(v.Language));
            match ??= values.FirstOrDefault(v => Normalize(v.Language) == "en");
            return match == null ? fallback : match.Text;
        }

        public static string ResolveWithDefault(IEnumerable<LocalizedText> entries, string fallback)
        {
            return Resolve(
                fallback == null
                    ? entries
                    : entries.Concat(new[] { new LocalizedText { Text = fallback } }),
                ""
            );
        }

        public static void SetDefault(List<LocalizedText> entries, string value)
        {
            entries.RemoveAll(v => string.IsNullOrWhiteSpace(v.Language));
            if (value != null)
                entries.Add(new LocalizedText { Text = value });
        }

        public static List<LocalizedText> Read(XmlNode parent, string name)
        {
            if (parent == null)
                return new List<LocalizedText>();
            return parent
                .SelectNodes(name)
                .Cast<XmlNode>()
                .Select(node => new LocalizedText
                {
                    Language = node.Attributes?["lang"]?.Value,
                    Text = node.InnerText,
                })
                .ToList();
        }

        public static List<LocalizedText> Copy(IEnumerable<LocalizedText> entries)
        {
            return entries
                ?.Select(v => new LocalizedText { Language = v.Language, Text = v.Text })
                .ToList()
                ?? new List<LocalizedText>();
        }

        public static List<LocalizedText> Merge(
            IEnumerable<LocalizedText> fallback,
            IEnumerable<LocalizedText> overrides
        )
        {
            var result = Copy(overrides).Where(v => !string.IsNullOrWhiteSpace(v.Text)).ToList();
            bool hasDefault = HasDefault(result);
            foreach (var item in Copy(fallback))
            {
                if (
                    (
                        hasDefault
                        && (
                            string.IsNullOrWhiteSpace(item.Language)
                            || Normalize(item.Language) == "en"
                        )
                    ) || result.Any(v => Normalize(v.Language) == Normalize(item.Language))
                )
                    continue;
                result.Add(item);
            }
            return result;
        }

        public static bool HasDefault(IEnumerable<LocalizedText> entries)
        {
            return entries.Any(v =>
                !string.IsNullOrWhiteSpace(v.Text)
                && (string.IsNullOrWhiteSpace(v.Language) || Normalize(v.Language) == "en")
            );
        }
    }
}
