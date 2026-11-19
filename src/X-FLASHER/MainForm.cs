using System.Diagnostics;
using System.IO.Ports;
using System.Text.RegularExpressions;

namespace XFlasher
{
    public sealed class MainForm : Form
    {
        private readonly ComboBox _chip = new() { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox _baud = new() { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox _port = new() { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly TextBox _file = new() { ReadOnly = true };
        private readonly CheckBox _erase = new() { Text = "ERASE" };
        private readonly CheckBox _flash = new() { Text = "FLASH", Checked = true };
        private readonly CheckBox _eraseFlash = new() { Text = "ERASE FLASH" };
        private readonly Button _browse = new() { Text = "Browse" };
        private readonly Button _refresh = new() { Text = "⟳" };
        private readonly Button _start = new() { Text = "START", Enabled = false };
        private readonly Button _stop = new() { Text = "STOP", Enabled = false };
        private readonly ProgressBar _progress = new() { Minimum = 0, Maximum = 100, Value = 0 };
        private readonly RichTextBox _log = new() { ReadOnly = true, BackColor = Color.FromArgb(5, 24, 29), ForeColor = Color.FromArgb(140, 255, 222), BorderStyle = BorderStyle.None, DetectUrls = false };
        private readonly Label _status = new() { Text = "Ready", ForeColor = Color.FromArgb(67, 255, 218), TextAlign = ContentAlignment.MiddleRight };
        private readonly System.Windows.Forms.Timer _portTimer;
        private Process? _process;
        private bool _busy;

        public MainForm()
        {
            Text = "X-FLASHER";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(980, 650);
            Size = new Size(1120, 720);
            BackColor = Color.FromArgb(7, 18, 24);
            ForeColor = Color.FromArgb(210, 255, 244);
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);

            BuildUi();
            FillChipList();
            FillBaudList();
            RefreshPorts();

            _portTimer = new System.Windows.Forms.Timer { Interval = 1500 };
            _portTimer.Tick += (_, _) => { if (!_busy) RefreshPorts(false); };
            _portTimer.Start();

            FormClosing += (_, _) => _process?.Kill(true);
        }

        private void BuildUi()
        {
            var header = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Color.FromArgb(8, 35, 43) };
            var title = new Label { Text = "X-FLASHER", Font = new Font("Segoe UI", 22, FontStyle.Bold), ForeColor = Color.FromArgb(67, 255, 218), AutoSize = true, Location = new Point(24, 16) };
            var subtitle = new Label { Text = "ESP / Wi-Fi Firmware Utility", Font = new Font("Segoe UI", 9), ForeColor = Color.FromArgb(94, 170, 190), AutoSize = true, Location = new Point(205, 31) };
            header.Controls.Add(title);
            header.Controls.Add(subtitle);

            var main = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(18), BackColor = Color.FromArgb(7, 18, 24) };
            main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
            main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));

