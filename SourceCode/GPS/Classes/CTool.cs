using AgOpenGPS.Core.Drawing;
using AgOpenGPS.Core.DrawLib;
using AgOpenGPS.Core.Models;
using OpenTK.Graphics.OpenGL;
using System;
using System.Collections.Generic;
using System.Drawing;

namespace AgOpenGPS
{
    public class CTool
    {
        private readonly FormGPS mf;

        public double width, halfWidth, contourWidth;
        public double farLeftPosition = 0;
        public double farLeftSpeed = 0;
        public double farRightPosition = 0;
        public double farRightSpeed = 0;

        public double overlap;
        public double trailingHitchLength, tankTrailingHitchLength, trailingToolToPivotLength;
        public double offset;

        public double lookAheadOffSetting, lookAheadOnSetting;
        public double turnOffDelay;

        public double lookAheadDistanceOnPixelsLeft, lookAheadDistanceOnPixelsRight;
        public double lookAheadDistanceOffPixelsLeft, lookAheadDistanceOffPixelsRight;

        public bool isToolTrailing, isToolTBT;
        public bool isToolRearFixed, isToolFrontFixed;

        public bool isMultiColoredSections, isSectionOffWhenOut;

        public double hitchLength;

        //mounted implements in front and behind. The sections behind come first, like without one in front.
        //One is the implement of the guidance, this is the place of the other one: metres from the rear axle, + offset is right
        public bool isFrontToo;
        public double frontLength, frontOffset;
        public CToolRow frontRow, rearRow;
        private bool isGuidedInFront;
        //the part of its width that is not worked again by the one of the guidance
        public double frontShare = 1;
        //a darker shade, where both worked the paint of the front one is still seen
        public Color FrontColor => Color.FromArgb(mf.sectionColorDay.R * 6 / 10, mf.sectionColorDay.G * 6 / 10, mf.sectionColorDay.B * 6 / 10);
        //offset is the middle of both together
        public bool isOffsetOfBoth = false;
        //the sections of the implement of the guidance, without another one these are all
        public int FirstSection => isFrontToo && isGuidedInFront ? rearRow.Count : 0;
        public int LastSection => isFrontToo && !isGuidedInFront ? rearRow.Count - 1 : numOfSections - 1;
        public bool IsOther(int section) => section < FirstSection || section > LastSection;
        //what is shown to the user: 1, 2, 3 and for those in front 1F, 2F
        public string SectionName(int section) => isFrontToo ? RowName(section, rearRow.Count, numOfSections) : (section + 1).ToString();
        public static string RowName(int section, int rear, int count) =>
            section >= rear && section < count ? (section - rear + 1) + "F" : (section + 1).ToString();

        //how many individual sections
        public int numOfSections;

        //used for super section off on
        public int minCoverage;

        public bool isLeftSideInHeadland = true, isRightSideInHeadland = true, isSectionsNotZones;

        //read pixel values
        public int rpXPosition;

        public int rpWidth;

        private double textRotate;

        public Color[] secColors = new Color[16];

        public int zones;
        public int[] zoneRanges = new int[9];

        public bool isDisplayTramControl;

