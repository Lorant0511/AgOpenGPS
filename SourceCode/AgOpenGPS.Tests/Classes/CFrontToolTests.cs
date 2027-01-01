using AgOpenGPS.Properties;
using NUnit.Framework;
using System;
using System.IO;

namespace AgOpenGPS.Tests.Classes
{
    public class CFrontToolTests
    {
        private static CSection[] Sections(CToolRow front, double frontOffset, CToolRow rear, double rearOffset)
        {
            CSection[] sections = new CSection[front.Count + rear.Count];
            for (int j = 0; j < sections.Length; j++) sections[j] = new CSection();
            rear.Place(sections, 0, rearOffset);
            front.Place(sections, rear.Count, frontOffset);
            return sections;
        }

        //a mower in front, two behind with a gap that is a little narrower
        [TestCase("3", 0, 0, "3.1;3.1", 2.8, 0, 9.0, 2.8 / 3)]
        //one behind on the right side
        [TestCase("3", 0, 0, "3", 0, 2.9, 5.9, 2.9 / 3)]
        //one behind the other, and wider than it
        [TestCase("3", 0, 0, "3", 0, 0, 3.0, 0)]
        [TestCase("3", 0, 0.5, "6", 0, 0, 6.0, 0)]
        //several in front too
        [TestCase("1.5;1.5", 0, 0, "3.1;3.1", 2.8, 0, 9.0, 2.8 / 3)]
        //without a gap
        [TestCase("3", 0, 0, "3;3", 0, 0, 6.0, 0)]
        public void Both_WidthAndWorkedArea(string front, double frontGap, double frontOffset, string rear, double rearGap, double rearOffset, double width, double share)
        {
            CToolRow frontRow = CToolRow.FromText(front, frontGap), rearRow = CToolRow.FromText(rear, rearGap);
            CSection[] sections = Sections(frontRow, frontOffset, rearRow, rearOffset);
            CTool.JoinFront(sections, sections.Length, 0, rearRow.Count - 1, out double left, out double right, out double shareOfFront);
            Assert.That(right - left, Is.EqualTo(width).Within(1e-9));
            Assert.That(shareOfFront, Is.EqualTo(share).Within(1e-9));
            Assert.That(sections[0].paintShare, Is.EqualTo(1));
        }

        [Test]
        public void SprayerInFront_WithTheMiddleBehind()
        {
            CToolRow front = CToolRow.FromText("2.5;2.5;2.5;2.5;2.5;2.5", 2.5), rear = CToolRow.FromText("2.5", 0);
            CSection[] sections = Sections(front, 0, rear, 0);
            CTool.JoinFront(sections, 7, 1, 6, out double left, out double right, out double share);
            Assert.That(new[] { left, right, share }, Is.EqualTo(new[] { -8.75, 8.75, 1 }).Within(1e-9));
        }

        [Test]
        public void Place_LeavesTheGapOutInTheMiddle()
        {
            CSection[] sections = Sections(CToolRow.FromText("3", 1), 0, CToolRow.FromText("2;2;2;2", 1), 0.5);
            double[] lefts = Array.ConvertAll(sections, section => section.positionLeft);
            bool[] apart = Array.ConvertAll(sections, section => section.isApart);
            //with one section the gap does not count
            Assert.That(lefts, Is.EqualTo(new[] { -4, -2, 1, 3, -1.5 }).Within(1e-9));
            Assert.That(apart, Is.EqualTo(new[] { true, false, true, false, true }));
        }

        [Test]
        public void Names_BehindAreNumbersAndInFrontWithF()
        {
            string[] names = new string[6];
            for (int j = 0; j < names.Length; j++) names[j] = CTool.RowName(j, 3, 5);
            Assert.That(names, Is.EqualTo(new[] { "1", "2", "3", "1F", "2F", "6" }));
        }

        [Test]
        public void Row_KeepsItsWidthsInText()
        {
            CToolRow row = CToolRow.FromText("3.1;2.85", 2.8);
            row.SetCount(3);
            Assert.That(row.Text, Is.EqualTo("3.1;2.85;2.85"));
            row.SetCount(1);
            Assert.That(row.Text, Is.EqualTo("3.1"));
            Assert.That(row.Width, Is.EqualTo(3.1).Within(1e-9));
            Assert.That(CToolRow.FromText("", 1), Is.Null);
            Assert.That(CToolRow.FromText("x;0;-1", 1), Is.Null);
        }

