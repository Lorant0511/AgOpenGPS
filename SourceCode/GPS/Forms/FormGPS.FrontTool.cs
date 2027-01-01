//Please, if you use this, share the improvements

using OpenTK.Graphics.OpenGL;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using AgOpenGPS.Core.Translations;

namespace AgOpenGPS
{
    /// <summary>
    /// An implement in front together with one behind, like a combination of mowers. Guidance uses one of them, the one that
    /// is set as the implement. "Front" is here the other one: its sections are in the list with their buttons, relays and delays,
    /// only their place and their color are their own
    /// </summary>
    public partial class FormGPS
    {
        //the picture from behind to ahead of the front implement, read once for all its sections
        private byte[] frontPixels = new byte[1];
        private int frontPixelsLeft, frontPixelsWide, frontPixelsHigh;
        private bool isFrontRead = false;

        //rows of the back buffer picture below the implement of the guidance
        private int frontRowsBehind = 0;

        //metres the front implement went, and where that was at the end of its last strips
        private double frontTravelled = 0;
        private vec2 frontMiddle;
        private readonly Dictionary<List<vec3>, double> frontPaintedAt = new Dictionary<List<vec3>, double>();

        //the ends of its sections in the field
        private void UpdateFrontPoints()
        {
            if (!tool.isFrontToo) return;
            double sine = Math.Sin(fixHeading);
            double cosine = Math.Cos(fixHeading);
            double easting = pivotAxlePos.easting + (sine * tool.frontLength);
            double northing = pivotAxlePos.northing + (cosine * tool.frontLength);
            for (int j = 0; j < tool.numOfSections; j++)
            {
                CSection front = section[j];
                if (!front.isFrontTool) continue;
                front.leftPoint = new vec2(easting + (cosine * front.positionLeft), northing - (sine * front.positionLeft));
                front.rightPoint = new vec2(easting + (cosine * front.positionRight), northing - (sine * front.positionRight));
            }

            vec2 before = frontMiddle;
            frontMiddle = new vec2(easting, northing);
            frontTravelled += glm.Distance(before, frontMiddle);
            foreach (CPatches strip in triStrip)
            {
                if (strip.isDrawing && strip.isFront) frontPaintedAt[strip.triangleList] = frontTravelled;
            }
            if (frontPaintedAt.Count <= 60) return;

            foreach (List<vec3> strip in new List<List<vec3>>(frontPaintedAt.Keys))
            {
                if (frontTravelled - frontPaintedAt[strip] > 50) frontPaintedAt.Remove(strip);
            }
        }

        private double FrontLookAhead(double seconds, double most)
        {
            return Math.Min(most, Math.Abs(avgSpeed) / 3.6 * 10 * seconds);
        }

        //the buttons stand like the implements: the front ones above the rear ones, at the left one for the whole row
        private Button btnFrontRow, btnRearRow;

        private Button RowButton(string name)
        {
            Button button = new Button
            {
                Name = name,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Tahoma", 11.25F, FontStyle.Bold, GraphicsUnit.Point),
                UseVisualStyleBackColor = false,
                Visible = false
            };
            button.Click += RowButton_Click;
            Controls.Add(button);
            return button;
        }

        private void RowButton_Click(object sender, EventArgs e)
        {
            if (!isJobStarted || !tool.isFrontToo) return;

            bool isFront = sender == btnFrontRow;
            int first = isFront ? 0 : tool.frontRow.Count;
            int count = isFront ? tool.frontRow.Count : tool.rearRow.Count;
            btnStates state = GetNextState(section[first].sectionBtnState);
            for (int j = first; j < first + count; j++)
                IndividualSectionAndButonToState(state, j, (Button)Controls.Find("btnSection" + (j + 1) + "Man", true)[0]);
        }

        private void HideRowButtons()
        {
            if (btnFrontRow == null) return;
            btnFrontRow.Visible = false;
            btnRearRow.Visible = false;
        }