        //Constructor called by FormGPS
        public CTool(FormGPS _f)
        {
            mf = _f;

            //from settings grab the vehicle specifics

            trailingToolToPivotLength = Properties.ToolSettings.Default.setTool_trailingToolToPivotLength;
            width = Properties.ToolSettings.Default.setVehicle_toolWidth;
            overlap = Properties.ToolSettings.Default.setVehicle_toolOverlap;

            offset = Properties.ToolSettings.Default.setVehicle_toolOffset;

            trailingHitchLength = Properties.ToolSettings.Default.setVehicle_toolTrailingHitchLength;
            tankTrailingHitchLength = Properties.ToolSettings.Default.setVehicle_tankTrailingHitchLength;
            hitchLength = Properties.ToolSettings.Default.setVehicle_hitchLength;

            isToolRearFixed = Properties.ToolSettings.Default.setTool_isToolRearFixed;
            isToolTrailing = Properties.ToolSettings.Default.setTool_isToolTrailing;
            isToolTBT = Properties.ToolSettings.Default.setTool_isToolTBT;
            isToolFrontFixed = Properties.ToolSettings.Default.setTool_isToolFront;
            LoadFrontTool();

            lookAheadOnSetting = Properties.ToolSettings.Default.setVehicle_toolLookAheadOn;
            lookAheadOffSetting = Properties.ToolSettings.Default.setVehicle_toolLookAheadOff;
            turnOffDelay = Properties.ToolSettings.Default.setVehicle_toolOffDelay;

            isSectionOffWhenOut = Properties.ToolSettings.Default.setTool_isSectionOffWhenOut;

            LoadSectionCount();

            minCoverage = (int)Properties.ToolSettings.Default.setVehicle_minCoverage;
            isMultiColoredSections = Properties.ToolSettings.Default.setColor_isMultiColorSections;

            secColors[0] = Properties.ToolSettings.Default.setColor_sec01.CheckColorFor255();
            secColors[1] = Properties.ToolSettings.Default.setColor_sec02.CheckColorFor255();
            secColors[2] = Properties.ToolSettings.Default.setColor_sec03.CheckColorFor255();
            secColors[3] = Properties.ToolSettings.Default.setColor_sec04.CheckColorFor255();
            secColors[4] = Properties.ToolSettings.Default.setColor_sec05.CheckColorFor255();
            secColors[5] = Properties.ToolSettings.Default.setColor_sec06.CheckColorFor255();
            secColors[6] = Properties.ToolSettings.Default.setColor_sec07.CheckColorFor255();
            secColors[7] = Properties.ToolSettings.Default.setColor_sec08.CheckColorFor255();
            secColors[8] = Properties.ToolSettings.Default.setColor_sec09.CheckColorFor255();
            secColors[9] = Properties.ToolSettings.Default.setColor_sec10.CheckColorFor255();
            secColors[10] = Properties.ToolSettings.Default.setColor_sec11.CheckColorFor255();
            secColors[11] = Properties.ToolSettings.Default.setColor_sec12.CheckColorFor255();
            secColors[12] = Properties.ToolSettings.Default.setColor_sec13.CheckColorFor255();
            secColors[13] = Properties.ToolSettings.Default.setColor_sec14.CheckColorFor255();
            secColors[14] = Properties.ToolSettings.Default.setColor_sec15.CheckColorFor255();
            secColors[15] = Properties.ToolSettings.Default.setColor_sec16.CheckColorFor255();

            string[] words = Properties.ToolSettings.Default.setTool_zones.Split(',');
            zones = int.Parse(words[0]);

            for (int i = 0; i < Math.Min(words.Length, zoneRanges.Length); i++)
            {
                zoneRanges[i] = int.Parse(words[i]);
            }

            isDisplayTramControl = Properties.ToolSettings.Default.setTool_isDisplayTramControl;
        }

        /// <summary>
        /// How far the picture for section control has to begin behind the implement of the guidance, 10 rows are a metre
        /// </summary>
        public static int RowsBehind(double hitchLength, double frontLength)
        {
            return (int)Math.Ceiling(Math.Max(0, Math.Min(15, hitchLength - frontLength)) * 10);
        }

        public void LoadFrontTool()
        {
            Properties.ToolSettings settings = Properties.ToolSettings.Default;
            isFrontToo = HasBoth(settings);
            isGuidedInFront = settings.setTool_isToolFront;
            //when the implement itself is in front, the other one is behind the axle
            frontLength = isGuidedInFront ? -settings.setTool_frontLength : settings.setTool_frontLength;
            frontOffset = settings.setTool_frontOffset;
            LoadRows(settings, out frontRow, out rearRow);
        }

        /// <summary>
        /// One implement is in front and one behind, only when they are mounted
        /// </summary>
        public static bool HasBoth(Properties.ToolSettings settings)
        {
            return settings.setTool_isFrontToo && (settings.setTool_isToolRearFixed || settings.setTool_isToolFront);
        }

        public void LoadSectionCount()
        {
            Properties.ToolSettings settings = Properties.ToolSettings.Default;
            isSectionsNotZones = isFrontToo || settings.setTool_isSectionsNotZones;
            numOfSections = isFrontToo ? frontRow.Count + rearRow.Count
                : isSectionsNotZones ? settings.setVehicle_numSections : settings.setTool_numSectionsMulti;
        }

        /// <summary>
        /// The sections of both. Until they are set the one of the guidance has those of the normal page, and the other one is 3 m wide
        /// </summary>
        public static void LoadRows(Properties.ToolSettings settings, out CToolRow front, out CToolRow rear)
        {
            front = CToolRow.FromText(settings.setTool_frontWidths, settings.setTool_frontGap);
            rear = CToolRow.FromText(settings.setTool_rearWidths, settings.setTool_rearGap);
            if (front == null) front = settings.setTool_isToolFront ? NormalRow(settings) : new CToolRow(new[] { 3.0 }, 0);
            if (rear == null) rear = settings.setTool_isToolFront ? new CToolRow(new[] { 3.0 }, 0) : NormalRow(settings);
            if (front.Count > MaxSections - 1) front.SetCount(MaxSections - 1);
            if (front.Count + rear.Count > MaxSections) rear.SetCount(MaxSections - front.Count);
        }

