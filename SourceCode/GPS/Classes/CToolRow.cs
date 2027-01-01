//Please, if you use this, share the improvements

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AgOpenGPS
{
    /// <summary>
    /// The sections of one implement from left to right, with a gap in the middle that no section works.
    /// Used when there is one in front of the vehicle and one behind it
    /// </summary>
    public class CToolRow
    {
        //metres
        public readonly List<double> widths;
        public double gap;

        public CToolRow(IEnumerable<double> widths, double gap)
        {
            this.widths = widths.ToList();
            this.gap = Math.Max(0, gap);
        }

        public int Count => widths.Count;

        //this many sections are left of the gap. With one section there is none
        public int LeftOfGap => Count / 2;

        public double Gap => Count >= 2 ? gap : 0;

        public double Width => widths.Sum() + Gap;

        //like 3.1;3.1 in the profile
        public string Text => string.Join(";", widths.Select(width => width.ToString("0.####", CultureInfo.InvariantCulture)));

        /// <summary>
        /// Null when nothing usable is in the profile
        /// </summary>
        public static CToolRow FromText(string text, double gap)
        {
            List<double> widths = new List<double>();
            foreach (string word in (text ?? "").Split(';'))
            {
                if (double.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out double width) && width > 0) widths.Add(width);
            }
            return widths.Count == 0 ? null : new CToolRow(widths, gap);
        }

        /// <summary>
        /// More sections get the width of the last one
        /// </summary>
        public void SetCount(int count)
        {
            count = Math.Max(1, count);
            while (Count > count) widths.RemoveAt(Count - 1);
            while (Count < count) widths.Add(widths[Count - 1]);
        }

        /// <summary>
        /// Writes the places into the sections from that number on. The middle of the row is at the offset, + is right
        /// </summary>
        public void Place(CSection[] sections, int first, double offset)
        {
            double edge = offset - (Width * 0.5);
            for (int i = 0; i < Count; i++)
            {
                bool isAfterGap = i == LeftOfGap && Gap > 0.001;
                if (isAfterGap) edge += Gap;
                CSection section = sections[first + i];
                section.isApart = i == 0 || isAfterGap;
                section.positionLeft = edge;
                edge += widths[i];
                section.positionRight = edge;
            }
        }
    }
}
