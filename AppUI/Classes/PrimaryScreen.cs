using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AppUI.Classes
{
    public class PrimaryScreen
    {
        // See https://stackoverflow.com/a/744609
        [DllImport("user32.dll")]
        public static extern bool EnumDisplaySettings(
            string deviceName,
            int modeNum,
            ref DEVMODE devMode
        );

        [StructLayout(LayoutKind.Sequential)]
        public struct DEVMODE
        {
            private const int CCHDEVICENAME = 0x20;
            private const int CCHFORMNAME = 0x20;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 0x20)]
            public string dmDeviceName;
            public short dmSpecVersion;
            public short dmDriverVersion;
            public short dmSize;
            public short dmDriverExtra;
            public int dmFields;
            public int dmPositionX;
            public int dmPositionY;
            public ScreenOrientation dmDisplayOrientation;
            public int dmDisplayFixedOutput;
            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 0x20)]
            public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel;
            public int dmPelsWidth;
            public int dmPelsHeight;
            public int dmDisplayFlags;
            public int dmDisplayFrequency;
            public int dmICMMethod;
            public int dmICMIntent;
            public int dmMediaType;
            public int dmDitherType;
            public int dmReserved1;
            public int dmReserved2;
            public int dmPanningWidth;
            public int dmPanningHeight;
        }

        public static List<SupportedResolution> GetSupportedResolutions()
        {
            SupportedResolution.ClearCache();

            foreach (Screen screen in Screen.AllScreens)
            {
                DEVMODE vDevMode = new DEVMODE
                {
                    dmSize = (short)Marshal.SizeOf<DEVMODE>(),
                };

                int i = 0;
                while (EnumDisplaySettings(screen.DeviceName, i, ref vDevMode))
                {
                    SupportedResolution.CreateIfNotExist(
                        (uint)vDevMode.dmPelsWidth,
                        (uint)vDevMode.dmPelsHeight
                    );
                    i++;
                }
            }

            return SupportedResolution.GetAllCachedResolutions();
        }
    }
}
