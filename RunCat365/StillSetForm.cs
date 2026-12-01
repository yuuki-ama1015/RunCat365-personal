// Copyright 2025 Takuto Nakamura
//
//    Licensed under the Apache License, Version 2.0 (the "License");
//    you may not use this file except in compliance with the License.
//    You may obtain a copy of the License at
//
//        http://www.apache.org/licenses/LICENSE-2.0
//
//    Unless required by applicable law or agreed to in writing, software
//    distributed under the License is distributed on an "AS IS" BASIS,
//    WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
//    See the License for the specific language governing permissions and
//    limitations under the License.

using RunCat365.Properties;

namespace RunCat365
{
    /// <summary>
    /// Still-set editor: name + thumbnail grid of all frames (2–16). Selection drives remove/reorder.
    /// </summary>
    internal class StillSetForm : Form
    {
        private const int NAME_MAX_LENGTH = 30;

        private readonly StillSetRepository repository;
        private readonly Action<string>? onSaved;
        private readonly Action<string>? onDeleted;
        private readonly string? initialName;
        private readonly List<Bitmap> pendingFrames = [];
        private int selectedFrameIndex = -1;
        private bool hasUnsavedChanges;

        internal bool HasUnsavedChanges => hasUnsavedChanges;

        private TextBox nameTextBox = null!;
        private FlowLayoutPanel framePanel = null!;
        private Button addButton = null!;
        private Button removeButton = null!;
        private Button moveUpButton = null!;
        private Button moveDownButton = null!;
        private Button saveButton = null!;
        private Button deleteButton = null!;
        private Label hintLabel = null!;
        private TableLayoutPanel root = null!;

        internal StillSetForm(
            StillSetRepository repository,
            string? editName = null,
            Action<string>? onSaved = null,
            Action<string>? onDeleted = null
        )
        {
            this.repository = repository;
            this.onSaved = onSaved;
            this.onDeleted = onDeleted;
            initialName = editName;

            Text = Strings.StillSet_WindowTitle;
            Icon = Resources.AppIcon;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(45, 45, 45);
            ForeColor = Color.White;
            Padding = new Padding(LogicalToDeviceUnits(16));

            BuildUi();
            LoadExisting(editName);
            hasUnsavedChanges = false;
            UpdateActionState();
        }

        internal bool IsEditing(string? name)
        {
            var requestsNewSet = string.IsNullOrWhiteSpace(name);
            var editsNewSet = string.IsNullOrWhiteSpace(initialName);
            if (requestsNewSet || editsNewSet) return requestsNewSet && editsNewSet;
            return string.Equals(initialName, name, StringComparison.OrdinalIgnoreCase);
        }

        private void BuildUi()
        {
            var nameLabel = new Label
            {
                Text = Strings.StillSet_Name,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, LogicalToDeviceUnits(4))
            };
            nameTextBox = new TextBox
            {
                MaxLength = NAME_MAX_LENGTH,
                BackColor = Color.FromArgb(60, 60, 60),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, LogicalToDeviceUnits(12))
            };
            nameTextBox.TextChanged += (_, _) =>
            {
                hasUnsavedChanges = true;
                UpdateActionState();
            };

