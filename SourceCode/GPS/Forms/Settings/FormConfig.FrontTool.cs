//Please, if you use this, share the improvements

using AgOpenGPS.Controls;
using AgOpenGPS.Forms;
using AgOpenGPS.Core.Models;
using AgOpenGPS.Core.Translations;
using AgOpenGPS.Properties;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace AgOpenGPS
{
    /// <summary>
    /// The settings of an implement in front together with one behind. One of them is the normal implement, the other one
    /// has its switch and offset on a page of its own. The sections of both are in two rows, like the vehicle seen from above
    /// </summary>
    public partial class FormConfig
    {
        private TabPage tabTFront;
        private Button btnSubFront, btnFrontZero;
        private CheckBox chkFrontToo;
        private RadioButton rbtnFrontLeft, rbtnFrontRight;
        private NudlessNumericUpDown nudFrontLength, nudFrontOffset;
        private Label lblFrontToo, lblFrontOffset;

        //the page with the sections: in front and behind
        private Panel panelRows;
        private readonly RowControls[] rows = new RowControls[2];
        private bool isShowingRows;

        private class RowControls
        {
            public ComboBox count;
            public Label[] numbers;
            public NudlessNumericUpDown[] widths;
            public Label gapName;
            public NudlessNumericUpDown gap;
        }

        private void BuildFrontTool()
        {
            //the window can be larger than designed, with the screen scaling of Windows
            SizeF scale = new SizeF(picboxToolHitch.Width / 838F, picboxToolHitch.Height / 407F);

            //in the menu where a trailing implement has the distance to its wheels
            btnSubFront = new Button();
            btnSubFront.Name = "btnSubFront";
            btnSubFront.BackColor = btnSubPivot.BackColor;
            btnSubFront.Dock = DockStyle.Top;
            btnSubFront.FlatStyle = FlatStyle.Flat;
            btnSubFront.FlatAppearance.BorderSize = 0;
            btnSubFront.Image = Resources.ConS_ImplementFront;
            btnSubFront.ImageAlign = btnSubPivot.ImageAlign;
            btnSubFront.Padding = btnSubPivot.Padding;
            btnSubFront.Size = btnSubPivot.Size;
            btnSubFront.Click += (sender, e) =>
            {
                ClearToolSubBackgrounds();
                tab1.SelectedTab = tabTFront;
                btnSubFront.BackColor = SystemColors.GradientActiveCaption;
            };
            panelToolSubMenu.Controls.Add(btnSubFront);
            panelToolSubMenu.Controls.SetChildIndex(btnSubFront, panelToolSubMenu.Controls.GetChildIndex(btnSubPivot));
            rbtnFixedRear.CheckedChanged += (sender, e) => ShowPivotMenu();
            rbtnFront.CheckedChanged += (sender, e) => ShowPivotMenu();

            tabTFront = new TabPage();
            tabTFront.Name = "tabTFront";
            tabTFront.BackColor = tabToolOffset.BackColor;
            tabTFront.Enter += (sender, e) => ShowFrontPage();
            tabTFront.Leave += (sender, e) => ToolSettings.Default.Save();
            tab1.Controls.Add(tabTFront);

            lblFrontToo = FrontLabel(gStr.gsFrontToolToo, 130, 6, 600);
            chkFrontToo = new CheckBox();
            chkFrontToo.Appearance = Appearance.Button;
            chkFrontToo.FlatStyle = FlatStyle.Flat;
            chkFrontToo.FlatAppearance.CheckedBackColor = Color.LightGreen;
            chkFrontToo.Image = Resources.ToolChkFrontRear;
            chkFrontToo.Location = new Point(275, 36);
            chkFrontToo.Size = new Size(309, 152);
            chkFrontToo.Click += (sender, e) =>
            {
                ToolSettings.Default.setTool_isFrontToo = chkFrontToo.Checked;
                CheckFrontTool();
                ShowFrontPage();
            };
            tabTFront.Controls.Add(chkFrontToo);

            string unit = " (" + (mf.isMetric ? "cm" : "inch") + ")";
            //the same as on the page with the offset
            lblFrontOffset = FrontLabel(gStr.gsFrontToolOffset + unit, 253, 210, 354);
            btnFrontZero = new Button();
            btnFrontZero.FlatStyle = FlatStyle.Flat;
            btnFrontZero.FlatAppearance.BorderSize = 0;
            btnFrontZero.Image = Resources.SteerZero;
            btnFrontZero.Location = new Point(279, 240);
            btnFrontZero.Size = new Size(114, 52);
            btnFrontZero.Click += (sender, e) => SetFrontOffset(0);
            tabTFront.Controls.Add(btnFrontZero);
            nudFrontOffset = FrontNumber(467, 240, tabTFront);
            nudFrontOffset.Click += (sender, e) =>
            {
                if (nudFrontOffset.ShowKeypad(this)) SetFrontOffset(rbtnFrontLeft.Checked ? -1 : 1);
            };
            rbtnFrontLeft = FrontSide(Resources.ToolOffsetFrontLeft, 253, -1);
            rbtnFrontRight = FrontSide(Resources.ToolOffsetFrontRight, 441, 1);
            tabTFront.Scale(scale);

            nudFrontLength = FrontNumber(475, 407, tabTHitch);
            nudFrontLength.Click += (sender, e) =>
            {
                if (!nudFrontLength.ShowKeypad(this)) return;
                ToolSettings.Default.setTool_frontLength = (double)nudFrontLength.Value * mf.inchOrCm2m;
                mf.tool.LoadFrontTool();
            };
            nudFrontLength.BringToFront();
            nudFrontLength.Scale(scale);

            BuildRows(scale);
        }

        private Label FrontLabel(string text, int left, int top, int width)
        {
            Label label = new Label();
            label.Text = text;
            label.Location = new Point(left, top);
            label.Size = new Size(width, 26);
            label.Font = new Font("Tahoma", 14F, FontStyle.Regular, GraphicsUnit.Point);
            label.TextAlign = ContentAlignment.MiddleCenter;
            tabTFront.Controls.Add(label);
            return label;
        }

        private static NudlessNumericUpDown FrontNumber(int left, int top, Control page)
        {
            NudlessNumericUpDown number = new NudlessNumericUpDown();
            number.BackColor = Color.AliceBlue;
            number.Font = new Font("Tahoma", 27.75F, FontStyle.Bold, GraphicsUnit.Point);
            number.InterceptArrowKeys = false;
            number.ReadOnly = true;
            number.Maximum = 3000;
            number.Location = new Point(left, top);
            number.Size = new Size(114, 52);
            number.TextAlign = HorizontalAlignment.Center;
            number.Controls[0].Enabled = false;
            page.Controls.Add(number);
            return number;
        }

        private RadioButton FrontSide(Image image, int left, int sign)
        {
            RadioButton button = new RadioButton();
            button.Appearance = Appearance.Button;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.CheckedBackColor = Color.LightGreen;
            button.Image = image;
            button.Location = new Point(left, 310);
            button.Size = new Size(166, 218);
            button.Click += (sender, e) => SetFrontOffset(sign);
            tabTFront.Controls.Add(button);
            return button;
        }

        //left is -1, right is 1
        private void SetFrontOffset(int sign)
        {
            ToolSettings.Default.setTool_frontOffset = sign * (double)nudFrontOffset.Value * mf.inchOrCm2m;
            FrontToolChanged();
            ShowFrontPage();
        }

        private void ShowFrontPage()
        {
            ToolSettings settings = ToolSettings.Default;
            chkFrontToo.Checked = settings.setTool_isFrontToo;
            lblFrontToo.Text = settings.setTool_isToolFront ? gStr.gsFrontToolBehind : gStr.gsFrontToolToo;
            foreach (Control control in new Control[] { lblFrontOffset, btnFrontZero, nudFrontOffset, rbtnFrontLeft, rbtnFrontRight })
                control.Visible = chkFrontToo.Checked;

            ShowWidth(nudFrontOffset, Math.Abs(settings.setTool_frontOffset));
            rbtnFrontLeft.Image = settings.setTool_isToolFront ? Resources.ToolOffsetNegativeLeft : Resources.ToolOffsetFrontLeft;
            rbtnFrontRight.Image = settings.setTool_isToolFront ? Resources.ToolOffsetPositiveRight : Resources.ToolOffsetFrontRight;
            rbtnFrontLeft.Checked = settings.setTool_frontOffset < 0;
            rbtnFrontRight.Checked = settings.setTool_frontOffset > 0;
        }

        private void ShowWidth(NudlessNumericUpDown number, double metres)
        {
            decimal value = (decimal)Math.Round(metres * mf.m2InchOrCm);
            number.Value = Math.Max(number.Minimum, Math.Min(number.Maximum, value));
        }

        /// <summary>
        /// After the switch of the front implement or the attachment behind was changed. Without a front implement nothing happens
        /// </summary>
        private void CheckFrontTool()
        {
            ToolSettings settings = ToolSettings.Default;
            bool wasFrontToo = mf.tool.isFrontToo;
            if (wasFrontToo == CTool.HasBoth(settings))
            {
                //from behind to the front or back, then the other one is at the other end
                if (wasFrontToo) FrontToolChanged();
                return;
            }

            //the sections are other ones now, so none of them stays on
            if (mf.isJobStarted)
            {
                if (mf.autoBtnState == btnStates.Auto) mf.btnSectionMasterAuto.PerformClick();
                if (mf.manualBtnState == btnStates.On) mf.btnSectionMasterManual.PerformClick();
            }
            mf.AllSectionsAndButtonsToState(btnStates.Off);

            FrontToolChanged();
            mf.SendRelaySettingsToMachineModule();
        }

        //what is set counts at once
        private void FrontToolChanged()
        {
            mf.tool.LoadFrontTool();
            mf.LoadSections();
            ToolSettings.Default.setVehicle_toolWidth = mf.tool.width;

            if (mf.tool.isSectionsNotZones) mf.LineUpIndividualSectionBtns();
            else
            {
                mf.HideSections();
                mf.LineUpAllZoneButtons();
            }
        }

        //page with the attachment and its distances
        private void ShowFrontLength()
        {
            nudFrontLength.Visible = mf.tool.isFrontToo;
            if (!mf.tool.isFrontToo) return;

            //the same picture for both, the left number is behind the axle
            bool isBehind = ToolSettings.Default.setTool_isToolFront;
            int behind = 184 * picboxToolHitch.Width / 838, ahead = 475 * picboxToolHitch.Width / 838;
            nudDrawbarLength.Left = isBehind ? ahead : behind;
            nudFrontLength.Left = isBehind ? behind : ahead;
            picboxToolHitch.BackgroundImage = Resources.ToolHitchPageFrontRear;
            ShowWidth(nudFrontLength, ToolSettings.Default.setTool_frontLength);
        }

        //made for the size of the page in the designer, 859 wide
        private void BuildRows(SizeF scale)
        {
            panelRows = new Panel();
            panelRows.Name = "panelRows";
            panelRows.Size = new Size(859, 314);
            panelRows.Visible = false;

            BuildRow(0, gStr.gsFrontToolFront, 2);
            BuildRow(1, gStr.gsFrontToolRear, 170);

            PictureBox vehicle = new PictureBox();
            vehicle.Image = TractorBitmaps.GetPreview(VehicleSettings.Default.setBrand_TBrand);
            vehicle.SizeMode = PictureBoxSizeMode.Zoom;
            vehicle.SetBounds(384, 130, 90, 84);
            panelRows.Controls.Add(vehicle);

            tabTSections.Controls.Add(panelRows);
            panelRows.Scale(scale);
            panelRows.BringToFront();
        }

        private void BuildRow(int index, string name, int top)
        {
            RowControls row = rows[index] = new RowControls();

            Label title = RowLabel(name + " (" + (mf.isMetric ? "cm" : "inch") + ")", 18F);
            title.TextAlign = ContentAlignment.MiddleLeft;
            title.ForeColor = Color.DarkGreen;
            title.SetBounds(8, top, 360, 46);

            Label countName = RowLabel(gStr.gsSections, 14F);
            countName.TextAlign = ContentAlignment.MiddleRight;
            countName.SetBounds(560, top, 200, 46);

            row.count = new ComboBox();
            row.count.DropDownStyle = ComboBoxStyle.DropDownList;
            row.count.BackColor = cboxNumSections.BackColor;
            row.count.FlatStyle = cboxNumSections.FlatStyle;
            row.count.Font = new Font("Tahoma", 20F, FontStyle.Bold, GraphicsUnit.Point);
            row.count.SetBounds(770, top + 2, 74, 42);
            row.count.SelectedIndexChanged += (sender, e) =>
            {
                if (isShowingRows) return;
                Row(index).SetCount(row.count.SelectedIndex + 1);
                RowsChanged();
            };
            panelRows.Controls.Add(row.count);

            row.numbers = new Label[CTool.MaxSections - 1];
            row.widths = new NudlessNumericUpDown[CTool.MaxSections - 1];
            for (int i = 0; i < row.widths.Length; i++)
            {
                int number = i;
                row.numbers[i] = RowLabel("", 16F);
                row.numbers[i].BackColor = Color.LightGreen;
                row.numbers[i].BorderStyle = BorderStyle.FixedSingle;
                row.numbers[i].Top = top + 56;
                row.widths[i] = RowWidth(top + 86, mf.isMetric ? 2 : 1);
                row.widths[i].Click += (sender, e) => EnterWidth(row.widths[number], index, metres => Row(index).widths[number] = metres);
            }

            row.gapName = RowLabel(gStr.gsFrontToolGap, 12F);
            row.gapName.BackColor = Color.Gainsboro;
            row.gapName.BorderStyle = BorderStyle.FixedSingle;
            row.gapName.Top = top + 56;
            row.gap = RowWidth(top + 86, 0);
            row.gap.Click += (sender, e) => EnterWidth(row.gap, index, metres => Row(index).gap = metres);
        }

        private CToolRow Row(int index) => index == 0 ? mf.tool.frontRow : mf.tool.rearRow;

        private Label RowLabel(string text, float size)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = new Font("Tahoma", size, FontStyle.Bold, GraphicsUnit.Point);
            label.TextAlign = ContentAlignment.MiddleCenter;
            label.Height = 30;
            panelRows.Controls.Add(label);
            return label;
        }

        private NudlessNumericUpDown RowWidth(int top, decimal least)
        {
            NudlessNumericUpDown number = FrontNumber(0, top, panelRows);
            number.Font = new Font("Tahoma", 14F, FontStyle.Regular, GraphicsUnit.Point);
            number.Minimum = least;
            return number;
        }

        private void EnterWidth(NudlessNumericUpDown number, int index, Action<double> set)
        {
            decimal before = number.Value;
            if (!number.ShowKeypad(this)) return;
            set((double)number.Value * mf.inchOrCm2m);
            if (Row(index).Width > 50)
            {
                set((double)before * mf.inchOrCm2m);
                FormDialog.Show("Too Wide", mf.isMetric ? "Max 50 Meters" : "Max 164 Feet", DialogSeverity.Error);
            }
            RowsChanged();
        }

        private void RowsChanged()
        {
            ToolSettings settings = ToolSettings.Default;
            settings.setTool_frontWidths = mf.tool.frontRow.Text;
            settings.setTool_frontGap = mf.tool.frontRow.gap;
            settings.setTool_rearWidths = mf.tool.rearRow.Text;
            settings.setTool_rearGap = mf.tool.rearRow.gap;
            mf.AllSectionsAndButtonsToState(btnStates.Off);
            FrontToolChanged();
            ShowRows();
        }

        /// <summary>
        /// The page with the sections: two rows when there is an implement at both ends, otherwise it is as usual
        /// </summary>
        private void ShowRows()
        {
            bool isBoth = mf.tool.isFrontToo;
            panelRows.Visible = isBoth;
            cboxIsUnique.Visible = labelChoose.Visible = !isBoth;
            labelSectionWidth.Visible = nudDefaultSectionWidth.Visible = label178.Visible = labelNumOfSections.Visible = !isBoth;
            if (!isBoth) return;

            cboxNumSections.Visible = false;
            isShowingRows = true;
            panelRows.SuspendLayout();
            int first = 1;
            for (int index = 0; index < rows.Length; index++)
            {
                RowControls row = rows[index];
                CToolRow sections = Row(index);
                ShowCount(row.count, sections.Count, CTool.MaxSections - Row(1 - index).Count);

                //the gap has a place as soon as there are two
                int places = sections.Count >= 2 ? sections.Count + 1 : 1;
                int wide = Math.Min(panelRows.Width / 7, (panelRows.Width - 8) / places);
                int left = (panelRows.Width - (wide * places)) / 2;
                for (int i = 0; i < row.widths.Length; i++)
                {
                    bool isUsed = i < sections.Count;
                    row.numbers[i].Visible = row.widths[i].Visible = isUsed;
                    if (!isUsed) continue;
                    row.numbers[i].Text = (first + i).ToString();
                    int place = places > 1 && i >= sections.LeftOfGap ? i + 1 : i;
                    PutInRow(row.numbers[i], row.widths[i], left + (place * wide), wide);
                    ShowWidth(row.widths[i], sections.widths[i]);
                }
                row.gapName.Visible = row.gap.Visible = places > 1;
                PutInRow(row.gapName, row.gap, left + (sections.LeftOfGap * wide), wide);
                //with many sections it is a narrow place
                float size = 12F;
                row.gapName.Font = new Font("Tahoma", size, FontStyle.Bold, GraphicsUnit.Point);
                while (size > 6F && TextRenderer.MeasureText(row.gapName.Text, row.gapName.Font).Width > row.gapName.Width)
                    row.gapName.Font = new Font("Tahoma", size -= 1F, FontStyle.Bold, GraphicsUnit.Point);
                ShowWidth(row.gap, sections.gap);
                first += sections.Count;
            }
            panelRows.ResumeLayout();
            isShowingRows = false;

            lblVehicleToolWidth.Text = Math.Round(mf.tool.width * mf.m2InchOrCm).ToString();
            SectionFeetInchesTotalWidthLabelUpdate(mf.isMetric, mf.tool.width);
        }

        private static void PutInRow(Label name, NudlessNumericUpDown number, int left, int wide)
        {
            name.Left = number.Left = left + 1;
            name.Width = number.Width = wide - 2;
            number.Top = name.Bottom;
        }

        private static void ShowCount(ComboBox count, int value, int most)
        {
            if (count.Items.Count != most)
            {
                count.Items.Clear();
                for (int i = 1; i <= most; i++) count.Items.Add(i.ToString());
            }
            count.SelectedIndex = value - 1;
        }

        private void LeaveRows()
        {
            ToolSettings.Default.setTool_isSectionOffWhenOut = cboxSectionBoundaryControl.Checked;
            mf.tool.isSectionOffWhenOut = cboxSectionBoundaryControl.Checked;
            mf.tram.IsTramOuterOrInner();
            mf.SendRelaySettingsToMachineModule();
            ToolSettings.Default.Save();
        }
    }
}
