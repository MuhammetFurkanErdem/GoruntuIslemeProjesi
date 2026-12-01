using System.Drawing.Drawing2D;
using System.Globalization;
using System.Reflection;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi;

public sealed class AnaForm : Form
{
    private sealed class OpenTabEntry(AssignmentDescriptor descriptor, IdeTabItem tabItem, Form embeddedForm)
    {
        public AssignmentDescriptor Descriptor { get; } = descriptor;
        public IdeTabItem TabItem { get; } = tabItem;
        public Form EmbeddedForm { get; } = embeddedForm;
    }

    private const int SidebarExpandedWidth = 270;
    private const int SidebarCollapsedWidth = 58;

    private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");

    private readonly ToolTip _toolTip = new() { AutoPopDelay = 5000, InitialDelay = 350 };
    private readonly Dictionary<int, PillNavButton> _weekNavButtons = new();
    private readonly List<OpenTabEntry> _openTabs = new();
    private readonly List<SidebarAssignmentItem> _sidebarItems = new();

    // Üst Navbar
    private readonly Panel _topNavBar;
    private readonly PillNavButton _btnDosya;
    private readonly ContextMenuStrip _fileMenu;
    private readonly Panel _navViewport;
    private readonly Panel _navStrip;
    private readonly FlatIconButton _btnNavScrollLeft;
    private readonly FlatIconButton _btnNavScrollRight;
    private int _navScrollOffset;

    // Sol Kenar Çubuğu (AI Sidebar)
    private readonly Panel _sidebarPanel;
    private readonly Panel _sidebarHeader;
    private readonly Label _lblSidebarWeek;
    private readonly Label _lblSidebarBadge;
    private readonly FlatIconButton _btnToggleSidebar;
    private readonly Panel _searchContainer;
    private readonly ModernSearchBox _searchBox;
    private readonly Panel _sidebarListPanel;
    private bool _isSidebarCollapsed;

    // Sağ Çalışma Alanı (IDE Workspace)
    private readonly Panel _workspacePanel;
    private readonly Panel _tabBarContainer;
    private readonly Panel _tabViewport;
    private readonly Panel _tabStrip;
    private readonly FlatIconButton _btnTabScrollLeft;
    private readonly FlatIconButton _btnTabScrollRight;
    private int _tabScrollOffset;
    private readonly Panel _workspaceHost;
    private readonly Panel _emptyStatePanel;
    private readonly Label _lblEmptyWeekTag;
    private readonly Label _lblEmptySummary;
    private readonly RoundedButton _btnQuickStart;

    private WeekDescriptor _selectedWeek;
    private string? _activeTabKey;

    public AnaForm()
    {
        Text = "Görüntü İşleme Dönem Projesi";
        Size = new Size(1380, 840);
        MinimumSize = new Size(960, 620);
        StartPosition = FormStartPosition.CenterScreen;
        ModernTheme.StyleForm(this);

        _selectedWeek = WeekRegistry.GetWeek(1);

        // 1) Dosya ContextMenuStrip
        _fileMenu = new ContextMenuStrip
        {
            Renderer = new ModernMenuRenderer(),
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.5F)
        };
        var mnuCloseAll = new ToolStripMenuItem("Tüm Sekmeleri Kapat", null, (_, _) => CloseAllTabs());
        var mnuExit = new ToolStripMenuItem("Çıkış", null, (_, _) => Close());
        _fileMenu.Items.Add(mnuCloseAll);
        _fileMenu.Items.Add(new ToolStripSeparator());
        _fileMenu.Items.Add(mnuExit);