            var left = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 6, Padding = new Padding(0, 0, 16, 0), BackColor = Color.FromArgb(7, 18, 24) };
            left.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            AddField(left, 0, "PILIH CHIP", _chip);

            var portPanel = new Panel { Dock = DockStyle.Fill };
            _port.Dock = DockStyle.Fill;
            _port.Width = 270;
            _refresh.Location = new Point(0, 0);
            _refresh.AutoSize = true;
            portPanel.Controls.Add(_port);
            portPanel.Controls.Add(_refresh);
            _refresh.Dock = DockStyle.Right;
            _refresh.Width = 44;
            _refresh.FlatStyle = FlatStyle.Flat;
            _refresh.FlatAppearance.BorderColor = Color.FromArgb(43, 150, 160);
            _refresh.Click += (_, _) => RefreshPorts();

            AddField(left, 1, "PILIH COM", portPanel);
            AddField(left, 2, "PILIH BAUDRATE", _baud);

            var filePanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
            filePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            filePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            _file.Dock = DockStyle.Fill;
            _browse.Dock = DockStyle.Fill;
            _browse.FlatStyle = FlatStyle.Flat;
            _browse.FlatAppearance.BorderColor = Color.FromArgb(43, 150, 160);
            _browse.Click += BrowseFile;
            filePanel.Controls.Add(_file, 0, 0);
            filePanel.Controls.Add(_browse, 1, 0);
            AddField(left, 3, "PILIH FILE BIN", filePanel);

            var options = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, BackColor = Color.FromArgb(10, 28, 34) };
            foreach (var check in new[] { _erase, _flash, _eraseFlash })
            {
                check.AutoSize = true;
                check.Margin = new Padding(12, 20, 20, 0);
                check.ForeColor = Color.FromArgb(184, 255, 236);
                options.Controls.Add(check);
            }
            left.Controls.Add(new Label { Text = "OPSI", AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(94, 170, 190) }, 0, 4);
            left.Controls.Add(options, 1, 4);

            var progressTitle = new Label { Text = "FLASHING LOG", Dock = DockStyle.Top, Height = 25, ForeColor = Color.FromArgb(67, 255, 218), Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var logPanel = new Panel { Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle, BackColor = _log.BackColor, Padding = new Padding(8) };
            _log.Dock = DockStyle.Fill;
            logPanel.Controls.Add(_log);
            left.Controls.Add(progressTitle, 0, 5);
            left.SetColumnSpan(progressTitle, 2);
            left.Controls.Add(logPanel, 0, 5);
            left.SetColumnSpan(logPanel, 2);

            var right = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(10, 28, 34), Padding = new Padding(18) };
            var progressLabel = new Label { Text = "PROGRESS", Dock = DockStyle.Top, Height = 28, ForeColor = Color.FromArgb(94, 170, 190) };
            _progress.Dock = DockStyle.Top;
            _progress.Height = 24;
            _progress.ForeColor = Color.FromArgb(36, 220, 198);
            _progress.BackColor = Color.FromArgb(7, 18, 24);

            var buttonPanel = new TableLayoutPanel { Dock = DockStyle.Top, Height = 82, ColumnCount = 2, Padding = new Padding(0, 12, 0, 0) };
            buttonPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72));
            buttonPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
            StyleButton(_start, true);
            StyleButton(_stop, false);
            _start.Dock = DockStyle.Fill;
            _stop.Dock = DockStyle.Fill;
            _start.Click += async (_, _) => await StartFlashingAsync();
            _stop.Click += (_, _) => StopFlashing();
            buttonPanel.Controls.Add(_start, 0, 0);
            buttonPanel.Controls.Add(_stop, 1, 0);

            var statusBox = new Panel { Dock = DockStyle.Bottom, Height = 34, BackColor = Color.FromArgb(8, 35, 43) };
            _status.Dock = DockStyle.Fill;
            statusBox.Controls.Add(_status);

            right.Controls.Add(statusBox);
            right.Controls.Add(buttonPanel);
            right.Controls.Add(_progress);
            right.Controls.Add(progressLabel);

            main.Controls.Add(left, 0, 0);
            main.Controls.Add(right, 1, 0);

            Controls.Add(main);
            Controls.Add(header);
        }

        private void AddField(TableLayoutPanel panel, int row, string labelText, Control control)
        {
            panel.Controls.Add(new Label { Text = labelText, AutoSize = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(94, 170, 190) }, 0, row);
            control.Dock = DockStyle.Fill;
            StyleControl(control);
            panel.Controls.Add(control, 1, row);
        }

        private static void StyleControl(Control control)
        {
            if (control is ComboBox combo)
            {
                combo.BackColor = Color.FromArgb(12, 42, 49);
                combo.ForeColor = Color.FromArgb(210, 255, 244);
                combo.FlatStyle = FlatStyle.Flat;
            }
            else if (control is TextBox text)
            {
                text.BackColor = Color.FromArgb(12, 42, 49);
                text.ForeColor = Color.FromArgb(210, 255, 244);
                text.BorderStyle = BorderStyle.FixedSingle;
            }
        }

        private static void StyleButton(Button button, bool primary)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = primary ? Color.FromArgb(67, 255, 218) : Color.FromArgb(190, 72, 85);
            button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(18, 90, 83) : Color.FromArgb(74, 34, 42);
            button.BackColor = primary ? Color.FromArgb(19, 118, 103) : Color.FromArgb(55, 27, 34);
            button.ForeColor = primary ? Color.White : Color.FromArgb(255, 160, 170);
            button.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            button.Margin = new Padding(4);
        }

        private void FillChipList()
        {
            foreach (var chip in ChipPresets.All) _chip.Items.Add(chip);
            _chip.SelectedIndex = 0;
        }

        private void FillBaudList()
        {
            foreach (var baud in new[] { "460800", "230400", "115200", "57600", "38400", "230400", "921600" })
                _baud.Items.Add(baud);
            _baud.SelectedIndex = 0;
        }

        private void RefreshPorts(bool announce = true)
        {
            var selected = _port.Text;
            var ports = SerialPort.GetPortNames().OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();
            _port.BeginUpdate();
            _port.Items.Clear();
            foreach (var port in ports) _port.Items.Add(port);
            _port.EndUpdate();

            if (ports.Length == 0)
            {
                _port.SelectedIndex = -1;
                if (announce) AppendLog("[WARN] No COM ports detected.");
            }
            else
            {
                var index = Array.FindIndex(ports, p => p.Equals(selected, StringComparison.OrdinalIgnoreCase));
                _port.SelectedIndex = index >= 0 ? index : 0;
            }
            UpdateStartState();
        }

        private void BrowseFile(object? sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Select firmware BIN",
                Filter = "Binary firmware (*.bin)|*.bin|All files (*.*)|*.*",
                CheckFileExists = true
            };
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                _file.Text = dialog.FileName;
                AppendLog($"[INFO] Firmware: {dialog.FileName}");
                UpdateStartState();
            }
        }

        private void UpdateStartState()
        {
            _start.Enabled = !_busy && _port.SelectedIndex >= 0 && !string.IsNullOrWhiteSpace(_file.Text) && File.Exists(_file.Text);
        }

        private async Task StartFlashingAsync()
        {
            if (_busy || _chip.SelectedItem is not ChipPreset chip || _port.SelectedItem is not string port)
                return;

            if (!File.Exists(_file.Text))
            {
                AppendLog("[ERROR] Firmware BIN file does not exist.");
                return;
            }

            var esptool = EspToolLocator.Find();
            if (esptool is null)
            {
                AppendLog("[ERROR] esptool not found.");
                AppendLog("[INFO] Install with: python -m pip install -U esptool");
                return;
            }

            _busy = true;
            _start.Enabled = false;
            _stop.Enabled = true;
            _progress.Value = 0;
            _status.Text = "Flashing...";

            var steps = new List<OperationStep>();
            if (_erase.Checked) steps.Add(new OperationStep("Erase operation", "erase-region 0x0 0x100000", true));
            if (_eraseFlash.Checked) steps.Add(new OperationStep("Erase flash", "erase-flash", false));
            if (_flash.Checked) steps.Add(new OperationStep("Flash firmware", $"write-flash 0x{chip.FlashOffset:X} \"{_file.Text}\"", false));

            if (steps.Count == 0)
            {
                AppendLog("[WARN] Select ERASE, FLASH or ERASE FLASH.");
                SetIdle();
                return;
            }

            AppendLog($"[INFO] Chip: {chip.Name} ({chip.EsptoolName})");
            AppendLog($"[INFO] Port: {port} | Baud: {_baud.SelectedItem}");

            try
            {
                for (var i = 0; i < steps.Count; i++)
                {
                    if (_process is not null) break;
                    var step = steps[i];
                    AppendLog($"[STEP] {step.Title}");

                    var args = BuildArguments(esptool, chip, port, step.Arguments);
                    var percentBase = i * 100 / steps.Count;
                    await RunProcessAsync(esptool.Executable, args, percentBase, 100 / steps.Count);
                    if (_process is not null) break;
                }

                if (_process is null)
                {
                    _progress.Value = 100;
                    _status.Text = "Completed";
                    AppendLog("[OK] All selected operations completed.");
                }
            }
            catch (Exception ex)
            {
                AppendLog($"[ERROR] {ex.Message}");
                _status.Text = "Failed";
            }
            finally
            {
                SetIdle();
            }
        }

        private static string BuildArguments(EspToolCommand tool, ChipPreset chip, string port, string operation)
        {
            var baud = "460800";
            return tool.RequiresExecutablePrefix
                ? $"--chip {chip.EsptoolName} --port {port} --baud {baud} {operation}"
                : $"{tool.InitialArguments} --chip {chip.EsptoolName} --port {port} --baud {baud} {operation}";
        }

        private async Task RunProcessAsync(string executable, string arguments, int basePercent, int range)
        {
            var psi = new ProcessStartInfo
            {
                FileName = executable,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                WorkingDirectory = AppContext.BaseDirectory
            };

            AppendLog($"> {executable} {arguments}");

            _process = new Process { StartInfo = psi, EnableRaisingEvents = true };
            _process.OutputDataReceived += (_, e) => ProcessLine(e.Data, basePercent, range);
            _process.ErrorDataReceived += (_, e) => ProcessLine(e.Data, basePercent, range);

            _process.Start();
            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();
            await _process.WaitForExitAsync();

            var code = _process.ExitCode;
            _process.Dispose();
            _process = null;

            if (code != 0)
                throw new InvalidOperationException($"esptool exited with code {code}");
        }

        private void ProcessLine(string? line, int basePercent, int range)
        {
            if (string.IsNullOrWhiteSpace(line)) return;
            if (InvokeRequired)
            {
                BeginInvoke(() => ProcessLine(line, basePercent, range));
                return;
            }

            AppendLog(line);

            var match = Regex.Match(line, @"(\d{1,3})%", RegexOptions.None);
            if (match.Success && int.TryParse(match.Groups[1].Value, out var local))
            {
                var percent = Math.Min(100, basePercent + (int)Math.Round(local * range / 100.0));
                if (percent > _progress.Value) _progress.Value = percent;
            }
        }

        private void AppendLog(string text)
        {
            if (InvokeRequired)
            {
                BeginInvoke(() => AppendLog(text));
                return;
            }

            var stamp = DateTime.Now.ToString("HH:mm:ss");
            _log.AppendText($"[{stamp}] {text}{Environment.NewLine}");
            _log.SelectionStart = _log.TextLength;
            _log.ScrollToCaret();
        }

        private void StopFlashing()
        {
            try
            {
                _process?.Kill(true);
                AppendLog("[STOP] Operation cancelled by user.");
                _status.Text = "Stopped";
            }
            catch (Exception ex)
            {
                AppendLog($"[ERROR] {ex.Message}");
            }
        }

        private void SetIdle()
        {
            _busy = false;
            _stop.Enabled = false;
            UpdateStartState();
        }
    }
}
