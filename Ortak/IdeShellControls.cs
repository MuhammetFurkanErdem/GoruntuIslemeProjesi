using System.Drawing.Drawing2D;

namespace GoruntuIslemeProjesi.Ortak;

/// <summary>
/// Üst Navbar için tam yuvarlatılmış kapsül (pill) şeklinde özel çizimli buton.
/// Aktif: #DFF2FE dolgu + #0369A1 metin, Hover: #F1F5F9 dolgu + #0F172A metin, Normal: şeffaf + #475569 metin.
/// </summary>
public sealed class PillNavButton : Control
{
    private static readonly Color ActiveFill = Color.FromArgb(223, 242, 254);   // #DFF2FE
    private static readonly Color ActiveText = Color.FromArgb(3, 105, 161);     // #0369A1
    private static readonly Color ActiveBorder = Color.FromArgb(186, 230, 253); // #BAE6FD
    private static readonly Color HoverFill = Color.FromArgb(241, 245, 249);    // #F1F5F9
    private static readonly Color HoverText = Color.FromArgb(15, 23, 42);       // #0F172A
    private static readonly Color NormalText = Color.FromArgb(71, 85, 105);     // #475569
    private static readonly Color EmptyWeekText = Color.FromArgb(100, 116, 139);// #64748B

    private static readonly Font NormalFont = new("Segoe UI", 10F, FontStyle.Regular);
    private static readonly Font ActiveFont = new("Segoe UI", 10F, FontStyle.Bold);

    private bool _isHovered;
    private bool _isActive;
    private bool _isPlaceholder;

    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (_isActive == value) return;
            _isActive = value;
            UpdatePreferredSize();
            Invalidate();
        }
    }

    public bool IsPlaceholder
    {
        get => _isPlaceholder;
        set
        {
            if (_isPlaceholder == value) return;
            _isPlaceholder = value;
            Invalidate();
        }
    }

    public PillNavButton(string text)
    {
        Text = text;
        Height = 36;
        Cursor = Cursors.Hand;
        Margin = new Padding(2, 10, 2, 10);
        DoubleBuffered = true;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint |
            ControlStyles.SupportsTransparentBackColor,
            true);
        BackColor = Color.White;
        UpdatePreferredSize();
    }

    private void UpdatePreferredSize()
    {
        Size measured = TextRenderer.MeasureText(Text, ActiveFont);
        Width = Math.Max(68, measured.Width + 24);
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        UpdatePreferredSize();
        Invalidate();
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
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Color.White);

        var rect = new Rectangle(1, 1, Width - 3, Height - 3);
        int radius = rect.Height / 2;

        if (_isActive)
        {
            using GraphicsPath path = ModernTheme.CreateRoundedRectPath(rect, radius);
            using var fill = new SolidBrush(ActiveFill);
            using var border = new Pen(ActiveBorder, 1F);
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }
        else if (_isHovered)
        {
            using GraphicsPath path = ModernTheme.CreateRoundedRectPath(rect, radius);
            using var fill = new SolidBrush(HoverFill);
            g.FillPath(fill, path);
        }

        Color textColor = _isActive
            ? ActiveText
            : _isHovered
                ? HoverText
                : _isPlaceholder
                    ? EmptyWeekText
                    : NormalText;

        Font font = _isActive ? ActiveFont : NormalFont;

        TextRenderer.DrawText(
            g,
            Text,
            font,
            rect,
            textColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }
}

/// <summary>
/// Sol Kenar Çubuğu (AI Sidebar) için kapsül satırlı ödev öğesi.
/// Aktif: #E0F2FE dolgu + #0369A1 metin + solda aktif çubuk; Hover: #EEF2F6 dolgu.
/// </summary>
public sealed class SidebarAssignmentItem : Control
{
    private static readonly Color ActiveFill = Color.FromArgb(224, 242, 254);   // #E0F2FE
    private static readonly Color ActiveText = Color.FromArgb(3, 105, 161);     // #0369A1
    private static readonly Color ActiveBar = Color.FromArgb(2, 132, 199);      // #0284C7
    private static readonly Color HoverFill = Color.FromArgb(238, 242, 246);    // #EEF2F6
    private static readonly Color NormalText = Color.FromArgb(51, 65, 85);      // #334155
    private static readonly Color CodeBadgeBg = Color.FromArgb(226, 232, 240);  // #E2E8F0
    private static readonly Color ActiveCodeBg = Color.FromArgb(186, 230, 253); // #BAE6FD