        // 2) Üst Navbar (56px, beyaz, altta 1px #E2E8F0)
        _topNavBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 56,
            BackColor = Color.White,
            Padding = new Padding(14, 0, 14, 0)
        };
        _topNavBar.Paint += (_, e) =>
        {
            using var pen = new Pen(ModernTheme.Border, 1F);
            e.Graphics.DrawLine(pen, 0, _topNavBar.Height - 1, _topNavBar.Width, _topNavBar.Height - 1);
        };

        _btnDosya = new PillNavButton("Dosya ▾")
        {
            Location = new Point(14, 10)
        };
        _btnDosya.Click += (_, _) => _fileMenu.Show(_btnDosya, new Point(0, _btnDosya.Height + 4));

        var navDivider = new Panel
        {
            Width = 1,
            Height = 24,
            BackColor = ModernTheme.Border,
            Location = new Point(_btnDosya.Right + 10, 16)
        };

        _btnNavScrollLeft = new FlatIconButton("‹", 28) { Visible = false, BackColor = Color.White };
        _btnNavScrollLeft.Click += (_, _) => ScrollNavbar(-180);

        _btnNavScrollRight = new FlatIconButton("›", 28) { Visible = false, BackColor = Color.White };
        _btnNavScrollRight.Click += (_, _) => ScrollNavbar(180);

        _navViewport = new Panel
        {
            BackColor = Color.White,
            Height = 55
        };
        _navViewport.MouseWheel += (_, e) => ScrollNavbar(e.Delta > 0 ? -120 : 120);

        _navStrip = new Panel
        {
            BackColor = Color.White,
            Height = 55,
            Location = new Point(0, 0)
        };

        int pillX = 0;
        foreach (WeekDescriptor week in WeekRegistry.GetAllWeeks())
        {
            var pill = new PillNavButton(week.Title)
            {
                Location = new Point(pillX, 10),
                IsPlaceholder = week.Assignments.Count == 0
            };
            int weekNum = week.WeekNumber;
            pill.Click += (_, _) => SelectWeek(weekNum);
            _weekNavButtons[weekNum] = pill;
            _navStrip.Controls.Add(pill);
            pillX += pill.Width + 6;
        }
        _navStrip.Width = Math.Max(1, pillX - 6);

        _navViewport.Controls.Add(_navStrip);
        _topNavBar.Controls.Add(_btnDosya);
        _topNavBar.Controls.Add(navDivider);
        _topNavBar.Controls.Add(_btnNavScrollLeft);
        _topNavBar.Controls.Add(_navViewport);
        _topNavBar.Controls.Add(_btnNavScrollRight);
        _topNavBar.Resize += (_, _) => LayoutNavbar(navDivider.Right + 10);

        // 3) Sol Kenar Çubuğu (AI Sidebar: 270px, #F8FAFC, sağda 1px #E2E8F0)
        _sidebarPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = SidebarExpandedWidth,
            BackColor = ModernTheme.Background,
            Padding = new Padding(0, 0, 1, 0)
        };
        _sidebarPanel.Paint += (_, e) =>
        {
            using var pen = new Pen(ModernTheme.Border, 1F);
            e.Graphics.DrawLine(pen, _sidebarPanel.Width - 1, 0, _sidebarPanel.Width - 1, _sidebarPanel.Height);
        };

        _sidebarHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 52,
            BackColor = ModernTheme.Background,
            Padding = new Padding(16, 0, 12, 0)
        };

        _lblSidebarWeek = new Label
        {
            Text = "Hafta 1",
            Font = new Font("Segoe UI", 11.5F, FontStyle.Bold),
            ForeColor = ModernTheme.TextPrimary,
            AutoSize = true,
            Location = new Point(16, 15)
        };

        _lblSidebarBadge = new Label
        {
            Text = "8",
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(3, 105, 161),
            BackColor = Color.Transparent,
            Size = new Size(28, 22),
            TextAlign = ContentAlignment.MiddleCenter
        };
        _lblSidebarBadge.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, _lblSidebarBadge.Width - 1, _lblSidebarBadge.Height - 1);
            using GraphicsPath path = ModernTheme.CreateRoundedRectPath(rect, 10);
            using var brush = new SolidBrush(Color.FromArgb(224, 242, 254));
            e.Graphics.FillPath(brush, path);
            TextRenderer.DrawText(
                e.Graphics,
                _lblSidebarBadge.Text,
                _lblSidebarBadge.Font,
                rect,
                _lblSidebarBadge.ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };

        _btnToggleSidebar = new FlatIconButton("☰", 32)
        {
            BackColor = ModernTheme.Background
        };
        _toolTip.SetToolTip(_btnToggleSidebar, "Kenar çubuğunu daralt / genişlet");
        _btnToggleSidebar.Click += (_, _) => ToggleSidebar();

        _sidebarHeader.Controls.Add(_lblSidebarWeek);
        _sidebarHeader.Controls.Add(_lblSidebarBadge);
        _sidebarHeader.Controls.Add(_btnToggleSidebar);
        _sidebarHeader.Resize += (_, _) => LayoutSidebarHeader();

        _searchContainer = new Panel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(12, 2, 12, 10),
            BackColor = ModernTheme.Background
        };

        _searchBox = new ModernSearchBox
        {
            Dock = DockStyle.Fill
        };
        _searchBox.SearchTextChanged += (_, _) => RebuildSidebarList();
        _searchContainer.Controls.Add(_searchBox);

        _sidebarListPanel = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = ModernTheme.Background,
            Padding = new Padding(8, 4, 8, 12)
        };
        _sidebarListPanel.Resize += (_, _) => LayoutSidebarItems();

        // Sidebar dock sırası: Fill önce, Top'lar sonra
        _sidebarPanel.Controls.Add(_sidebarListPanel);
        _sidebarPanel.Controls.Add(_searchContainer);
        _sidebarPanel.Controls.Add(_sidebarHeader);

        // 4) Sağ Çalışma Alanı (IDE Workspace: #F1F5F9)
        _workspacePanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ModernTheme.SubtleSurface
        };

        // 4a) IDE Sekme Çubuğu (38px)
        _tabBarContainer = new Panel
        {
            Dock = DockStyle.Top,
            Height = 38,
            BackColor = ModernTheme.Background
        };
        _tabBarContainer.Paint += (_, e) =>
        {
            using var pen = new Pen(ModernTheme.Border, 1F);
            e.Graphics.DrawLine(pen, 0, _tabBarContainer.Height - 1, _tabBarContainer.Width, _tabBarContainer.Height - 1);
        };

        _btnTabScrollLeft = new FlatIconButton("‹", 26) { Visible = false, BackColor = ModernTheme.Background };
        _btnTabScrollLeft.Click += (_, _) => ScrollTabs(-160);

        _btnTabScrollRight = new FlatIconButton("›", 26) { Visible = false, BackColor = ModernTheme.Background };
        _btnTabScrollRight.Click += (_, _) => ScrollTabs(160);

        _tabViewport = new Panel
        {
            BackColor = ModernTheme.Background,
            Height = 38
        };
        _tabViewport.MouseWheel += (_, e) => ScrollTabs(e.Delta > 0 ? -120 : 120);

        _tabStrip = new Panel
        {
            BackColor = ModernTheme.Background,
            Height = 38,
            Location = new Point(0, 0)
        };
        _tabStrip.Paint += (_, e) =>
        {
            using var pen = new Pen(ModernTheme.Border, 1F);
            e.Graphics.DrawLine(pen, 0, _tabStrip.Height - 1, _tabStrip.Width, _tabStrip.Height - 1);
        };

        _tabViewport.Controls.Add(_tabStrip);
        _tabBarContainer.Controls.Add(_btnTabScrollLeft);
        _tabBarContainer.Controls.Add(_tabViewport);
        _tabBarContainer.Controls.Add(_btnTabScrollRight);
        _tabBarContainer.Resize += (_, _) => LayoutTabBar();

        // 4b) Gömülü Form Hostu + Boş Durum Karşılama Ekranı
        _workspaceHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ModernTheme.SubtleSurface
        };

        _emptyStatePanel = BuildEmptyStatePanel(out _lblEmptyWeekTag, out _lblEmptySummary, out _btnQuickStart);
        _workspaceHost.Controls.Add(_emptyStatePanel);

        _workspacePanel.Controls.Add(_workspaceHost);
        _workspacePanel.Controls.Add(_tabBarContainer);

        // Ana form dock sırası: Fill -> Left -> Top
        Controls.Add(_workspacePanel);
        Controls.Add(_sidebarPanel);
        Controls.Add(_topNavBar);

        Load += (_, _) =>
        {
            LayoutNavbar(navDivider.Right + 10);
            LayoutSidebarHeader();
            LayoutTabBar();
            SelectWeek(1);
        };

        FormClosing += (_, _) => CloseAllTabs();
    }

    private Panel BuildEmptyStatePanel(
        out Label lblWeekTag,
        out Label lblSummary,
        out RoundedButton btnQuickStart)
    {
        var container = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ModernTheme.SubtleSurface
        };

        var card = new ModernCard
        {
            Size = new Size(520, 290),
            BorderRadius = 14,
            Padding = new Padding(32, 28, 32, 28)
        };

        var iconCanvas = new Panel
        {
            Size = new Size(52, 52),
            BackColor = Color.Transparent,
            Anchor = AnchorStyles.Top
        };
        iconCanvas.Paint += (_, e) =>
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var bgRect = new Rectangle(1, 1, 49, 49);
            using GraphicsPath bgPath = ModernTheme.CreateRoundedRectPath(bgRect, 12);
            using var bgBrush = new SolidBrush(Color.FromArgb(224, 242, 254));
            g.FillPath(bgBrush, bgPath);

            // İnce çizgili (1.6px) modern katman/görüntü ikonu
            using var pen = new Pen(Color.FromArgb(3, 105, 161), 1.6F)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };
            g.DrawRoundedRectangle(pen, new Rectangle(14, 15, 24, 20), 4);
            g.DrawEllipse(pen, 19, 19, 4, 4);
            g.DrawLines(pen, new[] { new Point(15, 31), new Point(22, 25), new Point(28, 29), new Point(32, 26), new Point(37, 31) });
        };

        var lblTitle = new Label
        {
            Text = "Sol menüden bir ödev seçerek çalışma alanını başlatın",
            Font = new Font("Segoe UI", 12.5F, FontStyle.Bold),
            ForeColor = ModernTheme.TextPrimary,
            TextAlign = ContentAlignment.MiddleCenter,
            AutoSize = false,
            Size = new Size(456, 32)
        };

        lblWeekTag = new Label
        {
            Text = "HAFTA 1 · 8 ÖDEV HAZIR",
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(3, 105, 161),
            TextAlign = ContentAlignment.MiddleCenter,
            AutoSize = false,
            Size = new Size(456, 22)
        };

        lblSummary = new Label
        {
            Text = "",
            Font = ModernTheme.FontMuted,
            ForeColor = ModernTheme.TextSecondary,
            TextAlign = ContentAlignment.TopCenter,
            AutoSize = false,
            Size = new Size(456, 62)
        };

        btnQuickStart = ModernTheme.CreateButton("Hafta 1 · Ödev 1'i Başlat →", ModernButtonVariant.Primary, width: 220, height: 36);
        btnQuickStart.Click += (_, _) =>
        {
            if (_selectedWeek.Assignments.Count > 0)
            {
                OpenOrFocusAssignment(_selectedWeek.Assignments[0]);
            }
        };

        iconCanvas.Location = new Point((card.Width - iconCanvas.Width) / 2, 26);
        lblWeekTag.Location = new Point(32, 92);
        lblTitle.Location = new Point(32, 118);
        lblSummary.Location = new Point(32, 156);
        btnQuickStart.Location = new Point((card.Width - btnQuickStart.Width) / 2, 226);

        card.Controls.Add(iconCanvas);
        card.Controls.Add(lblWeekTag);
        card.Controls.Add(lblTitle);
        card.Controls.Add(lblSummary);
        card.Controls.Add(btnQuickStart);

        container.Controls.Add(card);
        container.Resize += (_, _) =>
        {
            card.Location = new Point(
                Math.Max(16, (container.Width - card.Width) / 2),
                Math.Max(16, (container.Height - card.Height) / 2));
        };

        return container;
    }

    private void SelectWeek(int weekNumber)
    {
        _selectedWeek = WeekRegistry.GetWeek(weekNumber);

        foreach ((int w, PillNavButton btn) in _weekNavButtons)
        {
            btn.IsActive = w == weekNumber;
        }

        _lblSidebarWeek.Text = _selectedWeek.Title;
        _lblSidebarBadge.Text = _selectedWeek.Assignments.Count.ToString();
        LayoutSidebarHeader();

        if (!string.IsNullOrEmpty(_searchBox.SearchText))
        {
            _searchBox.SearchText = string.Empty;
        }
        else
        {
            RebuildSidebarList();
        }

        UpdateEmptyStateContent();
    }

    private void UpdateEmptyStateContent()
    {
        if (_selectedWeek.Assignments.Count > 0)
        {
            _lblEmptyWeekTag.Text = $"{_selectedWeek.Title.ToUpper(TurkishCulture)} · {_selectedWeek.Assignments.Count} ÖDEV HAZIR";
            _lblEmptySummary.Text = _selectedWeek.TopicSummary;
            _btnQuickStart.Text = $"{_selectedWeek.Title} · Ödev 1'i Başlat →";
            _btnQuickStart.Visible = true;
        }
        else
        {
            _lblEmptyWeekTag.Text = $"{_selectedWeek.Title.ToUpper(TurkishCulture)} · HAZIRLANIYOR";
            _lblEmptySummary.Text = _selectedWeek.TopicSummary;
            _btnQuickStart.Visible = false;
        }
    }

    private void RebuildSidebarList()
    {
        _sidebarListPanel.SuspendLayout();
        try
        {
            foreach (Control ctrl in _sidebarListPanel.Controls)
            {
                ctrl.Dispose();
            }
            _sidebarListPanel.Controls.Clear();
            _sidebarItems.Clear();

            if (_selectedWeek.Assignments.Count == 0)
            {
                if (!_isSidebarCollapsed)
                {
                    var emptyCard = new ModernCard
                    {
                        Dock = DockStyle.Top,
                        Height = 104,
                        Padding = new Padding(14),
                        Margin = new Padding(4, 8, 4, 4),
                        BorderRadius = 10
                    };

                    var lblEmptyTitle = new Label
                    {
                        Text = "Bu hafta henüz eklenmedi",
                        Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                        ForeColor = ModernTheme.TextPrimary,
                        Dock = DockStyle.Top,
                        AutoSize = true
                    };

                    var lblEmptySub = new Label
                    {
                        Text = "İlgili haftanın kodlama ödevleri tamamlandığında burada listelenecektir.",
                        Font = new Font("Segoe UI", 8.5F),
                        ForeColor = ModernTheme.TextSecondary,
                        Dock = DockStyle.Fill,
                        Padding = new Padding(0, 6, 0, 0)
                    };

                    emptyCard.Controls.Add(lblEmptySub);
                    emptyCard.Controls.Add(lblEmptyTitle);
                    _sidebarListPanel.Controls.Add(emptyCard);
                }
                return;
            }

            string query = _searchBox.SearchText.Trim();
            IEnumerable<AssignmentDescriptor> filtered = _selectedWeek.Assignments;
            if (!string.IsNullOrEmpty(query))
            {
                filtered = filtered.Where(a =>
                    a.Title.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                    a.Code.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                    a.ShortDescription.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                    $"ödev {a.Order}".Contains(query, StringComparison.CurrentCultureIgnoreCase));
            }

            List<AssignmentDescriptor> items = filtered.ToList();
            if (items.Count == 0 && !_isSidebarCollapsed)
            {
                var lblNoMatch = new Label
                {
                    Text = $"\"{query}\" için eşleşen ödev bulunamadı.",
                    Font = ModernTheme.FontMuted,
                    ForeColor = ModernTheme.TextSecondary,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Dock = DockStyle.Top,
                    Height = 64
                };
                _sidebarListPanel.Controls.Add(lblNoMatch);
                return;
            }

            foreach (AssignmentDescriptor assignment in items)
            {
                var item = new SidebarAssignmentItem(assignment)
                {
                    IsCompact = _isSidebarCollapsed,
                    IsActive = assignment.Key == _activeTabKey
                };
                _toolTip.SetToolTip(item, $"{assignment.Code} · {assignment.Title}\n{assignment.ShortDescription}");
                item.Click += (_, _) => OpenOrFocusAssignment(assignment);

                _sidebarItems.Add(item);
                _sidebarListPanel.Controls.Add(item);
            }

            LayoutSidebarItems();
        }
        finally
        {
            _sidebarListPanel.ResumeLayout();
        }
    }

    private void LayoutSidebarItems()
    {
        int availWidth = Math.Max(36, _sidebarListPanel.ClientSize.Width - 16);
        int y = 4;
        foreach (SidebarAssignmentItem item in _sidebarItems)
        {
            item.IsCompact = _isSidebarCollapsed;
            item.Bounds = new Rectangle(8, y, availWidth, 42);
            y += item.Height + 4;
        }
    }

    private void ToggleSidebar()
    {
        _isSidebarCollapsed = !_isSidebarCollapsed;
        _sidebarPanel.Width = _isSidebarCollapsed ? SidebarCollapsedWidth : SidebarExpandedWidth;
        _lblSidebarWeek.Visible = !_isSidebarCollapsed;
        _lblSidebarBadge.Visible = !_isSidebarCollapsed;
        _searchContainer.Visible = !_isSidebarCollapsed;
        LayoutSidebarHeader();
        RebuildSidebarList();
    }

    private void LayoutSidebarHeader()
    {
        if (_isSidebarCollapsed)
        {
            _btnToggleSidebar.Location = new Point((_sidebarHeader.Width - _btnToggleSidebar.Width) / 2, 10);
            return;
        }

        _lblSidebarWeek.Location = new Point(16, 15);
        _lblSidebarBadge.Location = new Point(_lblSidebarWeek.Right + 8, 15);
        _btnToggleSidebar.Location = new Point(_sidebarHeader.Width - _btnToggleSidebar.Width - 10, 10);
    }

    private void OpenOrFocusAssignment(AssignmentDescriptor descriptor)
    {
        OpenTabEntry? existing = _openTabs.FirstOrDefault(t => t.Descriptor.Key == descriptor.Key);
        if (existing is not null)
        {
            ActivateTab(existing.Descriptor.Key);
            return;
        }

        // Gömülü Form Oluşturma (Pop-up yok; iş mantığına dokunulmadan sağ alana gömülür)
        Form embeddedForm = descriptor.CreateForm();
        embeddedForm.TopLevel = false;
        embeddedForm.FormBorderStyle = FormBorderStyle.None;
        embeddedForm.MinimumSize = Size.Empty;
        embeddedForm.Dock = DockStyle.Fill;

        var tabItem = new IdeTabItem(descriptor.Key, descriptor.TabTitle);
        _toolTip.SetToolTip(tabItem, $"{descriptor.TabTitle} — {descriptor.Title}");
        tabItem.TabSelected += (_, _) => ActivateTab(descriptor.Key);
        tabItem.TabCloseRequested += (_, _) => CloseTab(descriptor.Key);

        var entry = new OpenTabEntry(descriptor, tabItem, embeddedForm);
        _openTabs.Add(entry);
        _tabStrip.Controls.Add(tabItem);
        _workspaceHost.Controls.Add(embeddedForm);

        embeddedForm.Show();
        LayoutTabBar();
        ActivateTab(descriptor.Key);
        EnsureTabVisible(tabItem);

        // TopLevel=false formlarda Shown olayı otomatik tetiklenmediğinden layout sonrası 1 kez tetikle
        BeginInvoke(() =>
        {
            if (embeddedForm.IsDisposed) return;
            embeddedForm.PerformLayout();
            TriggerEmbeddedFormShown(embeddedForm);
        });
    }

    private static void TriggerEmbeddedFormShown(Form form)
    {
        MethodInfo? onShown = typeof(Form).GetMethod(
            "OnShown",
            BindingFlags.Instance | BindingFlags.NonPublic);
        onShown?.Invoke(form, [EventArgs.Empty]);
    }

    private void ActivateTab(string tabKey)
    {
        _activeTabKey = tabKey;
        _emptyStatePanel.Visible = false;

        foreach (OpenTabEntry entry in _openTabs)
        {
            bool isTarget = entry.Descriptor.Key == tabKey;
            entry.TabItem.IsActive = isTarget;
            entry.EmbeddedForm.Visible = isTarget;
            if (isTarget)
            {
                entry.EmbeddedForm.BringToFront();
            }
        }

        SyncSidebarActiveState();
    }

    private void CloseTab(string tabKey)
    {
        int index = _openTabs.FindIndex(t => t.Descriptor.Key == tabKey);
        if (index < 0) return;

        OpenTabEntry entry = _openTabs[index];
        bool wasActive = entry.Descriptor.Key == _activeTabKey;

        _openTabs.RemoveAt(index);
        _tabStrip.Controls.Remove(entry.TabItem);
        entry.TabItem.Dispose();

        _workspaceHost.Controls.Remove(entry.EmbeddedForm);
        if (!entry.EmbeddedForm.IsDisposed)
        {
            entry.EmbeddedForm.Close();
            entry.EmbeddedForm.Dispose();
        }

        LayoutTabBar();

        if (_openTabs.Count == 0)
        {
            _activeTabKey = null;
            _emptyStatePanel.Visible = true;
            _emptyStatePanel.BringToFront();
            SyncSidebarActiveState();
            return;
        }

        if (wasActive)
        {
            int nextIndex = Math.Min(index, _openTabs.Count - 1);
            ActivateTab(_openTabs[nextIndex].Descriptor.Key);
        }
    }

    private void CloseAllTabs()
    {
        foreach (OpenTabEntry entry in _openTabs.ToList())
        {
            _tabStrip.Controls.Remove(entry.TabItem);
            entry.TabItem.Dispose();

            _workspaceHost.Controls.Remove(entry.EmbeddedForm);
            if (!entry.EmbeddedForm.IsDisposed)
            {
                entry.EmbeddedForm.Close();
                entry.EmbeddedForm.Dispose();
            }
        }

        _openTabs.Clear();
        _activeTabKey = null;
        _tabScrollOffset = 0;
        LayoutTabBar();

        if (!_emptyStatePanel.IsDisposed)
        {
            _emptyStatePanel.Visible = true;
            _emptyStatePanel.BringToFront();
            SyncSidebarActiveState();
        }
    }

    private void SyncSidebarActiveState()
    {
        foreach (SidebarAssignmentItem item in _sidebarItems)
        {
            item.IsActive = item.Descriptor.Key == _activeTabKey;
        }
    }

    private void LayoutNavbar(int startX)
    {
        int rightEdge = _topNavBar.ClientSize.Width - 14;
        int available = Math.Max(60, rightEdge - startX);
        bool needsScroll = _navStrip.Width > available;

        _btnNavScrollLeft.Visible = needsScroll;
        _btnNavScrollRight.Visible = needsScroll;

        if (needsScroll)
        {
            _btnNavScrollLeft.Location = new Point(startX, 14);
            _btnNavScrollRight.Location = new Point(rightEdge - _btnNavScrollRight.Width, 14);
            _navViewport.Bounds = new Rectangle(
                _btnNavScrollLeft.Right + 4,
                0,
                Math.Max(40, _btnNavScrollRight.Left - _btnNavScrollLeft.Right - 8),
                55);
        }
        else
        {
            _navScrollOffset = 0;
            _navViewport.Bounds = new Rectangle(startX, 0, available, 55);
        }

        ClampNavScroll();
    }

    private void ScrollNavbar(int delta)
    {
        _navScrollOffset += delta;
        ClampNavScroll();
    }

    private void ClampNavScroll()
    {
        int maxScroll = Math.Max(0, _navStrip.Width - _navViewport.Width);
        _navScrollOffset = Math.Clamp(_navScrollOffset, 0, maxScroll);
        _navStrip.Location = new Point(-_navScrollOffset, 0);
    }

    private void LayoutTabBar()
    {
        int x = 0;
        foreach (OpenTabEntry entry in _openTabs)
        {
            entry.TabItem.Location = new Point(x, 0);
            x += entry.TabItem.Width;
        }
        _tabStrip.Width = Math.Max(x, _tabBarContainer.ClientSize.Width);

        int totalTabsWidth = x;
        int avail = _tabBarContainer.ClientSize.Width;
        bool needsScroll = totalTabsWidth > avail;

        _btnTabScrollLeft.Visible = needsScroll;
        _btnTabScrollRight.Visible = needsScroll;

        if (needsScroll)
        {
            _btnTabScrollLeft.Location = new Point(2, 6);
            _btnTabScrollRight.Location = new Point(avail - _btnTabScrollRight.Width - 2, 6);
            _tabViewport.Bounds = new Rectangle(
                _btnTabScrollLeft.Right + 2,
                0,
                Math.Max(40, _btnTabScrollRight.Left - _btnTabScrollLeft.Right - 4),
                38);
        }
        else
        {
            _tabScrollOffset = 0;
            _tabViewport.Bounds = new Rectangle(0, 0, avail, 38);
        }

        ClampTabScroll(totalTabsWidth);
    }

    private void ScrollTabs(int delta)
    {
        int totalTabsWidth = _openTabs.Sum(t => t.TabItem.Width);
        _tabScrollOffset += delta;
        ClampTabScroll(totalTabsWidth);
    }

    private void EnsureTabVisible(IdeTabItem tab)
    {
        int totalTabsWidth = _openTabs.Sum(t => t.TabItem.Width);
        if (tab.Left < _tabScrollOffset)
        {
            _tabScrollOffset = tab.Left;
        }
        else if (tab.Right > _tabScrollOffset + _tabViewport.Width)
        {
            _tabScrollOffset = tab.Right - _tabViewport.Width;
        }
        ClampTabScroll(totalTabsWidth);
    }

    private void ClampTabScroll(int totalTabsWidth)
    {
        int maxScroll = Math.Max(0, totalTabsWidth - _tabViewport.Width);
        _tabScrollOffset = Math.Clamp(_tabScrollOffset, 0, maxScroll);
        _tabStrip.Location = new Point(-_tabScrollOffset, 0);
    }
}

internal static class GraphicsExtensions
{
    public static void DrawRoundedRectangle(this Graphics g, Pen pen, Rectangle rect, int radius)
    {
        using GraphicsPath path = ModernTheme.CreateRoundedRectPath(rect, radius);
        g.DrawPath(pen, path);
    }
}