        //both together
        public const int MaxSections = 16;

        private static CToolRow NormalRow(Properties.ToolSettings settings)
        {
            if (!settings.setTool_isSectionsNotZones)
                return new CToolRow(new[] { Math.Max(0.2, settings.setTool_numSectionsMulti * settings.setTool_sectionWidthMulti) }, 0);

            decimal[] edges = { settings.setSection_position1, settings.setSection_position2, settings.setSection_position3, settings.setSection_position4,
                settings.setSection_position5, settings.setSection_position6, settings.setSection_position7, settings.setSection_position8,
                settings.setSection_position9, settings.setSection_position10, settings.setSection_position11, settings.setSection_position12,
                settings.setSection_position13, settings.setSection_position14, settings.setSection_position15, settings.setSection_position16,
                settings.setSection_position17 };
            List<double> widths = new List<double>();
            for (int j = 0; j < settings.setVehicle_numSections && j < MaxSections; j++)
            {
                double width = (double)(edges[j + 1] - edges[j]);
                if (width > 0.01) widths.Add(width);
            }
            if (widths.Count == 0) widths.Add(3);
            return new CToolRow(widths, 0);
        }

        public static int CountSections(Properties.ToolSettings settings)
        {
            if (!HasBoth(settings)) return settings.setVehicle_numSections;
            LoadRows(settings, out CToolRow front, out CToolRow rear);
            return front.Count + rear.Count;
        }

        /// <summary>
        /// The places of all sections, behind first
        /// </summary>
        public void PlaceRows(CSection[] sections)
        {
            double guided = Properties.ToolSettings.Default.setVehicle_toolOffset;
            foreach (CSection section in sections) section.positionLeft = section.positionRight = 0;
            rearRow.Place(sections, 0, isGuidedInFront ? frontOffset : guided);
            frontRow.Place(sections, rearRow.Count, isGuidedInFront ? guided : frontOffset);
        }

        /// <summary>
        /// The ends of both implements together, and how much of the other one the one of the guidance does not work again.
        /// That share is written into the sections too
        /// </summary>
        public static void JoinFront(CSection[] sections, int count, int first, int last, out double left, out double right, out double share)
        {
            left = double.MaxValue;
            right = double.MinValue;
            double alone = 0, whole = 0;
            for (int j = 0; j < count; j++)
            {
                CSection other = sections[j];
                left = Math.Min(left, other.positionLeft);
                right = Math.Max(right, other.positionRight);
                other.paintShare = 1;
                if (j >= first && j <= last) continue;

                double width = other.positionRight - other.positionLeft, again = 0;
                for (int i = first; i <= last; i++)
                    again += Math.Max(0, Math.Min(other.positionRight, sections[i].positionRight) - Math.Max(other.positionLeft, sections[i].positionLeft));
                if (width > 0) other.paintShare = Math.Max(0, 1 - (again / width));
                alone += other.paintShare * width;
                whole += width;
            }
            share = whole > 0 ? alone / whole : 1;
        }

        /// <summary>
        /// The same for a strip that is painted over some sections
        /// </summary>
        public double ShareOfStrip(int start, int end)
        {
            double alone = 0, whole = 0;
            for (int j = start; j <= end; j++)
            {
                double width = mf.section[j].positionRight - mf.section[j].positionLeft;
                alone += mf.section[j].paintShare * width;
                whole += width;
            }
            return whole > 0 ? alone / whole : 1;
        }

        /// <summary>
        /// How much of a loaded strip counts for the worked area, the front one is known by its color
        /// </summary>
        public double ShareOfPaint(vec3 color)
        {
            return isFrontToo && (int)color.easting == FrontColor.R && (int)color.northing == FrontColor.G && (int)color.heading == FrontColor.B
                ? frontShare : 1;
        }

        public double GetHitchLengthFromVehiclePivot()
        {
            double pivotToHitch = hitchLength;

            if (mf.vehicle.VehicleConfig.Type == VehicleType.Articulated && !glm.IsZero(pivotToHitch))
            {
                double halfWheelbase = 0.5 * mf.vehicle.VehicleConfig.Wheelbase;

                if (!glm.IsZero(halfWheelbase))
                {
                    pivotToHitch += Math.Sign(pivotToHitch) * halfWheelbase;
                }
            }

            return pivotToHitch;
        }