    private static readonly Font TitleNormalFont = new("Segoe UI", 9.5F, FontStyle.Regular);
    private static readonly Font TitleActiveFont = new("Segoe UI", 9.5F, FontStyle.Bold);
    private static readonly Font CodeFont = new("Consolas", 8.5F, FontStyle.Bold);

    private bool _isHovered;
    private bool _isActive;
    private bool _isCompact;

    public AssignmentDescriptor Descriptor { get; }

    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (_isActive == value) return;
            _isActive = value;
            Invalidate();
        }
    }

    public bool IsCompact
    {
        get => _isCompact;
        set
        {
            if (_isCompact == value) return;
            _isCompact = value;
            Invalidate();
        }
    }

    public SidebarAssignmentItem(AssignmentDescriptor descriptor)
    {
        Descriptor = descriptor;
        Height = 42;
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
        BackColor = ModernTheme.Background;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);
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
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? ModernTheme.Background);

        var rect = new Rectangle(1, 1, Width - 3, Height - 3);
        const int radius = 10;

        if (_isActive)
        {
            using GraphicsPath path = ModernTheme.CreateRoundedRectPath(rect, radius);
            using var fill = new SolidBrush(ActiveFill);
            g.FillPath(fill, path);

            // Sol kenarda zarif aktif çubuk
            var barRect = new Rectangle(rect.X + 4, rect.Y + 10, 3, rect.Height - 20);
            using GraphicsPath barPath = ModernTheme.CreateRoundedRectPath(barRect, 2);
            using var barBrush = new SolidBrush(ActiveBar);
            g.FillPath(barBrush, barPath);
        }
        else if (_isHovered)
        {
            using GraphicsPath path = ModernTheme.CreateRoundedRectPath(rect, radius);
            using var fill = new SolidBrush(HoverFill);
            g.FillPath(fill, path);
        }

        if (_isCompact)
        {
            // Daraltılmış kenar çubuğunda yalnızca ortalanmış ödev numarası (01..08)
            TextRenderer.DrawText(
                g,
                Descriptor.Code,
                CodeFont,
                rect,
                _isActive ? ActiveText : NormalText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            return;
        }

        // Numara rozeti
        var badgeRect = new Rectangle(rect.X + 14, rect.Y + (rect.Height - 22) / 2, 28, 22);
        using (GraphicsPath badgePath = ModernTheme.CreateRoundedRectPath(badgeRect, 6))
        using (var badgeBrush = new SolidBrush(_isActive ? ActiveCodeBg : CodeBadgeBg))
        {
            g.FillPath(badgeBrush, badgePath);
        }

        TextRenderer.DrawText(
            g,
            Descriptor.Code,
            CodeFont,
            badgeRect,
            _isActive ? ActiveText : ModernTheme.TextSecondary,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

        // Ödev başlığı
        var textRect = new Rectangle(badgeRect.Right + 10, rect.Y, rect.Right - badgeRect.Right - 18, rect.Height);
        TextRenderer.DrawText(
            g,
            Descriptor.Title,
            _isActive ? TitleActiveFont : TitleNormalFont,
            textRect,
            _isActive ? ActiveText : (_isHovered ? ModernTheme.TextPrimary : NormalText),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
    }
}

/// <summary>
/// Yuvarlatılmış çerçeveli, ince vektör büyüteç ikonlu ve odak halkalı anlık arama kutusu.
/// </summary>
public sealed class ModernSearchBox : Panel
{
    private readonly TextBox _textBox;
    private readonly Label _btnClear;
    private bool _isFocused;

    public event EventHandler? SearchTextChanged;

    public string SearchText
    {
        get => _textBox.Text;
        set => _textBox.Text = value;
    }

    public ModernSearchBox()
    {
        Height = 36;
        DoubleBuffered = true;
        BackColor = ModernTheme.Background;
        Padding = new Padding(32, 8, 26, 6);
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);

        _btnClear = new Label
        {
            Text = "×",
            Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
            ForeColor = ModernTheme.TextSecondary,
            BackColor = Color.White,
            Size = new Size(20, 20),
            TextAlign = ContentAlignment.MiddleCenter,
            Cursor = Cursors.Hand,
            Visible = false,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };

        _textBox = new TextBox
        {
            BorderStyle = BorderStyle.None,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.5F),
            BackColor = Color.White,
            ForeColor = ModernTheme.TextPrimary,
            PlaceholderText = "Ödevlerde ara..."
        };
        _textBox.GotFocus += (_, _) => { _isFocused = true; Invalidate(); };
        _textBox.LostFocus += (_, _) => { _isFocused = false; Invalidate(); };
        _textBox.TextChanged += (_, _) =>
        {
            _btnClear.Visible = !string.IsNullOrEmpty(_textBox.Text);
            SearchTextChanged?.Invoke(this, EventArgs.Empty);
        };
        _btnClear.Click += (_, _) =>
        {
            _textBox.Clear();
            _textBox.Focus();
        };

        Controls.Add(_textBox);
        Controls.Add(_btnClear);

        Resize += (_, _) =>
        {
            _btnClear.Location = new Point(Width - 24, (Height - _btnClear.Height) / 2);
        };
        Click += (_, _) => _textBox.Focus();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? ModernTheme.Background);

        var rect = new Rectangle(1, 1, Width - 3, Height - 3);
        using GraphicsPath path = ModernTheme.CreateRoundedRectPath(rect, 9);
        using var fill = new SolidBrush(Color.White);
        using var border = new Pen(_isFocused ? Color.FromArgb(2, 132, 199) : ModernTheme.Border, _isFocused ? 1.5F : 1F);

        g.FillPath(fill, path);
        g.DrawPath(border, path);

        // İnce vektör büyüteç ikonu (stroke-width: 1.5)
        using var iconPen = new Pen(_isFocused ? Color.FromArgb(2, 132, 199) : Color.FromArgb(148, 163, 184), 1.5F);
        int cy = Height / 2;
        g.DrawEllipse(iconPen, 11, cy - 6, 10, 10);
        g.DrawLine(iconPen, 19.5F, cy + 2.5F, 23F, cy + 6F);
    }
}