        private void LineUpRows(int center, int top, int width, int height)
        {
            if (btnFrontRow == null)
            {
                btnFrontRow = RowButton("btnFrontRow");
                btnRearRow = RowButton("btnRearRow");
            }

            const int nameWidth = 110;
            int front = tool.frontRow.Count, rear = tool.rearRow.Count, most = Math.Max(front, rear);
            int wide = Math.Min((width - nameWidth) / most, 180);

            PlaceRowButton(btnFrontRow, gStr.gsFrontToolFrontRow, top - height - 4);
            PlaceRowButton(btnRearRow, gStr.gsFrontToolRearRow, top);

            for (int j = 0; j < front + rear; j++)
            {
                bool isFront = j < front;
                Control button = Controls.Find("btnSection" + (j + 1) + "Man", true)[0];
                int left = center - ((isFront ? front : rear) * wide / 2) + ((isFront ? j : j - front) * wide);
                button.SetBounds(left, isFront ? top - height - 4 : top, wide, height);
                button.BringToFront();
            }

            void PlaceRowButton(Button button, string text, int y)
            {
                button.Text = text;
                button.BackColor = isDay ? Color.Gainsboro : Color.DimGray;
                button.ForeColor = isDay ? Color.Black : Color.White;
                button.SetBounds(center - (most * wide / 2) - nameWidth - 4, y, nameWidth, height);
                button.Visible = true;
                button.BringToFront();
            }
        }

        private void ReadFrontPixels()
        {
            isFrontRead = true;
            //the picture begins at the implement that is farther back, 10 pixels are a metre
            double ahead = ((tool.frontLength - tool.GetHitchLengthFromVehiclePivot()) * 10) + frontRowsBehind;
            int bottom = Math.Max(0, Math.Min(297, (int)(ahead + FrontLookAhead(tool.lookAheadOffSetting, 160))));
            int top = Math.Max(bottom, Math.Min(298, (int)(ahead + FrontLookAhead(tool.lookAheadOnSetting, 200))));

            int left = 499, right = 0;
            for (int j = 0; j < tool.numOfSections; j++)
            {
                if (!section[j].isFrontTool) continue;
                left = Math.Min(left, section[j].rpSectionPosition);
                right = Math.Max(right, section[j].rpSectionPosition + section[j].rpSectionWidth);
            }
            frontPixelsLeft = Math.Max(0, Math.Min(498, left));
            frontPixelsWide = Math.Max(1, Math.Min(500, right) - frontPixelsLeft);
            frontPixelsHigh = top - bottom + 1;

            if (frontPixels.Length < frontPixelsWide * frontPixelsHigh) frontPixels = new byte[frontPixelsWide * frontPixelsHigh];
            GL.ReadPixels(frontPixelsLeft, bottom, frontPixelsWide, frontPixelsHigh, PixelFormat.Green, PixelType.UnsignedByte, frontPixels);
        }