        //until they are set: the normal sections, and the other one is 3 m
        [TestCase(true, 3, "3", "1;3;2")]
        [TestCase(false, 3, "1;3;2", "3")]
        [TestCase(true, 2, "3", "1;3")]
        public void Rows_BeginWithTheNormalSections(bool isRear, int count, string front, string rear)
        {
            ToolSettings settings = new ToolSettings
            {
                setTool_isToolRearFixed = isRear,
                setTool_isToolFront = !isRear,
                setVehicle_numSections = count,
                setSection_position1 = -3,
                setSection_position2 = -2,
                setSection_position3 = 1,
                setSection_position4 = 3
            };
            CTool.LoadRows(settings, out CToolRow frontRow, out CToolRow rearRow);
            Assert.That(frontRow.Text, Is.EqualTo(front));
            Assert.That(rearRow.Text, Is.EqualTo(rear));
        }

        [Test]
        public void Rows_FromZonesAndNotMoreThan16()
        {
            ToolSettings settings = new ToolSettings { setTool_isToolRearFixed = true, setTool_isSectionsNotZones = false, setTool_numSectionsMulti = 12, setTool_sectionWidthMulti = 0.5 };
            CTool.LoadRows(settings, out _, out CToolRow rear);
            Assert.That(rear.Text, Is.EqualTo("6"));

            settings.setTool_frontWidths = string.Join(";", new string[20]).Replace(";", "1;") + "1";
            settings.setTool_rearWidths = "2;2;2";
            CTool.LoadRows(settings, out CToolRow front, out rear);
            Assert.That(front.Count, Is.EqualTo(15));
            Assert.That(rear.Count, Is.EqualTo(1));
        }

        [TestCase(-2, 4.5, 0)]
        [TestCase(4, -2, 60)]
        [TestCase(40, -2, 150)]
        public void Picture_BeginsAtTheOneFartherBack(double hitch, double front, int rows)
        {
            Assert.That(CTool.RowsBehind(hitch, front), Is.EqualTo(rows));
        }

        [TestCase(true, false, true)]
        [TestCase(false, true, true)]
        [TestCase(false, false, false)]
        public void Both_OnlyWithAMountedOne(bool isRear, bool isFront, bool expected)
        {
            ToolSettings settings = new ToolSettings { setTool_isFrontToo = true, setTool_isToolRearFixed = isRear, setTool_isToolFront = isFront };
            Assert.That(CTool.HasBoth(settings), Is.EqualTo(expected));
        }

        [Test]
        public void ProfileWithoutFrontTool_DoesNotKeepTheOneBefore()
        {
            string saved = RegistrySettings.toolsDirectory;
            string savedName = RegistrySettings.toolProfileName;
            string directory = Path.Combine(Path.GetTempPath(), "AgOpenGPS_FrontTool_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            RegistrySettings.toolsDirectory = directory;
            try
            {
                ToolSettings settings = new ToolSettings { setTool_isFrontToo = true, setTool_frontWidths = "3.4", setTool_rearGap = 2.8 };
                settings.Save("Mower");
                settings.Load("Mower");
                Assert.That(settings.setTool_isFrontToo, Is.True);
                Assert.That(settings.setTool_frontWidths, Is.EqualTo("3.4"));
                Assert.That(settings.setTool_rearGap, Is.EqualTo(2.8));

                File.WriteAllText(Path.Combine(directory, "Old.xml"), "<?xml version=\"1.0\" encoding=\"utf-8\"?><configuration><userSettings><AgOpenGPS.Properties.ToolSettings>"
                    + "<setting name=\"setVehicle_toolWidth\" serializeAs=\"String\"><value>6</value></setting></AgOpenGPS.Properties.ToolSettings></userSettings></configuration>");
                settings.Load("Old");
                Assert.That(settings.setVehicle_toolWidth, Is.EqualTo(6));
                Assert.That(settings.setTool_isFrontToo, Is.False);
                Assert.That(settings.setTool_frontWidths, Is.Empty);
                Assert.That(settings.setTool_rearGap, Is.EqualTo(0));
            }
            finally
            {
                RegistrySettings.toolsDirectory = saved;
                RegistrySettings.toolProfileName = savedName;
                Directory.Delete(directory, true);
            }
        }
    }
}
