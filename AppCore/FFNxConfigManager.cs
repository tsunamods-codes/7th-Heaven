using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using AppCore;
using Iros.Workshop;
using Tomlyn;
using Tomlyn.Model;

namespace Iros.Workshop.ConfigSettings
{
    public class FFNxConfigManager
    {
        private string _pathToFFNxToml = Sys.PathToFFNxToml;
        private string _pathToFFNxTomlBak = Path.Combine(
            Sys.PathToGameDriverFolder,
            "FFNx.toml.bak"
        );
        private string _pathToFFNxTomlTmp = Path.Combine(
            Sys.PathToGameDriverFolder,
            "FFNx.toml.tmp"
        );
        private Exception _lastException = null;

        private TomlTable _toml = null;

        public FFNxConfigManager()
        {
            Reload();
        }

        public Exception GetLastError()
        {
            Exception ret = _lastException;

            _lastException = null;

            return ret;
        }

        public void Reload()
        {
            try
            {
                string pathToFFNxToml = Sys.PathToFFNxToml;
                if (
                    !string.Equals(
                        _pathToFFNxToml,
                        pathToFFNxToml,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    _toml = null;
                    _lastException = null;
                }
                _pathToFFNxToml = pathToFFNxToml;

                if (File.Exists(_pathToFFNxToml))
                    _toml = TomlSerializer.Deserialize<TomlTable>(
                        File.ReadAllText(_pathToFFNxToml)
                    );
            }
            catch (Exception ex)
            {
                _lastException = ex;
                Sys.Message(
                    new WMessage()
                    {
                        Text = $"Something went wrong while parsing \"{_pathToFFNxToml}\"",
                        TextTranslationKey = StringKey.FfnxConfigParseError,
                        TextTranslationArguments = new object[] { _pathToFFNxToml },
                        LoggedException = _lastException,
                        LogLevel = WMessageLogLevel.Error,
                    }
                );
            }
        }

        public string Get(string key)
        {
            if (_toml == null)
                return null;
            return _toml[key].ToString();
        }

        public void Set(string key, string value)
        {
            switch (_toml[key])
            {
                case string s:
                {
                    _toml[key] = value;
                    break;
                }
                case bool b:
                {
                    _toml[key] = bool.Parse(value);
                    break;
                }
                case double d:
                {
                    CultureInfo ci = (CultureInfo)CultureInfo.CurrentCulture.Clone();
                    ci.NumberFormat.NumberDecimalSeparator = ".";

                    _toml[key] = double.Parse(value, NumberStyles.Any, ci);
                    break;
                }
                case Int64 i:
                {
                    _toml[key] = ParseIntegerSetting(value);
                    break;
                }
            }
        }

        public void Set<T>(string key, List<T> value)
        {
            TomlArray ta = new TomlArray();
            foreach (T s in value)
            {
                ta.Add(s);
            }
            _toml[key] = ta;
        }

        public bool IsSetWithValue(string key, string value)
        {
            switch (_toml[key])
            {
                case string s:
                {
                    if (s != value)
                        return false;
                    break;
                }
                case bool b:
                {
                    if (b != bool.Parse(value))
                        return false;
                    break;
                }
                case double d:
                {
                    CultureInfo ci = (CultureInfo)CultureInfo.CurrentCulture.Clone();
                    ci.NumberFormat.CurrencyDecimalSeparator = ".";

                    if (d != double.Parse(value, NumberStyles.Any, ci))
                        return false;
                    break;
                }
                case Int64 i:
                {
                    if (i != ParseIntegerSetting(value))
                        return false;
                    break;
                }
            }

            return true;
        }

        private static long ParseIntegerSetting(string value)
        {
            return bool.TryParse(value, out bool booleanValue)
                ? (booleanValue ? 1L : 0L)
                : Int64.Parse(value);
        }

        public bool HasKey(string key)
        {
            return _toml != null && _toml.ContainsKey(key);
        }

        public TomlTable ReadSettingsForUpdate()
        {
            return File.Exists(Sys.PathToFFNxToml)
                ? TomlSerializer.Deserialize<TomlTable>(File.ReadAllText(Sys.PathToFFNxToml))
                : null;
        }

        public void ReloadForUpdate()
        {
            _pathToFFNxToml = Sys.PathToFFNxToml;
            _toml = TomlSerializer.Deserialize<TomlTable>(File.ReadAllText(_pathToFFNxToml));
        }

        public void ApplyPreviousSettings(TomlTable previousSettings)
        {
            if (previousSettings == null)
                return;

            foreach (var setting in previousSettings)
            {
                if (
                    !_toml.TryGetValue(setting.Key, out object currentValue)
                    || currentValue.GetType() != setting.Value.GetType()
                )
                    continue;

                switch (setting.Value)
                {
                    case string:
                    case bool:
                    case double:
                    case long:
                        Set(
                            setting.Key,
                            Convert.ToString(setting.Value, CultureInfo.InvariantCulture)
                        );
                        break;
                    case TomlArray array:
                        Set(setting.Key, array.ToList());
                        break;
                    default:
                        Sys.Message(
                            new WMessage()
                            {
                                Text =
                                    $"Could not preserve FFNx setting '{setting.Key}' because its type is not supported.",
                                LogLevel = WMessageLogLevel.LogOnly,
                            }
                        );
                        break;
                }
            }
        }

        public void Save()
        {
            List<string> _read = File.ReadAllLines(_pathToFFNxToml).ToList();
            List<string> _write = new List<string>();

            foreach (string line in _read)
            {
                string[] parts = line.Split(new[] { "=" }, 2, StringSplitOptions.None);
                if (!line.StartsWith("#") && parts.Length == 2)
                {
                    string settingName = parts[0].Trim();

                    if (_toml.ContainsKey(settingName))
                    {
                        dynamic node = _toml[settingName];

                        switch (node)
                        {
                            case bool b:
                            {
                                _write.Add($"{settingName} = {b.ToString().ToLower()}");
                                break;
                            }
                            case string s:
                            {
                                _write.Add($"{settingName} = \"{s.ToLower()}\"");
                                break;
                            }
                            case double d:
                            {
                                CultureInfo ci = (CultureInfo)CultureInfo.CurrentCulture.Clone();
                                ci.NumberFormat.NumberDecimalSeparator = ".";

                                _write.Add($"{settingName} = {((double)node).ToString("0.0", ci)}");
                                break;
                            }
                            case Int64 i:
                            {
                                if (settingName == "devtools_hotkey")
                                {
                                    _write.Add($"{settingName} = 0x{i.ToString("X")}");
                                }
                                else
                                {
                                    _write.Add($"{settingName} = {i.ToString()}");
                                }
                                break;
                            }
                            case TomlArray ta:
                            {
                                if (ta.Count > 0)
                                {
                                    if (node[0].GetType() == typeof(string))
                                    {
                                        _write.Add(
                                            $"{settingName} = [\"{string.Join("\", \"", ta.Select(w => w.ToString()))}\"]"
                                        );
                                    }
                                    else
                                    {
                                        _write.Add(
                                            $"{settingName} = [{string.Join(", ", ta.Select(w => w.ToString()))}]"
                                        );
                                    }
                                }
                                else
                                {
                                    _write.Add($"{settingName} = []");
                                }
                                break;
                            }
                            default:
                            {
                                _write.Add($"{settingName} = {node.ToString()}");
                                break;
                            }
                        }
                    }
                    else
                    {
                        _write.Add(line);
                    }
                }
                else
                {
                    _write.Add(line);
                }
            }