        /// <summary>
        /// Is there something to do in front of it, inside the field. Call while the back buffer has the picture
        /// </summary>
        private bool IsFrontNeeded(CSection front)
        {
            if (bnd.bndList.Count > 0)
            {
                bool isLeftIn = bnd.IsPointInsideFenceArea(front.leftPoint);
                bool isRightIn = bnd.IsPointInsideFenceArea(front.rightPoint);
                front.isInBoundary = tool.isSectionOffWhenOut ? isLeftIn && isRightIn : isLeftIn || isRightIn;
                if (!front.isInBoundary)
                {
                    front.sectionOffTimer = 0;
                    return false;
                }
            }

            if (!isFrontRead) ReadFrontPixels();
            int from = Math.Max(0, Math.Min(frontPixelsWide - 1, front.rpSectionPosition - frontPixelsLeft));
            int to = Math.Max(from + 1, Math.Min(frontPixelsWide, front.rpSectionPosition + front.rpSectionWidth - frontPixelsLeft));

            int empty = 0;
            bool isHeadlandLine = false;
            for (int row = 0; row < frontPixelsHigh; row++)
            {
                for (int i = (row * frontPixelsWide) + from; i < (row * frontPixelsWide) + to; i++)
                {
                    if (frontPixels[i] == 0) empty++;
                    else if (frontPixels[i] == 250) isHeadlandLine = true;
                }
            }
            if (empty * 100 / ((to - from) * frontPixelsHigh) <= 100 - tool.minCoverage) return false;

            if (bnd.isHeadlandOn && bnd.isSectionControlledByHeadland && !isHeadlandLine
                && bnd.bndList.Count > 0 && bnd.bndList[0].hdLine.Count > 0)
            {
                double lookOn = FrontLookAhead(tool.lookAheadOnSetting, 200);
                double sine = Math.Sin(fixHeading) * lookOn * 0.1;
                double cosine = Math.Cos(fixHeading) * lookOn * 0.1;
                if (!bnd.IsPointInsideHeadArea(new vec2(front.leftPoint.easting + sine, front.leftPoint.northing + cosine))
                    && !bnd.IsPointInsideHeadArea(new vec2(front.rightPoint.easting + sine, front.rightPoint.northing + cosine)))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// How many points of a strip count for section control: not the last metres of the front implement,
        /// they are between the two implements now and that is where the one behind still has to work
        /// </summary>
        private int CountWithoutOwnPath(List<vec3> strip)
        {
            int count = strip.Count;
            if (!tool.isFrontToo || !frontPaintedAt.TryGetValue(strip, out double paintedAt)) return count;

            double skip = tool.frontLength - tool.GetHitchLengthFromVehiclePivot() + 3.0 - (frontTravelled - paintedAt);
            while (skip > 0 && count > 4)
            {
                skip -= glm.Distance(strip[count - 1], strip[count - 3]);
                count -= 2;
            }
            return count > 4 ? count : 0;
        }

        //from the last painted point to where it is now
        private void DrawFrontFollowUp()
        {
            if (!tool.isFrontToo) return;
            foreach (CPatches strip in triStrip)
            {
                if (!strip.isDrawing || !strip.isFront || strip.triangleList.Count < 3) continue;

                List<vec3> points = strip.triangleList;
                int count = points.Count;
                vec2 left = section[strip.currentStartSectionNum].leftPoint, right = section[strip.currentEndSectionNum].rightPoint;
                GL.Color4(tool.FrontColor.R, tool.FrontColor.G, tool.FrontColor.B, isDay ? (byte)152 : (byte)76);
                GL.Begin(PrimitiveType.TriangleStrip);
                GL.Vertex3(left.easting, left.northing, 0);
                GL.Vertex3(right.easting, right.northing, 0);
                GL.Vertex3(points[count - 2].easting, points[count - 2].northing, 0);
                GL.Vertex3(points[count - 1].easting, points[count - 1].northing, 0);
                GL.End();
            }
        }

        /// <summary>
        /// Number, places and width of the sections again, after the front implement was switched on, off or changed
        /// </summary>
        public void LoadSections()
        {
            tool.LoadSectionCount();
            if (tool.isSectionsNotZones)
            {
                SectionSetPosition();
                SectionCalcWidths();
            }
            else SectionCalcMulti();
        }

        /// <summary>
        /// Lines are planned with the width of both together. Call when the sections have their places
        /// </summary>
        private void ApplyFrontTool()
        {
            for (int j = 0; j < MAXSECTIONS; j++)
            {
                if (!tool.isFrontToo) section[j].isApart = false;
                bool isFront = tool.isFrontToo && j < tool.numOfSections && tool.IsOther(j);
                if (section[j].isFrontTool == isFront) continue;
                section[j].isFrontTool = isFront;
                //other strips from the next cycle on, also when the same sections stay on
                lastNumber = ulong.MaxValue;
            }

            if (!tool.isFrontToo)
            {
                //was it there before, then the offset is not the one of the settings
                if (tool.isOffsetOfBoth) tool.offset = Properties.ToolSettings.Default.setVehicle_toolOffset;
                tool.isOffsetOfBoth = false;
                return;
            }

            CTool.JoinFront(section, tool.numOfSections, tool.FirstSection, tool.LastSection, out double left, out double right, out tool.frontShare);
            tool.width = right - left;
            tool.offset = (left + right) * 0.5;
            tool.isOffsetOfBoth = true;
        }
    }
}
