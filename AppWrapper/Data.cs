/*
  This source is subject to the Microsoft Public License. See LICENSE.TXT for details.
  The original developer is Iros <irosff@outlook.com>
*/

using System;
using System.Collections.Generic;
using System.Linq;

namespace ProcMonParser
{
    public class DataItem
    {
        public string Name { get; set; }
        public long Start { get; set; }
        public int Length { get; set; }
        public int Index { get; set; }
    }

    public class DataFile
    {
        public List<DataItem> Items { get; set; }
        public string Filename { get; set; }

        public DataFile()
        {
            Items = new List<DataItem>();
        }

        public void Freeze()
        {
            Items = Items.OrderBy(i => i.Start).ToList();
        }

        public DataItem Get(int offset)
        {
            if (offset < Items[0].Start)
                return null;
            int min = 0,
                max = Items.Count - 1;
            while (min <= max)
            {
                int check = (min + max + 1) / 2;
                if (offset < Items[check].Start)
                    max = check - 1;
                else if (offset >= (Items[check].Start + Items[check].Length))
                    min = check + 1;
                else
                {
                    return Items[check];
                }
            }

            if (min > 0)
            {
                AppWrapper.DebugLogger.WriteLine(
                    "Mid read from " + Filename + " at offset " + offset
                );
            }

            return null;
        }
    }

    public static class FF7Files
    {
        public static int ReadInt(this System.IO.Stream s)
        {
            byte[] data = new byte[4];
            s.ReadExactly(data, 0, 4);
            return BitConverter.ToInt32(data, 0);
        }

        public static DataFile LoadSounds(string ff7folder)
        {
            int count = 0;
            DataFile df = new DataFile()
            {
                Filename = System.IO.Path.Combine(ff7folder, "sound\\audio.dat"),
            };
            using (
                var fmtFile = new System.IO.FileStream(
                    System.IO.Path.Combine(ff7folder, "sound\\audio.fmt"),
                    System.IO.FileMode.Open,
                    System.IO.FileAccess.Read,
                    System.IO.FileShare.Read
                )
            )
            {
                while (fmtFile.Position < fmtFile.Length)
                {
                    int length = fmtFile.ReadInt();
                    if (length == 0)
                    {
                        fmtFile.Seek(38, System.IO.SeekOrigin.Current);
                        continue;
                    }
                    df.Items.Add(
                        new DataItem()
                        {
                            Name = "SOUND" + (count++),
                            Length = length,
                            Start = fmtFile.ReadInt(),
                        }
                    );
                    fmtFile.Seek(66, System.IO.SeekOrigin.Current);
                }
            }
            return df;
        }

    }
}