/// <summary>
/// Sağ çalışma alanı üstündeki 38px IDE sekme çubuğu öğesi (kısa başlık + × kapatma butonu).
/// </summary>
public sealed class IdeTabItem : Control
{
    private static readonly Color ActiveAccent = Color.FromArgb(2, 132, 199);   // #0284C7
    private static readonly Color HoverFill = Color.FromArgb(238, 242, 246);    // #EEF2F6
    private static readonly Color CloseHoverBg = Color.FromArgb(226, 232, 240); // #E2E8F0

    private static readonly Font NormalFont = new("Segoe UI", 9F, FontStyle.Regular);
    private static readonly Font ActiveFont = new("Segoe UI", 9F, FontStyle.Bold);

    private bool _isActive;
    private bool _isHovered;
    private bool _isCloseHovered;
    private Rectangle _closeRect;

    public string TabKey { get; }
    public event EventHandler? TabSelected;
    public event EventHandler? TabCloseRequested;

    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (_isActive == value) return;
            _isActive = value;
            Invalidate();
        }
    }

    public IdeTabItem(string tabKey, string title)
    {
        TabKey = tabKey;
        Text = title;
        Height = 38;
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
        Margin = Padding.Empty;
        BackColor = ModernTheme.Background;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);

        Size measured = TextRenderer.MeasureText(title, ActiveFont);
        Width = Math.Clamp(measured.Width + 46, 116, 210);
        UpdateCloseRect();
    }

    private void UpdateCloseRect()
    {
        _closeRect = new Rectangle(Width - 26, (Height - 18) / 2, 18, 18);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateCloseRect();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool closeHover = _closeRect.Contains(e.Location);
        if (_isCloseHovered != closeHover)
        {
            _isCloseHovered = closeHover;
            Invalidate();
        }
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
        _isCloseHovered = false;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);

        if (e.Button == MouseButtons.Middle)
        {
            TabCloseRequested?.Invoke(this, EventArgs.Empty);
            return;
        }

        if (e.Button != MouseButtons.Left) return;

        if (_closeRect.Contains(e.Location))
        {
            TabCloseRequested?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            TabSelected?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        Color bg = _isActive
            ? Color.White
            : _isHovered
                ? HoverFill
                : ModernTheme.Background;

        g.Clear(bg);

        using var borderPen = new Pen(ModernTheme.Border, 1F);
        // Sağ ayırıcı çizgi
        g.DrawLine(borderPen, Width - 1, 0, Width - 1, Height);

        if (_isActive)
        {
            // Üstte 2.5px vurgu şeridi
            using var accentBrush = new SolidBrush(ActiveAccent);
            g.FillRectangle(accentBrush, 0, 0, Width - 1, 3);
        }
        else
        {
            // Pasif sekmelerde alt sınır çizgisi
            g.DrawLine(borderPen, 0, Height - 1, Width, Height - 1);
        }

        // Başlık metni
        var textRect = new Rectangle(12, 0, _closeRect.Left - 16, Height);
        TextRenderer.DrawText(
            g,
            Text,
            _isActive ? ActiveFont : NormalFont,
            textRect,
            _isActive ? ModernTheme.TextPrimary : ModernTheme.TextSecondary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);

        // Kapatma (×) butonu
        if (_isCloseHovered)
        {
            using GraphicsPath cPath = ModernTheme.CreateRoundedRectPath(_closeRect, 5);
            using var cFill = new SolidBrush(CloseHoverBg);
            g.FillPath(cFill, cPath);
        }

        Color xColor = _isCloseHovered
            ? ModernTheme.TextPrimary
            : _isActive || _isHovered
                ? ModernTheme.TextSecondary
                : Color.FromArgb(148, 163, 184);

        using var xPen = new Pen(xColor, 1.5F);
        int cx = _closeRect.X + _closeRect.Width / 2;
        int cy = _closeRect.Y + _closeRect.Height / 2;
        g.DrawLine(xPen, cx - 3.5F, cy - 3.5F, cx + 3.5F, cy + 3.5F);
        g.DrawLine(xPen, cx + 3.5F, cy - 3.5F, cx - 3.5F, cy + 3.5F);
    }
}

/// <summary>
/// Sidebar toggle (☰) veya navbar yatay kaydırma (‹/›) için yuvarlatılmış sade ikon butonu.
/// </summary>
public sealed class FlatIconButton : Control
{
    private bool _isHovered;

    public FlatIconButton(string glyph, int size = 30)
    {
        Text = glyph;
        Size = new Size(size, size);
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
        Font = new Font("Segoe UI", 11F, FontStyle.Regular);
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);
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
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Color.White);

        if (_isHovered)
        {
            var rect = new Rectangle(1, 1, Width - 3, Height - 3);
            using GraphicsPath path = ModernTheme.CreateRoundedRectPath(rect, 7);
            using var fill = new SolidBrush(ModernTheme.SubtleSurface);
            g.FillPath(fill, path);
        }

        TextRenderer.DrawText(
            g,
            Text,
            Font,
            ClientRectangle,
            _isHovered ? ModernTheme.TextPrimary : ModernTheme.TextSecondary,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }
}