            var framesLabel = new Label
            {
                Text = Strings.StillSet_FramesLabel,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, LogicalToDeviceUnits(4))
            };

            framePanel = new FlowLayoutPanel
            {
                Size = LogicalToDeviceUnits(new Size(320, 300)),
                AutoScroll = true,
                BackColor = Color.FromArgb(55, 55, 55),
                BorderStyle = BorderStyle.FixedSingle,
                WrapContents = true,
                Margin = new Padding(0, 0, LogicalToDeviceUnits(12), 0)
            };

            addButton = CreateButton(Strings.StillSet_Add, AddFrames);
            removeButton = CreateButton(Strings.StillSet_Remove, RemoveSelected);
            moveUpButton = CreateButton(Strings.StillSet_MoveUp, () => MoveSelected(-1));
            moveDownButton = CreateButton(Strings.StillSet_MoveDown, () => MoveSelected(1));
            var frameActions = CreateColumn(addButton, removeButton, moveUpButton, moveDownButton);

            var framesRow = CreateAutoSizeTable(columnCount: 2);
            framesRow.Controls.Add(framePanel, 0, 0);
            framesRow.Controls.Add(frameActions, 1, 0);

            hintLabel = new Label
            {
                AutoSize = true,
                ForeColor = Color.FromArgb(170, 170, 170),
                Margin = new Padding(0, LogicalToDeviceUnits(12), 0, LogicalToDeviceUnits(12))
            };

            var closeButton = CreateButton(Strings.StillSet_Close, Close);
            saveButton = CreateButton(Strings.StillSet_Save, SaveSet);
            deleteButton = CreateButton(Strings.StillSet_Delete, DeleteSet);
            deleteButton.Enabled = !string.IsNullOrEmpty(initialName);
            closeButton.Margin = Padding.Empty;
            deleteButton.Margin = new Padding(LogicalToDeviceUnits(8), 0, 0, 0);
            saveButton.Margin = Padding.Empty;

            var footer = CreateAutoSizeTable(columnCount: 4);
            footer.ColumnStyles[1] = new ColumnStyle(SizeType.Percent, 100);
            footer.Dock = DockStyle.Fill;
            footer.Controls.Add(closeButton, 0, 0);
            footer.Controls.Add(saveButton, 2, 0);
            footer.Controls.Add(deleteButton, 3, 0);

            root = CreateAutoSizeTable(columnCount: 1);
            root.Location = new Point(Padding.Left, Padding.Top);
            root.Controls.Add(nameLabel);
            root.Controls.Add(nameTextBox);
            root.Controls.Add(framesLabel);
            root.Controls.Add(framesRow);
            root.Controls.Add(hintLabel);
            root.Controls.Add(footer);
            Controls.Add(root);

            ReserveHintSpace(Math.Max(
                framesRow.GetPreferredSize(Size.Empty).Width,
                footer.GetPreferredSize(Size.Empty).Width
            ));
            root.SizeChanged += (_, _) => FitToContent();
            FitToContent();
        }

        private void ReserveHintSpace(int width)
        {
            var longestHints = new[]
            {
                string.Format(Strings.StillSet_HintNeedFormat, StillSetRepository.MIN_FRAME_COUNT, StillSetRepository.MAX_FRAME_COUNT, 0),
                string.Format(Strings.StillSet_HintOkFormat, StillSetRepository.MIN_FRAME_COUNT, StillSetRepository.MAX_FRAME_COUNT, StillSetRepository.MAX_FRAME_COUNT),
            };
            var tallest = longestHints.Max(hint => TextRenderer.MeasureText(
                hint,
                hintLabel.Font,
                new Size(width, int.MaxValue),
                TextFormatFlags.WordBreak
            ).Height);
            hintLabel.MaximumSize = new Size(width, 0);
            hintLabel.MinimumSize = new Size(width, tallest);
        }

        private void FitToContent()
        {
            ClientSize = new Size(root.Right + Padding.Right, root.Bottom + Padding.Bottom);
        }

        private static TableLayoutPanel CreateAutoSizeTable(int columnCount)
        {
            var table = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = columnCount,
                RowCount = 1,
                Margin = Padding.Empty,
                BackColor = Color.Transparent
            };
            for (int i = 0; i < columnCount; i++)
            {
                table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            }
            if (columnCount == 1)
            {
                table.GrowStyle = TableLayoutPanelGrowStyle.AddRows;
            }
            return table;
        }

        private TableLayoutPanel CreateColumn(params Button[] buttons)
        {
            var column = CreateAutoSizeTable(columnCount: 1);
            column.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            foreach (var button in buttons)
            {
                button.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                button.Margin = new Padding(0, 0, 0, LogicalToDeviceUnits(10));
                column.Controls.Add(button);
            }
            return column;
        }

        private Button CreateButton(string text, Action onClick)
        {
            var button = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowOnly,
                MinimumSize = LogicalToDeviceUnits(new Size(90, 28)),
                Padding = new Padding(LogicalToDeviceUnits(6), 0, LogicalToDeviceUnits(6), 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(70, 70, 70),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(100, 100, 100);
            button.Click += (_, _) => onClick();
            return button;
        }

        private void LoadExisting(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            var profile = repository.GetByName(name);
            if (profile is null) return;

            nameTextBox.Text = profile.Name;
            nameTextBox.ReadOnly = true;
            var frames = repository.LoadFrames(profile.Name);
            foreach (var frame in frames)
            {
                pendingFrames.Add(frame);
            }
            if (pendingFrames.Count > 0) selectedFrameIndex = 0;
            RebuildFrameGrid();
        }

        private void RebuildFrameGrid()
        {
            framePanel.SuspendLayout();
            var oldTiles = framePanel.Controls.Cast<Control>().ToArray();
            framePanel.Controls.Clear();
            foreach (var oldTile in oldTiles)
            {
                oldTile.Dispose();
            }

            for (int i = 0; i < pendingFrames.Count; i++)
            {
                framePanel.Controls.Add(CreateFrameTile(i));
            }

            framePanel.ResumeLayout();
            UpdateActionState();
        }

        private Panel CreateFrameTile(int frameIndex)
        {
            var selected = frameIndex == selectedFrameIndex;
            var tileWidth = LogicalToDeviceUnits(70);
            var thumbnailSize = LogicalToDeviceUnits(48);
            var labelText = $"{frameIndex + 1}";
            var labelHeight = TextRenderer.MeasureText(labelText, framePanel.Font).Height;
            var labelTop = thumbnailSize + LogicalToDeviceUnits(4);

            var container = new Panel
            {
                Size = new Size(tileWidth, labelTop + labelHeight + LogicalToDeviceUnits(4)),
                Margin = new Padding(LogicalToDeviceUnits(4)),
                BackColor = selected ? Color.FromArgb(75, 95, 125) : Color.Transparent,
                Cursor = Cursors.Hand
            };

            var pictureBox = new PictureBox
            {
                Size = new Size(thumbnailSize, thumbnailSize),
                Location = new Point((tileWidth - thumbnailSize) / 2, 0),
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = pendingFrames[frameIndex],
                BackColor = Color.FromArgb(40, 40, 40),
                Cursor = Cursors.Hand
            };

            var indexLabel = new Label
            {
                Text = labelText,
                Size = new Size(tileWidth, labelHeight),
                Location = new Point(0, labelTop),
                TextAlign = ContentAlignment.TopCenter,
                ForeColor = Color.FromArgb(170, 170, 170),
                Cursor = Cursors.Hand
            };

            void select(object? sender, EventArgs e) => SelectFrame(frameIndex);
            container.Click += select;
            pictureBox.Click += select;
            indexLabel.Click += select;

            container.Controls.Add(pictureBox);
            container.Controls.Add(indexLabel);
            return container;
        }

        private void SelectFrame(int frameIndex)
        {
            if (frameIndex < 0 || frameIndex >= pendingFrames.Count) return;
            if (selectedFrameIndex == frameIndex) return;
            selectedFrameIndex = frameIndex;
            RebuildFrameGrid();
        }

        private void AddFrames()
        {
            using var dialog = new OpenFileDialog
            {
                Filter = "Images|*.png;*.gif|PNG (*.png)|*.png|GIF (*.gif)|*.gif",
                Multiselect = true,
                Title = Strings.StillSet_SelectFramesTitle
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            var frameCountBeforeAdding = pendingFrames.Count;
            foreach (var path in dialog.FileNames)
            {
                if (pendingFrames.Count >= StillSetRepository.MAX_FRAME_COUNT) break;

                if (path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase))
                {
                    if (!TryAddGifFrames(path))
                    {
                        break;
                    }
                    continue;
                }

                try
                {
                    pendingFrames.Add(new Bitmap(path));
                }
                catch (Exception)
                {
                    // Skip unreadable files.
                }
            }
            if (pendingFrames.Count > 0 && selectedFrameIndex < 0)
            {
                selectedFrameIndex = 0;
            }
            if (pendingFrames.Count != frameCountBeforeAdding) hasUnsavedChanges = true;
            RebuildFrameGrid();
        }

        /// <summary>
        /// Extracts GIF frames, evenly samples to remaining capacity (capped at max), appends to pending.
        /// Shows a Japanese message and returns false when the GIF has fewer than min frames or fails to decode.
        /// </summary>
        private bool TryAddGifFrames(string path)
        {
            var remaining = StillSetRepository.MAX_FRAME_COUNT - pendingFrames.Count;
            if (remaining <= 0) return true;

            List<Bitmap> extracted;
            try
            {
                extracted = GifFrameExtractor.ExtractFrames(path);
            }
            catch (Exception)
            {
                MessageBox.Show(
                    this,
                    Strings.Gif_LoadFailed,
                    Strings.Message_Warning,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return false;
            }

            if (extracted.Count < StillSetRepository.MIN_FRAME_COUNT)
            {
                var count = extracted.Count;
                GifFrameExtractor.DisposeAll(extracted);
                MessageBox.Show(
                    this,
                    string.Format(Strings.Gif_NotEnoughFramesFormat, StillSetRepository.MIN_FRAME_COUNT, count),
                    Strings.Message_Warning,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return false;
            }

            var sampled = GifFrameExtractor.EvenlySample(
                extracted,
                Math.Min(remaining, StillSetRepository.MAX_FRAME_COUNT)
            );
            pendingFrames.AddRange(sampled);
            return true;
        }

        private void RemoveSelected()
        {
            var index = selectedFrameIndex;
            if (index < 0 || index >= pendingFrames.Count) return;
            pendingFrames[index].Dispose();
            pendingFrames.RemoveAt(index);
            hasUnsavedChanges = true;
            if (pendingFrames.Count == 0)
            {
                selectedFrameIndex = -1;
            }
            else
            {
                selectedFrameIndex = Math.Clamp(index, 0, pendingFrames.Count - 1);
            }
            RebuildFrameGrid();
        }

        private void MoveSelected(int delta)
        {
            var index = selectedFrameIndex;
            var target = index + delta;
            if (index < 0 || target < 0 || target >= pendingFrames.Count) return;
            (pendingFrames[index], pendingFrames[target]) = (pendingFrames[target], pendingFrames[index]);
            selectedFrameIndex = target;
            hasUnsavedChanges = true;
            RebuildFrameGrid();
        }

        private void UpdateActionState()
        {
            var selected = selectedFrameIndex;
            removeButton.Enabled = selected >= 0;
            moveUpButton.Enabled = selected > 0;
            moveDownButton.Enabled = selected >= 0 && selected < pendingFrames.Count - 1;
            var count = pendingFrames.Count;
            saveButton.Enabled = count >= StillSetRepository.MIN_FRAME_COUNT
                && count <= StillSetRepository.MAX_FRAME_COUNT
                && !string.IsNullOrWhiteSpace(nameTextBox.Text);
            hintLabel.Text = count is >= StillSetRepository.MIN_FRAME_COUNT and <= StillSetRepository.MAX_FRAME_COUNT
                ? string.Format(Strings.StillSet_HintOkFormat, StillSetRepository.MIN_FRAME_COUNT, StillSetRepository.MAX_FRAME_COUNT, count)
                : string.Format(Strings.StillSet_HintNeedFormat, StillSetRepository.MIN_FRAME_COUNT, StillSetRepository.MAX_FRAME_COUNT, count);
        }

        private void SaveSet()
        {
            var name = nameTextBox.Text.Trim();
            var nameError = AssetNameValidator.Validate(name);
            if (nameError is not null)
            {
                MessageBox.Show(this, nameError, Strings.Message_Warning, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (pendingFrames.Count < StillSetRepository.MIN_FRAME_COUNT
                || pendingFrames.Count > StillSetRepository.MAX_FRAME_COUNT)
            {
                MessageBox.Show(
                    this,
                    string.Format(Strings.StillSet_FrameCountFormat, StillSetRepository.MIN_FRAME_COUNT, StillSetRepository.MAX_FRAME_COUNT),
                    Strings.Message_Warning,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            if (string.IsNullOrEmpty(initialName)
                && repository.Exists(name)
                && MessageBox.Show(
                    this,
                    string.Format(Strings.StillSet_ConfirmOverwriteFormat, name),
                    Strings.Message_Confirm,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question
                ) != DialogResult.Yes)
            {
                return;
            }

            if (!repository.Save(name, pendingFrames))
            {
                MessageBox.Show(this, Strings.Asset_SaveFailed, Strings.Message_Warning, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            onSaved?.Invoke(name);
            DialogResult = DialogResult.OK;
            Close();
        }

        private void DeleteSet()
        {
            var name = initialName ?? nameTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(name) || !repository.Exists(name)) return;
            if (MessageBox.Show(
                    this,
                    string.Format(Strings.StillSet_ConfirmDeleteFormat, name),
                    Strings.Message_Confirm,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question
                ) != DialogResult.Yes)
            {
                return;
            }

            if (repository.Delete(name))
            {
                onDeleted?.Invoke(name);
            }
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            foreach (var frame in pendingFrames) frame.Dispose();
            pendingFrames.Clear();
            base.OnFormClosed(e);
        }
    }
}
