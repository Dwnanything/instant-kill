using System.Data;
using System.Diagnostics;
using System.ComponentModel;
using System.Security.Principal;
using Microsoft.Win32;

namespace InstantKill;

internal sealed class MainForm : Form
{
    private readonly TextBox searchBox = new();
    private readonly DataGridView processGrid = new();
    private readonly Label processCountLabel = new();
    private readonly Label statusLabel = new();
    private readonly Label selectedProcessLabel = new();
    private readonly System.Windows.Forms.Timer refreshTimer = new();
    private readonly Dictionary<int, (TimeSpan Cpu, DateTime SampledAt)> cpuSamples = new();
    private readonly AppSettings settings;
    private DataTable processTable = new();
    private bool isRefreshing;

    public MainForm()
    {
        settings = AppSettings.Load();
        InitializeWindow();
        BuildInterface();
        refreshTimer.Interval = settings.RefreshIntervalSeconds * 1000;
        refreshTimer.Tick += async (_, _) => await RefreshProcessesAsync();
        refreshTimer.Start();
        Shown += async (_, _) => await RefreshProcessesAsync();
    }

    private void InitializeWindow()
    {
        Text = "InstantKill";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1000, 620);
        Size = new Size(1240, 780);
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        Font = Theme.Font;
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
    }

    private void BuildInterface()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Theme.Background,
            Padding = new Padding(22, 18, 22, 0)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        Controls.Add(root);

        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Background
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 116));
        var titleStack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Theme.Background
        };
        titleStack.Controls.Add(new Label
        {
            Text = "InstantKill",
            Font = new Font(Theme.Font.FontFamily, 21, FontStyle.Bold),
            ForeColor = Theme.Text,
            AutoSize = true
        });
        titleStack.Controls.Add(new Label
        {
            Text = "Process manager",
            ForeColor = Theme.Muted,
            AutoSize = true
        });
        header.Controls.Add(titleStack, 0, 0);
        var settingsButton = new Button { Text = "Settings", Dock = DockStyle.Fill, Margin = new Padding(0, 8, 0, 8) };
        Theme.StyleButton(settingsButton, primary: false);
        settingsButton.Click += (_, _) => OpenSettings();
        header.Controls.Add(settingsButton, 1, 0);
        root.Controls.Add(header, 0, 0);

        var toolbar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1,
            BackColor = Theme.Background,
            Padding = new Padding(0, 12, 0, 10)
        };
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 108));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));

        searchBox.Dock = DockStyle.Fill;
        searchBox.Margin = new Padding(0, 0, 12, 0);
        searchBox.PlaceholderText = "Search by name, PID, or file path";
        searchBox.BackColor = Theme.Surface;
        searchBox.ForeColor = Theme.Text;
        searchBox.BorderStyle = BorderStyle.FixedSingle;
        searchBox.TextChanged += (_, _) => ApplySearchFilter();
        toolbar.Controls.Add(searchBox, 0, 0);

        var refreshButton = CreateToolbarButton("Refresh", primary: false, (_, _) => _ = RefreshProcessesAsync());
        toolbar.Controls.Add(refreshButton, 1, 0);
        var detailsButton = CreateToolbarButton("Details", primary: false, (_, _) => ShowSelectedDetails());
        toolbar.Controls.Add(detailsButton, 2, 0);
        var endButton = CreateToolbarButton("End task", primary: true, (_, _) => _ = EndSelectedProcessAsync(tree: false));
        endButton.Margin = new Padding(10, 0, 0, 0);
        toolbar.Controls.Add(endButton, 3, 0);
        var endTreeButton = CreateToolbarButton("End tree", primary: false, (_, _) => _ = EndSelectedProcessAsync(tree: true));
        endTreeButton.Margin = new Padding(10, 0, 0, 0);
        toolbar.Controls.Add(endTreeButton, 4, 0);
        root.Controls.Add(toolbar, 0, 1);

        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Theme.Background,
            Padding = new Padding(0, 6, 0, 8)
        };
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        ConfigureGrid();
        content.Controls.Add(processGrid, 0, 0);
        var detailsBar = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Surface, Padding = new Padding(10, 5, 10, 4) };
        selectedProcessLabel.Dock = DockStyle.Fill;
        selectedProcessLabel.ForeColor = Theme.Muted;
        selectedProcessLabel.Text = "Select a process to view its details.";
        detailsBar.Controls.Add(selectedProcessLabel);
        content.Controls.Add(detailsBar, 0, 1);
        root.Controls.Add(content, 0, 2);

        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Background
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        statusLabel.Dock = DockStyle.Fill;
        statusLabel.ForeColor = Theme.Muted;
        statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        processCountLabel.Dock = DockStyle.Fill;
        processCountLabel.ForeColor = Theme.Muted;
        processCountLabel.TextAlign = ContentAlignment.MiddleRight;
        footer.Controls.Add(statusLabel, 0, 0);
        footer.Controls.Add(processCountLabel, 1, 0);
        root.Controls.Add(footer, 0, 3);

        var contextMenu = new ContextMenuStrip { BackColor = Theme.Surface, ForeColor = Theme.Text };
        contextMenu.Items.Add("View details", null, (_, _) => ShowSelectedDetails());
        contextMenu.Items.Add("End task", null, (_, _) => _ = EndSelectedProcessAsync(tree: false));
        contextMenu.Items.Add("End process tree", null, (_, _) => _ = EndSelectedProcessAsync(tree: true));
        contextMenu.Items.Add(new ToolStripSeparator());
        contextMenu.Items.Add("Open file location", null, (_, _) => OpenSelectedFileLocation());
        contextMenu.Items.Add("Copy PID", null, (_, _) => CopySelectedPid());
        processGrid.ContextMenuStrip = contextMenu;
    }

    private void ConfigureGrid()
    {
        processGrid.Dock = DockStyle.Fill;
        processGrid.BackgroundColor = Theme.Surface;
        processGrid.BorderStyle = BorderStyle.FixedSingle;
        processGrid.GridColor = Theme.Border;
        processGrid.EnableHeadersVisualStyles = false;
        processGrid.ColumnHeadersDefaultCellStyle.BackColor = Theme.SurfaceRaised;
        processGrid.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Text;
        processGrid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.SurfaceRaised;
        processGrid.ColumnHeadersHeight = 38;
        processGrid.DefaultCellStyle.BackColor = Theme.Surface;
        processGrid.DefaultCellStyle.ForeColor = Theme.Text;
        processGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(49, 73, 105);
        processGrid.DefaultCellStyle.SelectionForeColor = Theme.Text;
        processGrid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(37, 39, 43);
        processGrid.RowHeadersVisible = false;
        processGrid.AllowUserToAddRows = false;
        processGrid.AllowUserToDeleteRows = false;
        processGrid.ReadOnly = true;
        processGrid.MultiSelect = false;
        processGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        processGrid.AutoGenerateColumns = false;
        processGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        processGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Name", HeaderText = "Name", Width = 210 });
        processGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ProcessId", HeaderText = "PID", Width = 78 });
        processGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Cpu", HeaderText = "CPU", Width = 90, DefaultCellStyle = { Format = "N1" } });
        processGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Memory", HeaderText = "Memory", Width = 112, DefaultCellStyle = { Format = "N0" } });
        processGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "User", HeaderText = "User", Width = 150 });
        processGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Session", HeaderText = "Session", Width = 82 });
        processGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Path", HeaderText = "Image path", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 200 });
        processGrid.SelectionChanged += (_, _) => UpdateSelectedProcessSummary();
        processGrid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
                ShowSelectedDetails();
        };
        processGrid.DataSource = processTable.DefaultView;
    }

    private static Button CreateToolbarButton(string text, bool primary, EventHandler click)
    {
        var button = new Button { Text = text, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 0) };
        Theme.StyleButton(button, primary);
        button.Click += click;
        return button;
    }

    private async Task RefreshProcessesAsync()
    {
        if (isRefreshing || IsDisposed)
            return;
        isRefreshing = true;
        var selectedPid = GetSelectedProcessId();
        statusLabel.Text = "Refreshing processes...";
        try
        {
            var rows = await Task.Run(ReadProcesses);
            var previousSort = processTable.DefaultView.Sort;
            var table = new DataTable();
            table.Columns.Add("Name", typeof(string));
            table.Columns.Add("ProcessId", typeof(int));
            table.Columns.Add("Cpu", typeof(double));
            table.Columns.Add("Memory", typeof(long));
            table.Columns.Add("User", typeof(string));
            table.Columns.Add("Session", typeof(int));
            table.Columns.Add("Path", typeof(string));
            foreach (var row in rows)
                table.Rows.Add(row.Name, row.ProcessId, row.Cpu, row.Memory, row.User, row.Session, row.Path);
            processTable = table;
            processGrid.DataSource = table.DefaultView;
            if (!string.IsNullOrWhiteSpace(previousSort))
                table.DefaultView.Sort = previousSort;
            ApplySearchFilter();

            if (selectedPid.HasValue)
            {
                foreach (DataGridViewRow gridRow in processGrid.Rows)
                {
                    if (gridRow.Cells["ProcessId"].Value is int pid && pid == selectedPid.Value)
                    {
                        gridRow.Selected = true;
                        if (gridRow.Cells.Count > 0)
                            processGrid.CurrentCell = gridRow.Cells[0];
                        break;
                    }
                }
            }
            statusLabel.Text = $"Last refreshed {DateTime.Now:HH:mm:ss}  ·  Updates every {settings.RefreshIntervalSeconds}s";
            processCountLabel.Text = $"{rows.Count:N0} processes";
            UpdateSelectedProcessSummary();
        }
        catch (Exception exception)
        {
            statusLabel.Text = "Could not refresh the process list.";
            MessageBox.Show(this, exception.Message, "Refresh failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            isRefreshing = false;
        }
    }

    private List<ProcessRow> ReadProcesses()
    {
        var result = new List<ProcessRow>();
        var sampledAt = DateTime.UtcNow;
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    process.Refresh();
                    if (settings.ShowOnlyApps && process.MainWindowHandle == IntPtr.Zero)
                        continue;

                    var cpu = process.TotalProcessorTime;
                    var cpuUsage = 0d;
                    if (cpuSamples.TryGetValue(process.Id, out var previous))
                    {
                        var elapsed = (sampledAt - previous.SampledAt).TotalSeconds;
                        if (elapsed > 0)
                            cpuUsage = Math.Clamp((cpu - previous.Cpu).TotalSeconds / (elapsed * Environment.ProcessorCount) * 100d, 0d, 100d);
                    }
                    cpuSamples[process.Id] = (cpu, sampledAt);

                    string path;
                    try { path = process.MainModule?.FileName ?? string.Empty; }
                    catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or NotSupportedException) { path = string.Empty; }

                    string user;
                    try { user = GetProcessOwner(process); }
                    catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or NotSupportedException) { user = string.Empty; }

                    int session;
                    try { session = process.SessionId; }
                    catch (InvalidOperationException) { session = 0; }

                    result.Add(new ProcessRow(
                        string.IsNullOrWhiteSpace(process.ProcessName) ? "(unknown)" : process.ProcessName,
                        process.Id,
                        cpuUsage,
                        process.WorkingSet64,
                        user,
                        session,
                        path));
                }
                catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or NotSupportedException)
                {
                    // Processes can exit or become inaccessible while the snapshot is being collected.
                }
            }
        }

        var liveIds = result.Select(row => row.ProcessId).ToHashSet();
        foreach (var id in cpuSamples.Keys.Where(id => !liveIds.Contains(id)).ToArray())
            cpuSamples.Remove(id);
        return result.OrderBy(row => row.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(row => row.ProcessId).ToList();
    }

    private static string GetProcessOwner(Process process)
    {
        if (!OpenProcessToken(process.Handle, 0x0008, out var token))
            return string.Empty;
        using (token)
        {
            var identity = new WindowsIdentity(token.DangerousGetHandle());
            using (identity)
                return identity.Name ?? string.Empty;
        }
    }

    private void ApplySearchFilter()
    {
        try
        {
            var query = searchBox.Text.Trim().Replace("'", "''");
            processTable.DefaultView.RowFilter = string.IsNullOrEmpty(query)
                ? string.Empty
                : $"Name LIKE '%{query}%' OR Convert(ProcessId, 'System.String') LIKE '%{query}%' OR Path LIKE '%{query}%' OR [User] LIKE '%{query}%'";
            processCountLabel.Text = $"{processGrid.Rows.Count:N0} processes";
        }
        catch (EvaluateException)
        {
            processTable.DefaultView.RowFilter = string.Empty;
        }
    }

    private async Task EndSelectedProcessAsync(bool tree)
    {
        var processId = GetSelectedProcessId();
        if (!processId.HasValue)
        {
            MessageBox.Show(this, "Select a process first.", "No process selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        string processName = processId.Value.ToString();
        try
        {
            using var process = Process.GetProcessById(processId.Value);
            processName = process.ProcessName;
        }
        catch (ArgumentException)
        {
            await RefreshProcessesAsync();
            return;
        }

        var action = tree ? "end this process and its child processes" : "end this process";
        if (settings.ConfirmBeforeEnding)
        {
            var answer = MessageBox.Show(
                this,
                $"Are you sure you want to {action}?\n\n{processName}  (PID {processId.Value})",
                tree ? "End process tree" : "End process",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes)
                return;
        }

        try
        {
            using var process = Process.GetProcessById(processId.Value);
            process.Kill(entireProcessTree: tree);
            await RefreshProcessesAsync();
            statusLabel.Text = $"{processName} (PID {processId.Value}) was ended.";
        }
        catch (ArgumentException)
        {
            await RefreshProcessesAsync();
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            MessageBox.Show(
                this,
                $"InstantKill could not end {processName} (PID {processId.Value}). Try running the app with appropriate permissions.\n\n{exception.Message}",
                "Could not end process",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void ShowSelectedDetails()
    {
        var id = GetSelectedProcessId();
        if (!id.HasValue)
            return;
        try
        {
            using var process = Process.GetProcessById(id.Value);
            process.Refresh();
            string path;
            try { path = process.MainModule?.FileName ?? "(unavailable)"; }
            catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or NotSupportedException) { path = "(access denied)"; }

            string startTime;
            try { startTime = process.StartTime.ToString("G"); }
            catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or NotSupportedException) { startTime = "(unavailable)"; }

            var text = $"Name: {process.ProcessName}\nPID: {process.Id}\nMemory: {FormatBytes(process.WorkingSet64)}\n" +
                       $"CPU time: {process.TotalProcessorTime:c}\nStarted: {startTime}\nSession: {SafeSessionId(process)}\n\nImage path:\n{path}";
            MessageBox.Show(this, text, "Process details", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception exception) when (exception is ArgumentException or Win32Exception or InvalidOperationException)
        {
            MessageBox.Show(this, $"The process is no longer available.\n\n{exception.Message}", "Process details", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OpenSelectedFileLocation()
    {
        var path = GetSelectedValue("Path") as string;
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            MessageBox.Show(this, "The executable path is unavailable or the file no longer exists.", "File location unavailable", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            MessageBox.Show(this, exception.Message, "Could not open file location", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void CopySelectedPid()
    {
        var id = GetSelectedProcessId();
        if (id.HasValue)
            Clipboard.SetText(id.Value.ToString());
    }

    private void UpdateSelectedProcessSummary()
    {
        if (GetSelectedProcessId() is not int pid)
        {
            selectedProcessLabel.Text = "Select a process to view its details.";
            return;
        }
        var name = GetSelectedValue("Name") as string ?? "(unknown)";
        var memory = GetSelectedValue("Memory") is long bytes ? FormatBytes(bytes) : "unknown memory";
        selectedProcessLabel.Text = $"{name}  ·  PID {pid}  ·  {memory} working set";
    }

    private int? GetSelectedProcessId()
    {
        return processGrid.CurrentRow?.Cells["ProcessId"].Value is int id ? id : null;
    }

    private object? GetSelectedValue(string columnName) => processGrid.CurrentRow?.Cells[columnName].Value;

    private static int SafeSessionId(Process process)
    {
        try { return process.SessionId; }
        catch (InvalidOperationException) { return 0; }
    }

    private static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        var size = (double)bytes;
        var unit = 0;
        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }
        return $"{size:N1} {units[unit]}";
    }

    private void OpenSettings()
    {
        using var form = new SettingsForm(settings);
        if (form.ShowDialog(this) != DialogResult.OK)
            return;

        var updatedSettings = form.Settings;
        var previousStartup = settings.StartWithWindows;
        try
        {
            if (updatedSettings.StartWithWindows != previousStartup)
                ApplyStartupSetting(updatedSettings.StartWithWindows, showError: true);
            settings.RefreshIntervalSeconds = updatedSettings.RefreshIntervalSeconds;
            settings.ConfirmBeforeEnding = updatedSettings.ConfirmBeforeEnding;
            settings.ShowOnlyApps = updatedSettings.ShowOnlyApps;
            settings.StartWithWindows = updatedSettings.StartWithWindows;
            settings.Save();
            refreshTimer.Interval = settings.RefreshIntervalSeconds * 1000;
            _ = RefreshProcessesAsync();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, $"Settings could not be saved.\n\n{exception.Message}", "Settings unavailable", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ApplyStartupSetting(bool enabled, bool showError)
    {
        try
        {
            using var runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: true)
                               ?? Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            if (enabled)
            {
                var executable = Environment.ProcessPath;
                if (string.IsNullOrWhiteSpace(executable))
                    throw new InvalidOperationException("The application executable path could not be determined.");
                runKey.SetValue("InstantKill", $"\"{executable}\"");
            }
            else
            {
                runKey.DeleteValue("InstantKill", throwOnMissingValue: false);
            }
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException or InvalidOperationException)
        {
            if (showError)
                MessageBox.Show(this, $"The Windows sign-in setting could not be updated.\n\n{exception.Message}", "Startup setting failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            throw;
        }
    }

    [System.Runtime.InteropServices.DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool OpenProcessToken(IntPtr processHandle, uint desiredAccess, out Microsoft.Win32.SafeHandles.SafeAccessTokenHandle tokenHandle);

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        refreshTimer.Stop();
        refreshTimer.Dispose();
        base.OnFormClosed(e);
    }

    private sealed record ProcessRow(string Name, int ProcessId, double Cpu, long Memory, string User, int Session, string Path);
}