        public double GetHitchHeadingFromVehiclePivot(double pivotToHitchLength)
        {
            double hitchHeading = mf.fixHeading;

            if (mf.vehicle.VehicleConfig.Type == VehicleType.Articulated && !glm.IsZero(pivotToHitchLength))
            {
                double steerAngleDegrees = mf.timerSim.Enabled ? mf.sim.steerAngle : mf.mc.actualSteerAngleDegrees;
                double articulationRadians = glm.toRadians(steerAngleDegrees);

                // The hitch translation already starts from the averaged vehicle heading
                // (fixHeading). Applying the full rear-frame deflection on top of that
                // over-rotates the hitch, so scale the articulation once more to keep the
                // lateral movement aligned with the rear frame.
                double rearHeadingOffset = 0.25 * articulationRadians;

                if (pivotToHitchLength > 0)
                {
                    hitchHeading += rearHeadingOffset;
                }
                else
                {
                    hitchHeading -= rearHeadingOffset;
                }

                hitchHeading = NormalizeAngle(hitchHeading);
            }

            return hitchHeading;
        }

        private static double NormalizeAngle(double angle)
        {
            if (angle < 0)
            {
                angle = (angle % glm.twoPI) + glm.twoPI;
            }
            else if (angle >= glm.twoPI)
            {
                angle %= glm.twoPI;
            }

            return angle;
        }

        private static void DrawHitch(double trailingTank)
        {
            XyCoord[] vertices = {
                new XyCoord(-0.57, trailingTank),
                new XyCoord(0.0, 0.0),
                new XyCoord(0.57, trailingTank)
            };
            LineStyle backgroundLineStyle = new LineStyle(6.0f, Colors.Black);
            LineStyle foregroundLineStyle = new LineStyle(1.0f, Colors.HitchColor);
            GLW.DrawLineLoopPrimitiveLayered(vertices, backgroundLineStyle, foregroundLineStyle);
        }

        private void DrawTrailingHitch(double trailingTool)
        {
            XyCoord[] vertices = {
                new XyCoord(-0.65 + mf.tool.offset, trailingTool),
                new XyCoord(0.0, 0.0),
                new XyCoord(0.65 + mf.tool.offset, trailingTool)
            };
            LineStyle backgroundLineStyle = new LineStyle(6.0f, Colors.Black);
            LineStyle foregroundLineStyle = new LineStyle(1.0f, Colors.HitchTrailingColor);
            GLW.DrawLineLoopPrimitiveLayered(vertices, backgroundLineStyle, foregroundLineStyle);
        }

        /// <summary>
        /// Drawn at the rear axle. Its sections color is the same as behind, with a frame in the color of its paint
        /// </summary>
        private void DrawFrontTool(double hite)
        {
            GL.PushMatrix();
            GL.Rotate(glm.toDegrees(-mf.fixHeading), 0.0, 0.0, 1.0);

            double wheelbase = mf.vehicle.VehicleConfig.Wheelbase;
            if (frontLength > wheelbase)
            {
                XyCoord[] arms = {
                    new XyCoord(-0.35, wheelbase),
                    new XyCoord(-0.35, frontLength),
                    new XyCoord(0.35, frontLength),
                    new XyCoord(0.35, wheelbase)
                };
                GLW.DrawLineLoopPrimitiveLayered(arms, new LineStyle(6.0f, Colors.Black), new LineStyle(1.0f, Colors.HitchRigidColor));
            }

            //the working line is on the side of the vehicle
            for (int j = 0; j < numOfSections; j++)
            {
                CSection front = mf.section[j];
                if (!front.isFrontTool) continue;
                if (front.isSectionOn)
                {
                    if (front.sectionBtnState != btnStates.Auto) GL.Color3(0.97, 0.97, 0);
                    else if (front.isMappingOn) GL.Color3(0.0f, 0.95f, 0.0f);
                    else GL.Color3(0.970f, 0.30f, 0.970f);
                }
                else if (front.isMappingOn) GL.Color3(0.00f, 0.250f, 0.97f);
                else GL.Color3(0.950f, 0.2f, 0.2f);

                bool isBehind = frontLength < 0;
                double away = isBehind ? -hite : hite;
                //always the same way round
                double one = isBehind ? front.positionLeft : front.positionRight;
                double two = isBehind ? front.positionRight : front.positionLeft;
                XyCoord[] vertices = {
                    new XyCoord(one, frontLength),
                    new XyCoord(one, frontLength + (away * 0.7)),
                    new XyCoord((one + two) * 0.5, frontLength + away),
                    new XyCoord(two, frontLength + (away * 0.7)),
                    new XyCoord(two, frontLength),
                };
                GL.LineWidth(2);
                GLW.DrawTriangleFanPrimitive(vertices);
                GL.LineWidth(4);
                GL.Color3(FrontColor.R, FrontColor.G, FrontColor.B);
                GLW.DrawLineLoopPrimitive(vertices);
            }
            GL.LineWidth(2);
            GL.PopMatrix();
        }

