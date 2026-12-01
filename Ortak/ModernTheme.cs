using System.Drawing.Drawing2D;

namespace GoruntuIslemeProjesi.Ortak;

public enum ModernButtonVariant
{
    Primary,
    Accent,
    Secondary
}

/// <summary>
/// Tüm haftalarda ortak kullanılan, harici kütüphanesiz minimalist (Linear/Vercel/Apple) tasarım sistemi.
/// </summary>
public static class ModernTheme
{
    // Renk Paleti
    public static readonly Color Background = Color.FromArgb(248, 250, 252);     // #F8FAFC
    public static readonly Color Surface = Color.White;                          // #FFFFFF
    public static readonly Color SubtleSurface = Color.FromArgb(241, 245, 249);  // #F1F5F9
    public static readonly Color CanvasDark = Color.FromArgb(15, 23, 42);        // #0F172A (görüntü sahnesi)
    public static readonly Color Border = Color.FromArgb(226, 232, 240);         // #E2E8F0
    public static readonly Color BorderHover = Color.FromArgb(203, 213, 225);    // #CBD5E1
    public static readonly Color TextPrimary = Color.FromArgb(15, 23, 42);       // #0F172A
    public static readonly Color TextSecondary = Color.FromArgb(100, 116, 139);  // #64748B
    public static readonly Color PrimaryButton = Color.FromArgb(24, 24, 27);     // #18181B
    public static readonly Color PrimaryButtonHover = Color.FromArgb(39, 39, 42);// #27272A
    public static readonly Color Accent = Color.FromArgb(37, 99, 235);           // #2563EB
    public static readonly Color AccentHover = Color.FromArgb(29, 78, 216);      // #1D4ED8
    public static readonly Color AccentSoft = Color.FromArgb(239, 246, 255);     // #EFF6FF

    // Tipografi
    public static Font FontPageTitle => new("Segoe UI", 17F, FontStyle.Bold);
    public static Font FontSectionTitle => new("Segoe UI", 10.5F, FontStyle.Bold);
    public static Font FontCardTitle => new("Segoe UI", 10F, FontStyle.Bold);
    public static Font FontBody => new("Segoe UI", 9.5F, FontStyle.Regular);
    public static Font FontMuted => new("Segoe UI", 9F, FontStyle.Regular);
    public static Font FontCaption => new("Segoe UI", 8.5F, FontStyle.Bold);
    public static Font FontMono => new("Consolas", 9.5F, FontStyle.Bold);

    public static void StyleForm(Form form)
    {
        form.BackColor = Background;
        form.ForeColor = TextPrimary;
        form.Font = FontBody;
    }

    public static MenuStrip CreateMenuStrip()
    {
        return new MenuStrip
        {
            Dock = DockStyle.Top,
            BackColor = Surface,
            ForeColor = TextPrimary,
            Font = new Font("Segoe UI", 9.25F, FontStyle.Regular),
            Padding = new Padding(14, 6, 14, 6),
            RenderMode = ToolStripRenderMode.Professional,
            Renderer = new ModernMenuRenderer()
        };
    }

    public static RoundedButton CreateButton(
        string text,
        ModernButtonVariant variant = ModernButtonVariant.Secondary,
        int width = 0,
        int height = 34)
    {
        var btn = new RoundedButton
        {
            Text = text,
            Variant = variant,
            Height = height,
            AutoSize = width <= 0,
            MinimumSize = width > 0 ? new Size(width, height) : new Size(88, height),
            MaximumSize = width > 0 ? new Size(width, height) : new Size(0, height),
            Padding = new Padding(14, 0, 14, 0),
            Margin = new Padding(0, 2, 8, 2)
        };
        if (width > 0)
        {
            btn.Width = width;
        }
        return btn;
    }