            File.WriteAllLines(_pathToFFNxToml, _write);
        }

        public void OverrideInternalKeys(bool debug = false)
        {
            // first launch the Sys Path was not setup correctly yet so _toml is null
            if (_toml == null)
            {
                _pathToFFNxToml = Sys.PathToFFNxToml;
                Reload();
            }
            // Override known internal keys on save to preserve mod behavior override logic
            _toml["external_sfx_path"] = "sfx";
            _toml["external_sfx_ext"] = "ogg";
            if (Sys.Settings.FF7InstalledVersion != FF7Version.Original98)
            {
                _toml["external_music_path"] = "data/music_ogg";
                _toml["use_external_music"] = true;
            }
            else
            {
                _toml["external_music_path"] = "music/vgmstream";

                if (
                    Directory
                        .EnumerateFiles(Path.Combine(Sys.InstallPath, "music/vgmstream"), "*.ogg")
                        .Any()
                )
                    _toml["use_external_music"] = true;
            }
            _toml["external_music_ext"] = "ogg";
            _toml["external_voice_path"] = "voice";
            _toml["external_voice_ext"] = "ogg";
            _toml["external_ambient_path"] = "ambient";
            _toml["external_ambient_ext"] = "ogg";
            _toml["external_mesh_path"] = "mesh";
            _toml["ffmpeg_video_ext"] = "avi";
            _toml["mod_path"] = "mods/Textures";
            _toml["direct_mode_path"] = "direct";
            _toml["override_path"] = "override";
            _toml["trace_all"] = debug;

            string selectedLanguage = AppCore.GameLanguage.Normalize(
                Sys.Settings.GameLaunchSettings.SelectedGameLanguage
            );
            bool isJapaneseLanguage = selectedLanguage == AppCore.GameLanguage.Japanese;
            _toml["game_language"] = AppCore.GameLanguage.GetFFNxLanguageId(selectedLanguage);

            long userConfiguredFieldAutosize =
                _toml.ContainsKey("ff7_field_autosize_text_box")
                && _toml["ff7_field_autosize_text_box"] is long currentFieldAutosize
                    ? currentFieldAutosize
                    : 0L;
            _toml["ff7_field_autosize_text_box"] = isJapaneseLanguage
                ? 2L
                : userConfiguredFieldAutosize;
        }

        public void ResetTo7thHeavenDefaults()
        {
            ConfigSpec gameDriverUISpec = Util.Deserialize<Iros.Workshop.ConfigSettings.ConfigSpec>(
                Sys.PathToGameDriverUiXml()
            );

            foreach (Setting item in gameDriverUISpec.Settings)
            {
                string[] parts = item.DefaultValue.Split(',');
                foreach (string p in parts)
                {
                    string trimmedParts = p.Trim();

                    string[] set = trimmedParts.Split('=');
                    if (set.Length == 2)
                    {
                        string trimmedName = set[0].Trim();
                        string trimmedVal = set[1].Trim();

                        Set(trimmedName, trimmedVal);
                    }
                }
            }
        }

        public void Backup(bool isTemporary = false)
        {
            string _path = isTemporary ? _pathToFFNxTomlTmp : _pathToFFNxTomlBak;

            if (File.Exists(_pathToFFNxToml))
            {
                if (File.Exists(_path))
                    File.Delete(_path);

                File.Copy(_pathToFFNxToml, _path);
            }
        }

        public void RestoreBackup(bool isTemporary = false)
        {
            string _path = isTemporary ? _pathToFFNxTomlTmp : _pathToFFNxTomlBak;

            if (File.Exists(_path))
            {
                File.Delete(_pathToFFNxToml);
                File.Copy(_path, _pathToFFNxToml);
                Reload();
            }
        }
    }
}
