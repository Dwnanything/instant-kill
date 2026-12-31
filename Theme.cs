namespace InstantKill;

internal static class Theme
{
    public static readonly Color Background = Color.FromArgb(24, 25, 28);
    public static readonly Color Surface = Color.FromArgb(33, 35, 39);
    public static readonly Color SurfaceRaised = Color.FromArgb(43, 46, 51);
    public static readonly Color Border = Color.FromArgb(55, 58, 64);
    public static readonly Color Text = Color.FromArgb(240, 241, 243);
    public static readonly Color Muted = Color.FromArgb(157, 162, 170);
    public static readonly Color Accent = Color.FromArgb(96, 161, 255);
    public static readonly Color Danger = Color.FromArgb(224, 82, 82);
    public static readonly Font Font = new("Segoe UI", 9F);

    public static void StyleButton(Button button, bool primary)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = primary ? Accent : Border;
        button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(71, 133, 222) : SurfaceRaised;
        button.BackColor = primary ? Accent : Surface;
        button.ForeColor = Text;
        button.Font = Font;
        button.Cursor = Cursors.Hand;
        button.UseVisualStyleBackColor = false;
    }
}