    public static Label CreateFieldLabel(string text)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            ForeColor = TextSecondary,
            Font = FontMuted,
            Margin = new Padding(6, 9, 6, 4)
        };
    }

    public static Label CreateStatusLabel(string text = "")
    {
        return new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            AutoSize = true,
            ForeColor = TextSecondary,
            Font = FontMuted,
            Padding = new Padding(4, 6, 4, 2)
        };
    }

    public static PictureBox CreateImageBox()
    {
        return new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = CanvasDark
        };
    }

    /// <summary>
    /// Klasik GroupBox yerine ince kenarlıklı, yuvarlatılmış, başlıklı modern görüntü kartı oluşturur.
    /// </summary>
    public static ModernCard CreateImageCard(string title, PictureBox pb, out Label titleLabel)
    {
        var card = new ModernCard
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            Margin = new Padding(6),
            BorderRadius = 10
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        titleLabel = new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = FontCaption,
            ForeColor = TextPrimary,
            Padding = new Padding(2, 0, 2, 8),
            BackColor = Color.Transparent
        };

        var stage = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = CanvasDark,
            Padding = new Padding(4)
        };
        stage.Controls.Add(pb);

        layout.Controls.Add(titleLabel, 0, 0);
        layout.Controls.Add(stage, 0, 1);
        card.Controls.Add(layout);

        return card;
    }

    public static ModernCard CreateImageCard(string title, PictureBox pb)
    {
        return CreateImageCard(title, pb, out _);
    }

    /// <summary>
    /// Form üstü araç çubuğu için temiz, yuvarlatılmış beyaz kontrol yüzeyi oluşturur.
    /// </summary>
    public static ModernCard CreateToolbarCard(Control innerContent, string? sectionTitle = null)
    {
        var card = new ModernCard
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(14, 10, 14, 10),
            Margin = new Padding(0, 0, 0, 10),
            BorderRadius = 10
        };

        if (string.IsNullOrWhiteSpace(sectionTitle))
        {
            card.Controls.Add(innerContent);
            return card;
        }

        var stack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent
        };

        var lbl = new Label
        {
            Text = sectionTitle,
            AutoSize = true,
            Font = FontCaption,
            ForeColor = TextSecondary,
            Margin = new Padding(2, 0, 0, 6),
            BackColor = Color.Transparent
        };

        stack.Controls.Add(lbl, 0, 0);
        stack.Controls.Add(innerContent, 0, 1);
        card.Controls.Add(stack);
        return card;
    }

    /// <summary>
    /// Tablolarda gereksiz dikey çizgileri kaldırır; yalnızca ince yatay ayırıcı ve yumuşak hover/seçim uygular.
    /// </summary>
    public static void StyleDataGridView(DataGridView dgv)
    {
        dgv.BackgroundColor = Surface;
        dgv.BorderStyle = BorderStyle.None;
        dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        dgv.GridColor = Border;
        dgv.EnableHeadersVisualStyles = false;
        dgv.RowHeadersVisible = false;
        dgv.RowTemplate.Height = 38;
        dgv.ColumnHeadersHeight = 40;
        dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

        dgv.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Background,
            ForeColor = TextSecondary,
            Font = FontCaption,
            Padding = new Padding(10, 0, 10, 0),
            SelectionBackColor = Background,
            SelectionForeColor = TextSecondary
        };

        dgv.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Surface,
            ForeColor = TextPrimary,
            Font = FontBody,
            Padding = new Padding(10, 0, 10, 0),
            SelectionBackColor = AccentSoft,
            SelectionForeColor = TextPrimary
        };

        dgv.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(252, 253, 255),
            ForeColor = TextPrimary,
            Padding = new Padding(10, 0, 10, 0),
            SelectionBackColor = AccentSoft,
            SelectionForeColor = TextPrimary
        };
    }

    public static GraphicsPath CreateRoundedRectPath(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        if (radius <= 0)
        {
            path.AddRectangle(rect);
            return path;
        }

        int d = radius * 2;
        var arc = new Rectangle(rect.Location, new Size(d, d));

        path.AddArc(arc, 180, 90);
        arc.X = rect.Right - d;
        path.AddArc(arc, 270, 90);
        arc.Y = rect.Bottom - d;
        path.AddArc(arc, 0, 90);
        arc.X = rect.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }
}

/// <summary>
/// İnce 1px #E2E8F0 çerçeveli, yuvarlatılmış, opsiyonel hover destekli minimalist kart yüzeyi.
/// </summary>
public class ModernCard : Panel
{
    private bool _isHovered;

    public int BorderRadius { get; set; } = 10;
    public bool EnableHoverEffect { get; set; }
    public Color CardBackColor { get; set; } = ModernTheme.Surface;
    public Color HoverBackColor { get; set; } = Color.FromArgb(252, 253, 255);
    public Color BorderColor { get; set; } = ModernTheme.Border;
    public Color HoverBorderColor { get; set; } = ModernTheme.BorderHover;

    public ModernCard()
    {
        DoubleBuffered = true;
        BackColor = Color.Transparent;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
    }

    public void SetHovered(bool hovered)
    {
        if (!EnableHoverEffect || _isHovered == hovered) return;
        _isHovered = hovered;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        SetHovered(true);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (!ClientRectangle.Contains(PointToClient(MousePosition)))
        {
            SetHovered(false);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using GraphicsPath path = ModernTheme.CreateRoundedRectPath(rect, BorderRadius);
        using var fillBrush = new SolidBrush(_isHovered && EnableHoverEffect ? HoverBackColor : CardBackColor);
        using var borderPen = new Pen(_isHovered && EnableHoverEffect ? HoverBorderColor : BorderColor, 1F);

        e.Graphics.FillPath(fillBrush, path);
        e.Graphics.DrawPath(borderPen, path);
    }
}

/// <summary>
/// 8px yuvarlatılmış köşeli, odak halkalı (focus ring) ve yumuşak hover geçişli minimalist buton.
/// </summary>
public sealed class RoundedButton : Button
{
    private bool _isHovered;
    private bool _isPressed;

