using System;
using SDL3;

namespace AppUI.Classes
{
    internal enum ControllerGlyphVariant
    {
        Default,
        Switch2,
        SteamController,
        SteamController2026,
        SteamDeck,
        WiiU,
        LegacyPlayStation,
    }

    internal static class ControllerGlyphs
    {
        internal static ControllerGlyphVariant GetVariant(
            SDL.GamepadType type,
            ushort vendor,
            ushort product,
            string name
        )
        {
            if (
                string.Equals(name, "PS1 Controller", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "PS2 Controller", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "TwinShock PS2", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "Twin USB PS2 Adapter", StringComparison.OrdinalIgnoreCase)
                || string.Equals(
                    name,
                    "TigerGame PS/PS2 Game Controller Adapter",
                    StringComparison.OrdinalIgnoreCase
                )
                || string.Equals(
                    name,
                    "Sony PS2 pad with SmartJoy adapter",
                    StringComparison.OrdinalIgnoreCase
                )
                || string.Equals(
                    name,
                    "boom PSX to PC Converter",
                    StringComparison.OrdinalIgnoreCase
                )
            )
                return ControllerGlyphVariant.LegacyPlayStation;
            if (
                vendor == 0x057e
                && (product == 0x2069 || product == 0x2068)
                && (
                    type == SDL.GamepadType.NintendoSwitchPro
                    || type == SDL.GamepadType.NintendoSwitchJoyconPair
                )
            )
                return ControllerGlyphVariant.Switch2;
            if (vendor == 0x28de && product == 0x1205)
                return ControllerGlyphVariant.SteamDeck;
            if (vendor == 0x28de && type == SDL.GamepadType.Steam)
            {
                if (product is 0x1302 or 0x1303 or 0x1304 or 0x1305)
                    return ControllerGlyphVariant.SteamController2026;
                if (
                    product is 0x1101
                        or 0x1102
                        or 0x1105
                        or 0x1106
                        or 0x1142
                        or 0x1201
                        or 0x1202
                )
                    return ControllerGlyphVariant.SteamController;
            }
            if (
                string.Equals(name, "Wii U Pro Controller", StringComparison.OrdinalIgnoreCase)
                || string.Equals(
                    name,
                    "Nintendo Wii U Pro Controller",
                    StringComparison.OrdinalIgnoreCase
                )
                || (
                    vendor == 0x057e
                    && (product == 0x0306 || product == 0x0330)
                    && string.Equals(name, "Nintendo RVL-CNT-01-UC", StringComparison.OrdinalIgnoreCase)
                )
            )
                return ControllerGlyphVariant.WiiU;
            return ControllerGlyphVariant.Default;
        }

        internal static string GetDeviceIcon(
            SDL.GamepadType type,
            ControllerGlyphVariant variant,
            GamePadButton? button
        )
        {
            if (variant == ControllerGlyphVariant.Default)
                return GetIcon(type, button);
            if (variant == ControllerGlyphVariant.LegacyPlayStation)
                return GetIcon(SDL.GamepadType.PS3, button);
            if (!button.HasValue)
                return null;

            string prefix = variant switch
            {
                ControllerGlyphVariant.Switch2 => "switch2",
                ControllerGlyphVariant.SteamController => "steam",
                ControllerGlyphVariant.SteamController2026 => "steamdeck",
                ControllerGlyphVariant.SteamDeck => "steamdeck",
                ControllerGlyphVariant.WiiU => "wiiu",
                _ => null,
            };
            string direction = button.Value switch
            {
                GamePadButton.Up => "up",
                GamePadButton.Down => "down",
                GamePadButton.Left => "left",
                GamePadButton.Right => "right",
                _ => null,
            };
            string name = direction != null
                ? $"{prefix}_direction_{direction}"
                : GetVariantButtonName(variant, button.Value);
            return name == null
                ? null
                : $"/7th Heaven;component/Resources/Icons/ControllerGlyphs/{name}.png";
        }