        public void DrawTool()
        {
            //translate and rotate at pivot axle
            GL.Translate(mf.pivotAxlePos.easting, mf.pivotAxlePos.northing, 0);
            GL.PushMatrix();

            //translate down to the hitch pin
            double pivotToHitchLength = GetHitchLengthFromVehiclePivot();
            double hitchHeading = GetHitchHeadingFromVehiclePivot(pivotToHitchLength);
            GL.Translate(
                Math.Sin(hitchHeading) * pivotToHitchLength,
                Math.Cos(hitchHeading) * pivotToHitchLength,
                0);

            //settings doesn't change trailing hitch length if set to rigid, so do it here
            double trailingTank, trailingTool;
            if (isToolTrailing)
            {
                trailingTank = tankTrailingHitchLength;
                trailingTool = trailingHitchLength;
            }
            else { trailingTank = 0; trailingTool = 0; }

            // if there is a trailing tow between hitch
            if (isToolTBT && isToolTrailing)
            {
                //rotate to tank heading
                GL.Rotate(glm.toDegrees(-mf.tankPos.heading), 0.0, 0.0, 1.0);

                DrawHitch(trailingTank);

                GL.Color4(1, 1, 1, 0.75);
                XyCoord toolAxleCenter = new XyCoord(0.0, trailingTank);
                XyDelta deltaToU1V1 = new XyDelta(1.5, 1.0);
                mf.VehicleTextures.ToolAxle.DrawCentered(toolAxleCenter, deltaToU1V1);

                //move down the tank hitch, unwind, rotate to section heading
                GL.Translate(0.0, trailingTank, 0.0);
                GL.Rotate(glm.toDegrees(mf.tankPos.heading), 0.0, 0.0, 1.0);
            }
            GL.Rotate(glm.toDegrees(-mf.toolPivotPos.heading), 0.0, 0.0, 1.0);

            //draw the hitch if trailing
            if (isToolTrailing)
            {
                DrawTrailingHitch(trailingTool);

                if (Math.Abs(trailingToolToPivotLength) > 1 && mf.camera.camSetDistance > -100)
                {
                    textRotate += (mf.sim.stepDistance);
                    GL.Color4(1, 1, 1, 0.75);
                    XyCoord rightTire00 = new XyCoord(0.75 + offset, trailingTool + 0.51);
                    XyCoord rightTire11 = new XyCoord(1.4 + offset, trailingTool - 0.51);
                    XyCoord leftTire00 = new XyCoord(-0.75 + offset, trailingTool + 0.51);
                    XyCoord lefttTire11 = new XyCoord(-1.4 + offset, trailingTool - 0.51);
                    mf.VehicleTextures.Tire.Draw(rightTire00, rightTire11);
                    mf.VehicleTextures.Tire.Draw(leftTire00, lefttTire11);
                }
                trailingTool -= trailingToolToPivotLength;
            }

            if (mf.isJobStarted)
            {
                //look ahead lines
                GL.LineWidth(3);
                GL.Begin(PrimitiveType.Lines);

                //lookahead section on
                GL.Color3(0.20f, 0.7f, 0.2f);
                GL.Vertex3(mf.tool.farLeftPosition, (mf.tool.lookAheadDistanceOnPixelsLeft) * 0.1 + trailingTool, 0);
                GL.Vertex3(mf.tool.farRightPosition, (mf.tool.lookAheadDistanceOnPixelsRight) * 0.1 + trailingTool, 0);

                //lookahead section off
                GL.Color3(0.70f, 0.2f, 0.2f);
                GL.Vertex3(mf.tool.farLeftPosition, (mf.tool.lookAheadDistanceOffPixelsLeft) * 0.1 + trailingTool, 0);
                GL.Vertex3(mf.tool.farRightPosition, (mf.tool.lookAheadDistanceOffPixelsRight) * 0.1 + trailingTool, 0);

                if (mf.vehicle.isHydLiftOn)
                {
                    GL.Color3(0.70f, 0.2f, 0.72f);
                    GL.Vertex3(mf.section[FirstSection].positionLeft, (mf.vehicle.hydLiftLookAheadDistanceLeft * 0.1) + trailingTool, 0);
                    GL.Vertex3(mf.section[LastSection].positionRight, (mf.vehicle.hydLiftLookAheadDistanceRight * 0.1) + trailingTool, 0);
                }

                GL.End();
            }

            //draw the sections
            GL.LineWidth(2);

            double hite = mf.camera.camSetDistance / -250;
            if (hite > 4) hite = 4;
            if (hite < 1) hite = 1;

            //TooDoo
            //hite = 0.2;

            for (int j = 0; j < numOfSections; j++)
            {
                if (mf.section[j].isFrontTool) continue;

                //if section is on, green, if off, red color
                if (mf.section[j].isSectionOn)
                {
                    if (mf.section[j].sectionBtnState == btnStates.Auto)
                    {
                        //GL.Color3(0.0f, 0.9f, 0.0f);
                        if (mf.section[j].isMappingOn) GL.Color3(0.0f, 0.95f, 0.0f);
                        else GL.Color3(0.970f, 0.30f, 0.970f);
                    }
                    else GL.Color3(0.97, 0.97, 0);
                }
                else
                {
                    if (!mf.section[j].isMappingOn) GL.Color3(0.950f, 0.2f, 0.2f);
                    else GL.Color3(0.00f, 0.250f, 0.97f);
                    //GL.Color3(0.7f, 0.2f, 0.2f);
                }

                double mid = (mf.section[j].positionRight - mf.section[j].positionLeft) / 2 + mf.section[j].positionLeft;
                XyCoord[] vertices = {
                    new XyCoord(mf.section[j].positionLeft, trailingTool),
                    new XyCoord(mf.section[j].positionLeft, trailingTool - hite),
                    new XyCoord(mid, trailingTool - hite * 1.5),
                    new XyCoord(mf.section[j].positionRight, trailingTool - hite),
                    new XyCoord(mf.section[j].positionRight, trailingTool),
                };
                GLW.DrawTriangleFanPrimitive(vertices);

                if (mf.camera.camSetDistance > -width * 200)
                {
                    GLW.SetColor(Colors.Black);
                    GLW.DrawLineLoopPrimitive(vertices);
                }
            }

            //zones
            if (!isSectionsNotZones && zones > 0 && mf.camera.camSetDistance > -150)
            {
                //GL.PointSize(8);

                GL.Begin(PrimitiveType.Lines);
                for (int i = 1; i < zones; i++)
                {
                    GL.Color3(0.5f, 0.80f, 0.950f);
                    GL.Vertex3(mf.section[zoneRanges[i]].positionLeft, trailingTool - 0.4, 0);
                    GL.Vertex3(mf.section[zoneRanges[i]].positionLeft, trailingTool + 0.2, 0);
                }

                GL.End();
            }

            //tram Dots
            if (isDisplayTramControl && mf.tram.displayMode != 0)
            {
                if (mf.camera.camSetDistance > -300)
                {
                    if (mf.camera.camSetDistance > -100)
                        GL.PointSize(12);
                    else GL.PointSize(8);

                    ColorRgba rightMarkerColor = ((mf.tram.controlByte) & 1) != 0 ? Colors.TramMarkerOnColor : Colors.Black;
                    ColorRgba leftMarkerColor = ((mf.tram.controlByte) & 2) != 0 ? Colors.TramMarkerOnColor : Colors.Black;
                    double rightX = mf.tram.isOuter ? farRightPosition - mf.tram.halfWheelTrack : mf.tram.halfWheelTrack;
                    double leftX = mf.tram.isOuter ? farLeftPosition + mf.tram.halfWheelTrack : -mf.tram.halfWheelTrack;
                    // section markers
                    GL.Begin(PrimitiveType.Points);
                    GLW.SetColor(rightMarkerColor);
                    GL.Vertex3(rightX, trailingTool, 0);
                    GLW.SetColor(leftMarkerColor);
                    GL.Vertex3(leftX, trailingTool, 0);
                    GL.End();
                }
            }

            GL.PopMatrix();

            if (isFrontToo) DrawFrontTool(hite);
        }
    }
}