    public ModernButtonVariant Variant { get; set; } = ModernButtonVariant.Secondary;
    public int BorderRadius { get; set; } = 8;

    public RoundedButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        Font = new Font("Segoe UI", 9F, FontStyle.Regular);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _isHovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _isHovered = false;
        _isPressed = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        base.OnMouseDown(mevent);
        _isPressed = true;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        base.OnMouseUp(mevent);
        _isPressed = false;
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        Graphics g = pevent.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor == Color.Transparent ? ModernTheme.Surface : Parent?.BackColor ?? ModernTheme.Background);

        (Color bg, Color fg, Color border) = Variant switch
        {
            ModernButtonVariant.Primary => (
                _isPressed ? Color.FromArgb(9, 9, 11) : _isHovered ? ModernTheme.PrimaryButtonHover : ModernTheme.PrimaryButton,
                Color.White,
                ModernTheme.PrimaryButton),
            ModernButtonVariant.Accent => (
                _isPressed ? Color.FromArgb(30, 64, 175) : _isHovered ? ModernTheme.AccentHover : ModernTheme.Accent,
                Color.White,
                ModernTheme.Accent),
            _ => (
                _isPressed ? ModernTheme.SubtleSurface : _isHovered ? ModernTheme.Background : ModernTheme.Surface,
                ModernTheme.TextPrimary,
                _isHovered ? ModernTheme.BorderHover : ModernTheme.Border)
        };

        if (!Enabled)
        {
            bg = ModernTheme.SubtleSurface;
            fg = ModernTheme.TextSecondary;
            border = ModernTheme.Border;
        }

        var rect = new Rectangle(1, 1, Width - 3, Height - 3);
        using GraphicsPath path = ModernTheme.CreateRoundedRectPath(rect, BorderRadius);
        using var fillBrush = new SolidBrush(bg);
        using var borderPen = new Pen(border, 1F);

        g.FillPath(fillBrush, path);
        g.DrawPath(borderPen, path);

        // Focus ring
        if (Focused && ShowFocusCues)
        {
            var focusRect = new Rectangle(0, 0, Width - 1, Height - 1);
            using GraphicsPath focusPath = ModernTheme.CreateRoundedRectPath(focusRect, BorderRadius + 1);
            using var focusPen = new Pen(Color.FromArgb(140, ModernTheme.Accent), 1.5F);
            g.DrawPath(focusPen, focusPath);
        }

        TextRenderer.DrawText(
            g,
            Text,
            Font,
            rect,
            fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>
/// MenuStrip için düz, beyaz, ince alt çizgili minimalist renderer.
/// </summary>
internal sealed class ModernMenuRenderer : ToolStripProfessionalRenderer
{
    public ModernMenuRenderer() : base(new ModernMenuColorTable())
    {
        RoundedEdges = true;
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        if (e.ToolStrip is MenuStrip)
        {
            using var pen = new Pen(ModernTheme.Border, 1F);
            e.Graphics.DrawLine(pen, 0, e.ToolStrip.Height - 1, e.ToolStrip.Width, e.ToolStrip.Height - 1);
        }
        else
        {
            base.OnRenderToolStripBorder(e);
        }
    }
}

internal sealed class ModernMenuColorTable : ProfessionalColorTable
{
    public override Color MenuStripGradientBegin => ModernTheme.Surface;
    public override Color MenuStripGradientEnd => ModernTheme.Surface;
    public override Color MenuItemSelected => ModernTheme.SubtleSurface;
    public override Color MenuItemSelectedGradientBegin => ModernTheme.SubtleSurface;
    public override Color MenuItemSelectedGradientEnd => ModernTheme.SubtleSurface;
    public override Color MenuItemPressedGradientBegin => ModernTheme.SubtleSurface;
    public override Color MenuItemPressedGradientEnd => ModernTheme.SubtleSurface;
    public override Color MenuItemBorder => ModernTheme.Border;
    public override Color MenuBorder => ModernTheme.Border;
    public override Color ToolStripDropDownBackground => ModernTheme.Surface;
    public override Color ImageMarginGradientBegin => ModernTheme.Surface;
    public override Color ImageMarginGradientMiddle => ModernTheme.Surface;
    public override Color ImageMarginGradientEnd => ModernTheme.Surface;
}