        private static string GetVariantButtonName(
            ControllerGlyphVariant variant,
            GamePadButton button
        )
        {
            if (variant == ControllerGlyphVariant.SteamController2026)
            {
                return button switch
                {
                    GamePadButton.Button1 => "steamdeck_button_x",
                    GamePadButton.Button2 => "steamdeck_button_a",
                    GamePadButton.Button3 => "steamdeck_button_b",
                    GamePadButton.Button4 => "steamdeck_button_y",
                    GamePadButton.Button5 => "controller_button_l1",
                    GamePadButton.Button6 => "controller_button_r1",
                    GamePadButton.Button7 => "controller_button_l2",
                    GamePadButton.Button8 => "controller_button_r2",
                    GamePadButton.Button9 => "controller_button_view",
                    GamePadButton.Button10 => "controller_button_options",
                    GamePadButton.Button11 => "steamdeck_stick_l_press",
                    GamePadButton.Button12 => "steamdeck_stick_r_press",
                    GamePadButton.Button13 => "steamdeck_button_guide",
                    _ => null,
                };
            }

            if (variant == ControllerGlyphVariant.SteamController)
            {
                return button switch
                {
                    GamePadButton.Button1 => "steam_button_color_x",
                    GamePadButton.Button2 => "steam_button_color_a",
                    GamePadButton.Button3 => "steam_button_color_b",
                    GamePadButton.Button4 => "steam_button_color_y",
                    GamePadButton.Button5 => "steam_lb",
                    GamePadButton.Button6 => "steam_rb",
                    GamePadButton.Button7 => "steam_lt",
                    GamePadButton.Button8 => "steam_rt",
                    GamePadButton.Button9 => "steam_button_back_icon",
                    GamePadButton.Button10 => "steam_button_start_icon",
                    GamePadButton.Button11 => "steam_stick_l_press",
                    GamePadButton.Button12 => "steam_button_rp",
                    _ => null,
                };
            }

            if (variant == ControllerGlyphVariant.SteamDeck)
            {
                return button switch
                {
                    GamePadButton.Button1 => "steamdeck_button_x",
                    GamePadButton.Button2 => "steamdeck_button_a",
                    GamePadButton.Button3 => "steamdeck_button_b",
                    GamePadButton.Button4 => "steamdeck_button_y",
                    GamePadButton.Button5 => "steamdeck_button_l1",
                    GamePadButton.Button6 => "steamdeck_button_r1",
                    GamePadButton.Button7 => "steamdeck_button_l2",
                    GamePadButton.Button8 => "steamdeck_button_r2",
                    GamePadButton.Button9 => "steamdeck_button_view",
                    GamePadButton.Button10 => "steamdeck_button_options",
                    GamePadButton.Button11 => "steamdeck_stick_l_press",
                    GamePadButton.Button12 => "steamdeck_stick_r_press",
                    GamePadButton.Button13 => "steamdeck_button_guide",
                    _ => null,
                };
            }

            string suffix = button switch
            {
                GamePadButton.Button1 => "button_y",
                GamePadButton.Button2 => "button_b",
                GamePadButton.Button3 => "button_a",
                GamePadButton.Button4 => "button_x",
                GamePadButton.Button5 => "button_l",
                GamePadButton.Button6 => "button_r",
                GamePadButton.Button7 => "button_zl",
                GamePadButton.Button8 => "button_zr",
                GamePadButton.Button9 => "button_minus",
                GamePadButton.Button10 => "button_plus",
                GamePadButton.Button11 when variant == ControllerGlyphVariant.Switch2 => "stick_l_press",
                GamePadButton.Button12 when variant == ControllerGlyphVariant.Switch2 => "stick_r_press",
                GamePadButton.Button13 => "button_home",
                _ => null,
            };
            return suffix == null
                ? null
                : $"{(variant == ControllerGlyphVariant.Switch2 ? "switch2" : "wiiu")}_{suffix}";
        }

