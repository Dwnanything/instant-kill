namespace InstantKill;

internal sealed class SettingsForm : Form
{
    private readonly NumericUpDown refreshInterval = new();
    private readonly CheckBox confirmBeforeEnding = new();
    private readonly CheckBox showOnlyApps = new();
    private readonly CheckBox startWithWindows = new();

    public AppSettings Settings { get; }

    public SettingsForm(AppSettings settings)
    {
        Settings = new AppSettings
        {
            RefreshIntervalSeconds = settings.RefreshIntervalSeconds,
            ConfirmBeforeEnding = settings.ConfirmBeforeEnding,
            ShowOnlyApps = settings.ShowOnlyApps,
            StartWithWindows = settings.StartWithWindows
        };

        Text = "Settings";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(440, 320);
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        Font = Theme.Font;

        var title = new Label
        {
            Text = "Preferences",
            Font = new Font(Theme.Font.FontFamily, 18, FontStyle.Bold),
            ForeColor = Theme.Text,
            Location = new Point(24, 20),
            AutoSize = true
        };
        Controls.Add(title);

        AddSetting("Refresh interval", "How often the process list is updated.", 68);
        refreshInterval.Minimum = 1;
        refreshInterval.Maximum = 60;
        refreshInterval.Value = Math.Clamp(Settings.RefreshIntervalSeconds, 1, 60);
        refreshInterval.Location = new Point(332, 76);
        refreshInterval.Width = 80;
        refreshInterval.BackColor = Theme.Surface;
        refreshInterval.ForeColor = Theme.Text;
        Controls.Add(refreshInterval);
        Controls.Add(new Label
        {
            Text = "seconds",
            Location = new Point(332, 101),
            AutoSize = true,
            ForeColor = Theme.Muted
        });

        confirmBeforeEnding.Text = "Ask before ending a process";
        confirmBeforeEnding.Checked = Settings.ConfirmBeforeEnding;
        confirmBeforeEnding.Location = new Point(28, 135);
        confirmBeforeEnding.AutoSize = true;
        AddCheck(confirmBeforeEnding);

        showOnlyApps.Text = "Show only apps with a window";
        showOnlyApps.Checked = Settings.ShowOnlyApps;
        showOnlyApps.Location = new Point(28, 174);
        showOnlyApps.AutoSize = true;
        AddCheck(showOnlyApps);

        startWithWindows.Text = "Start InstantKill when I sign in";
        startWithWindows.Checked = Settings.StartWithWindows;
        startWithWindows.Location = new Point(28, 213);
        startWithWindows.AutoSize = true;
        AddCheck(startWithWindows);

        var saveButton = new Button
        {
            Text = "Save",
            DialogResult = DialogResult.OK,
            Location = new Point(242, 263),
            Size = new Size(84, 34)
        };
        Theme.StyleButton(saveButton, primary: true);
        saveButton.Click += (_, _) =>
        {
            Settings.RefreshIntervalSeconds = (int)refreshInterval.Value;
            Settings.ConfirmBeforeEnding = confirmBeforeEnding.Checked;
            Settings.ShowOnlyApps = showOnlyApps.Checked;
            Settings.StartWithWindows = startWithWindows.Checked;
        };
        Controls.Add(saveButton);

        var cancelButton = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Location = new Point(332, 263),
            Size = new Size(84, 34)
        };
        Theme.StyleButton(cancelButton, primary: false);
        Controls.Add(cancelButton);
        AcceptButton = saveButton;
        CancelButton = cancelButton;
    }

    private void AddSetting(string name, string description, int y)
    {
        Controls.Add(new Label
        {
            Text = name,
            Location = new Point(28, y),
            AutoSize = true,
            ForeColor = Theme.Text
        });
        Controls.Add(new Label
        {
            Text = description,
            Location = new Point(28, y + 21),
            AutoSize = true,
            ForeColor = Theme.Muted
        });
    }

    private void AddCheck(CheckBox checkBox)
    {
        checkBox.ForeColor = Theme.Text;
        checkBox.BackColor = Theme.Background;
        Controls.Add(checkBox);
    }
}