        internal static string GetIcon(SDL.GamepadType type, GamePadButton? button)
        {
            string prefix = type switch
            {
                SDL.GamepadType.PS3 or SDL.GamepadType.PS4 or SDL.GamepadType.PS5 => "playstation",
                SDL.GamepadType.Xbox360 or SDL.GamepadType.XboxOne => "xbox",
                SDL.GamepadType.NintendoSwitchPro or SDL.GamepadType.NintendoSwitchJoyconPair =>
                    "switch",
                _ => null,
            };
            if (prefix == null || !button.HasValue)
                return null;

            string name = button.Value switch
            {
                GamePadButton.Up => $"{prefix}_direction_up",
                GamePadButton.Down => $"{prefix}_direction_down",
                GamePadButton.Left => $"{prefix}_direction_left",
                GamePadButton.Right => $"{prefix}_direction_right",
                _ => GetButtonName(type, button.Value),
            };
            return name == null
                ? null
                : $"/7th Heaven;component/Resources/Icons/ControllerGlyphs/{name}.png";
        }

        private static string GetButtonName(SDL.GamepadType type, GamePadButton button)
        {
            if (
                type == SDL.GamepadType.PS3
                || type == SDL.GamepadType.PS4
                || type == SDL.GamepadType.PS5
            )
            {
                return button switch
                {
                    GamePadButton.Button1 => "playstation_button_color_square",
                    GamePadButton.Button2 => "playstation_button_color_cross",
                    GamePadButton.Button3 => "playstation_button_color_circle",
                    GamePadButton.Button4 => "playstation_button_color_triangle",
                    GamePadButton.Button5 => "playstation_trigger_l1",
                    GamePadButton.Button6 => "playstation_trigger_r1",
                    GamePadButton.Button7 => "playstation_trigger_l2",
                    GamePadButton.Button8 => "playstation_trigger_r2",
                    GamePadButton.Button9 => type switch
                    {
                        SDL.GamepadType.PS3 => "playstation3_button_select",
                        SDL.GamepadType.PS4 => "playstation4_button_share",
                        _ => "playstation5_button_create",
                    },
                    GamePadButton.Button10 => type switch
                    {
                        SDL.GamepadType.PS3 => "playstation3_button_start",
                        SDL.GamepadType.PS4 => "playstation4_button_options",
                        _ => "playstation5_button_options",
                    },
                    GamePadButton.Button11 => "playstation_stick_l_press",
                    GamePadButton.Button12 => "playstation_stick_r_press",
                    _ => null,
                };
            }

            if (type == SDL.GamepadType.Xbox360 || type == SDL.GamepadType.XboxOne)
            {
                return button switch
                {
                    GamePadButton.Button1 => "xbox_button_color_x",
                    GamePadButton.Button2 => "xbox_button_color_a",
                    GamePadButton.Button3 => "xbox_button_color_b",
                    GamePadButton.Button4 => "xbox_button_color_y",
                    GamePadButton.Button5 => "xbox_lb",
                    GamePadButton.Button6 => "xbox_rb",
                    GamePadButton.Button7 => "xbox_lt",
                    GamePadButton.Button8 => "xbox_rt",
                    GamePadButton.Button9 => type == SDL.GamepadType.Xbox360
                        ? "xbox_button_back"
                        : "xbox_button_view",
                    GamePadButton.Button10 => type == SDL.GamepadType.Xbox360
                        ? "xbox_button_start"
                        : "xbox_button_menu",
                    GamePadButton.Button11 => "xbox_stick_l_press",
                    GamePadButton.Button12 => "xbox_stick_r_press",
                    GamePadButton.Button13 => "xbox_guide",
                    _ => null,
                };
            }

            return button switch
            {
                GamePadButton.Button1 => "switch_button_y",
                GamePadButton.Button2 => "switch_button_b",
                GamePadButton.Button3 => "switch_button_a",
                GamePadButton.Button4 => "switch_button_x",
                GamePadButton.Button5 => "switch_button_l",
                GamePadButton.Button6 => "switch_button_r",
                GamePadButton.Button7 => "switch_button_zl",
                GamePadButton.Button8 => "switch_button_zr",
                GamePadButton.Button9 => "switch_button_minus",
                GamePadButton.Button10 => "switch_button_plus",
                GamePadButton.Button11 => "switch_stick_l_press",
                GamePadButton.Button12 => "switch_stick_r_press",
                GamePadButton.Button13 => "switch_button_home",
                _ => null,
            };
        }
    }
}
