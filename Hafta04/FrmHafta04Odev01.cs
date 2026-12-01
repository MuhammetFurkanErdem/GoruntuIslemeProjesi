using System.Drawing.Drawing2D;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta04;

public sealed class FrmHafta04Odev01 : Form
{
    private FastBitmap? _sourceFast;
    private readonly List<Point> _srcPoints = new(4); // 1, 2, 3, 4 (Kırmızı)
    private readonly List<Point> _dstPoints = new(4); // a, b, c, d (Yeşil)

    private readonly PictureBox _pbInput;
    private readonly PictureBox _pbRawForward;
    private readonly PictureBox _pbAlias9Neighbor;
    private readonly PictureBox _pbInverseBilinear;
    private readonly TabControl _tabResults;

    private readonly TextBox[] _txtSrcCoords = new TextBox[4];
    private readonly TextBox[] _txtDstCoords = new TextBox[4];
    private readonly Label _lblStepGuide;
    private readonly Label _lblMatrixSummary;
    private readonly Label _lblInfo;

    private static readonly string[] SrcLabels = ["1 (Sol-Üst)", "2 (Sağ-Üst)", "3 (Sol-Alt)", "4 (Sağ-Alt)"];
    private static readonly string[] DstLabels = ["a (X1,Y1)", "b (X2,Y2)", "c (X3,Y3)", "d (X4,Y4)"];
    private static readonly string[] DstShort = ["a", "b", "c", "d"];

    public FrmHafta04Odev01()
    {
        Text = "Hafta 4 — Ödev 1: Mouse ile 8 Nokta Seçerek Perspektif Düzeltme ve 9 Komşulu Alias Giderme";
        Size = new Size(1340, 820);
        StartPosition = FormStartPosition.CenterParent;
        ModernTheme.StyleForm(this);

        _pbInput = ModernTheme.CreateImageBox();
        _pbInput.Cursor = Cursors.Cross;
        _pbInput.MouseDown += PbInput_MouseDown;
        _pbInput.Paint += PbInput_Paint;

        _pbRawForward = ModernTheme.CreateImageBox();
        _pbAlias9Neighbor = ModernTheme.CreateImageBox();
        _pbInverseBilinear = ModernTheme.CreateImageBox();
        _tabResults = new TabControl { Dock = DockStyle.Fill };

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(16, 12, 16, 12),
            BackColor = Color.Transparent
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // Üst kontrol barı
        var flowTop = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };

        var btnYukle = ModernTheme.CreateButton("Resim Yükle", ModernButtonVariant.Secondary, width: 110);
        btnYukle.Click += (_, _) => LoadImage();

        var btnFullFrameTarget = ModernTheme.CreateButton("Hedefi Tam Çerçeve Yap (0,0 – W,H)", ModernButtonVariant.Accent, width: 245);
        btnFullFrameTarget.Click += (_, _) => FillFullFrameTargets();

        var btnUygula = ModernTheme.CreateButton("Perspektif Uygula", ModernButtonVariant.Primary, width: 145);
        btnUygula.Click += (_, _) => RunPerspectiveTransform();

        var btnUndo = ModernTheme.CreateButton("Son Noktayı Geri Al", ModernButtonVariant.Secondary, width: 145);
        btnUndo.Click += (_, _) => UndoLastPoint();

        var btnSifirla = ModernTheme.CreateButton("Noktaları Sıfırla", ModernButtonVariant.Secondary, width: 122);
        btnSifirla.Click += (_, _) => ResetPoints();

        var btnKaydet = ModernTheme.CreateButton("Aktif Sonucu Kaydet", ModernButtonVariant.Secondary, width: 150);
        btnKaydet.Click += (_, _) => SaveActiveResult();

        flowTop.Controls.Add(btnYukle);
        flowTop.Controls.Add(btnFullFrameTarget);
        flowTop.Controls.Add(btnUygula);
        flowTop.Controls.Add(btnUndo);
        flowTop.Controls.Add(btnSifirla);
        flowTop.Controls.Add(btnKaydet);

        ModernCard toolbarCard = ModernTheme.CreateToolbarCard(flowTop, "8 NOKTALI PERSPEKTİF DÜZELTME (GAUSS-JORDAN 8×8 MATRİS TERSİ + 9 KOMŞULU ALİAS GİDERME + BİLİNEAR)");

        // Ana içerik: Sol Giriş Resmi (%38), Orta Sonuç Sekmeleri (%40), Sağ Koordinat & Matris Paneli (%22)
        var bodyGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0, 4, 0, 6),
            BackColor = Color.Transparent
        };
        bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
        bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
        bodyGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22F));

        bodyGrid.Controls.Add(ModernTheme.CreateImageCard("Kaynak Görüntü — 1–4 (Kırmızı) & a–d (Yeşil) Noktalarını Tıklayın", _pbInput), 0, 0);

        // Orta: 3 Karşılaştırma Sekmesi (Ham / 9 Komşu Alias / Ters Bilinear)
        var tabRaw = new TabPage("1) Ham Perspektif") { Padding = new Padding(4), BackColor = ModernTheme.Background };
        tabRaw.Controls.Add(ModernTheme.CreateImageCard("İleri Perspektif (Alias Boşluklu Ham Çıktı)", _pbRawForward));

        var tabAlias = new TabPage("2) 9 Komşu Alias Düzeltmeli") { Padding = new Padding(4), BackColor = ModernTheme.Background };
        tabAlias.Controls.Add(ModernTheme.CreateImageCard("3×3 (9 Piksel) Komşu Ortalamasıyla Alias Düzeltmeli", _pbAlias9Neighbor));

        var tabInverse = new TabPage("3) Ters Haritalama + Bilinear") { Padding = new Padding(4), BackColor = ModernTheme.Background };
        tabInverse.Controls.Add(ModernTheme.CreateImageCard("Ters Perspektif (H⁻¹) + Bilinear İnterpolasyon", _pbInverseBilinear));

        _tabResults.TabPages.Add(tabAlias);
        _tabResults.TabPages.Add(tabRaw);
        _tabResults.TabPages.Add(tabInverse);

        var resultWrapper = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4), BackColor = Color.Transparent };
        resultWrapper.Controls.Add(_tabResults);
        bodyGrid.Controls.Add(resultWrapper, 1, 0);

        // Sağ: 8 Nokta Koordinat İzleme + 3x3 Katsayı Özeti
        var rightScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.Transparent };
        var rightCard = new ModernCard { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(12), Margin = new Padding(6), BorderRadius = 10 };
        var rightStack = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, RowCount = 5, BackColor = Color.Transparent };

        _lblStepGuide = new Label
        {
            Text = "Adım 1: 4 Kaynak nokta (1–4) tıklayın",
            Font = ModernTheme.FontCaption,
            ForeColor = Color.FromArgb(220, 38, 38),
            AutoSize = true,
            Padding = new Padding(2, 0, 2, 8)
        };

        var srcGrid = BuildCoordGrid("KAYNAK NOKTALAR (KIRMIZI 1–4)", SrcLabels, _txtSrcCoords, Color.FromArgb(220, 38, 38));
        var dstGrid = BuildCoordGrid("HEDEF NOKTALAR (YEŞİL a–d)", DstLabels, _txtDstCoords, Color.FromArgb(22, 163, 74));

        _lblMatrixSummary = new Label
        {
            Text = "3×3 Perspektif Matrisi (H):\nHenüz hesaplanmadı.",
            Font = new Font("Consolas", 8F),
            ForeColor = ModernTheme.TextSecondary,
            AutoSize = true,
            Padding = new Padding(2, 10, 2, 4)
        };

        rightStack.Controls.Add(_lblStepGuide, 0, 0);
        rightStack.Controls.Add(srcGrid, 0, 1);
        rightStack.Controls.Add(dstGrid, 0, 2);
        rightStack.Controls.Add(_lblMatrixSummary, 0, 3);
        rightCard.Controls.Add(rightStack);
        rightScroll.Controls.Add(rightCard);

        bodyGrid.Controls.Add(rightScroll, 2, 0);

        _lblInfo = ModernTheme.CreateStatusLabel("Resim yükleyin. Önce 4 kaynak köşeyi (1:Sol-Üst, 2:Sağ-Üst, 3:Sol-Alt, 4:Sağ-Alt), ardından 4 hedef köşeyi (a–d) mouse ile tıklayın.");

        mainLayout.Controls.Add(toolbarCard, 0, 0);
        mainLayout.Controls.Add(bodyGrid, 0, 1);
        mainLayout.Controls.Add(_lblInfo, 0, 2);

        Controls.Add(mainLayout);
        FormClosed += (_, _) => DisposeImages();
    }

    private static TableLayoutPanel BuildCoordGrid(string header, string[] labels, TextBox[] boxes, Color headerColor)
    {
        var tbl = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 5,
            Margin = new Padding(0, 4, 0, 8),
            BackColor = Color.Transparent
        };
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        var lblHead = new Label
        {
            Text = header,
            Font = ModernTheme.FontCaption,
            ForeColor = headerColor,
            AutoSize = true,
            Margin = new Padding(2, 2, 2, 6)
        };
        tbl.SetColumnSpan(lblHead, 2);
        tbl.Controls.Add(lblHead, 0, 0);

        for (int i = 0; i < 4; i++)
        {
            var lbl = new Label
            {
                Text = labels[i],
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = ModernTheme.TextSecondary,
                AutoSize = true,
                Margin = new Padding(2, 6, 6, 2)
            };
            var tb = new TextBox
            {
                ReadOnly = true,
                Text = "-",
                Font = new Font("Consolas", 8.5F),
                Dock = DockStyle.Fill,
                BackColor = ModernTheme.Background,
                TextAlign = HorizontalAlignment.Center,
                Margin = new Padding(0, 2, 0, 2)
            };
            boxes[i] = tb;
            tbl.Controls.Add(lbl, 0, i + 1);
            tbl.Controls.Add(tb, 1, i + 1);
        }

        return tbl;
    }

    private void LoadImage()
    {
        using Bitmap? loaded = ImageHelper.OpenImageDialog(this);
        if (loaded is null) return;

        _sourceFast = FastBitmap.FromBitmap(loaded);
        ImageHelper.SetPictureBoxImage(_pbInput, _sourceFast.ToBitmap());
        ResetPoints();
        _lblInfo.Text = $"Görüntü Yüklendi ({_sourceFast.Width}×{_sourceFast.Height}). Sırayla 4 kaynak noktaya (1–4), sonra 4 hedef noktaya (a–d) tıklayın.";
    }

    private void PbInput_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_sourceFast is null || e.Button != MouseButtons.Left) return;

        Point? pt = ImageHelper.TranslateZoomMousePosition(_pbInput, e.Location);
        if (pt is null) return;

        if (_srcPoints.Count < 4)
        {
            _srcPoints.Add(pt.Value);
        }
        else if (_dstPoints.Count < 4)
        {
            _dstPoints.Add(pt.Value);
        }
        else
        {
            // 8 nokta zaten doluysa baştan yeni seçim başlat
            _srcPoints.Clear();
            _dstPoints.Clear();
            _srcPoints.Add(pt.Value);
        }

        RefreshCoordPanels();
        _pbInput.Invalidate();

        if (_srcPoints.Count == 4 && _dstPoints.Count == 4)
        {
            RunPerspectiveTransform();
        }
    }

    private void FillFullFrameTargets()
    {
        if (_sourceFast is null)
        {
            MessageBox.Show(this, "Lütfen önce bir görüntü yükleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        int w = _sourceFast.Width - 1;
        int h = _sourceFast.Height - 1;

        _dstPoints.Clear();
        _dstPoints.Add(new Point(0, 0));     // a: Sol-Üst
        _dstPoints.Add(new Point(w, 0));     // b: Sağ-Üst
        _dstPoints.Add(new Point(0, h));     // c: Sol-Alt
        _dstPoints.Add(new Point(w, h));     // d: Sağ-Alt

        RefreshCoordPanels();
        _pbInput.Invalidate();

        if (_srcPoints.Count == 4)
        {
            RunPerspectiveTransform();
        }
        else
        {
            _lblInfo.Text = "Hedef noktalar tam çerçeve (0,0 – W,H) ayarlandı. Şimdi 4 kaynak noktayı (1–4) tıklayın.";
        }
    }

    private void UndoLastPoint()
    {
        if (_dstPoints.Count > 0) _dstPoints.RemoveAt(_dstPoints.Count - 1);
        else if (_srcPoints.Count > 0) _srcPoints.RemoveAt(_srcPoints.Count - 1);
        RefreshCoordPanels();
        _pbInput.Invalidate();
    }

    private void ResetPoints()
    {
        _srcPoints.Clear();
        _dstPoints.Clear();
        RefreshCoordPanels();
        _lblMatrixSummary.Text = "3×3 Perspektif Matrisi (H):\nHenüz hesaplanmadı.";
        ImageHelper.SetPictureBoxImage(_pbRawForward, null);
        ImageHelper.SetPictureBoxImage(_pbAlias9Neighbor, null);
        ImageHelper.SetPictureBoxImage(_pbInverseBilinear, null);
        _pbInput.Invalidate();
    }

    private void RefreshCoordPanels()
    {
        for (int i = 0; i < 4; i++)
        {
            _txtSrcCoords[i].Text = i < _srcPoints.Count ? $"({_srcPoints[i].X}, {_srcPoints[i].Y})" : "-";
            _txtDstCoords[i].Text = i < _dstPoints.Count ? $"({_dstPoints[i].X}, {_dstPoints[i].Y})" : "-";
        }

        if (_srcPoints.Count < 4)
        {
            _lblStepGuide.ForeColor = Color.FromArgb(220, 38, 38);
            _lblStepGuide.Text = $"Adım 1 ({_srcPoints.Count}/4): {SrcLabels[_srcPoints.Count]} tıklayın";
        }
        else if (_dstPoints.Count < 4)
        {
            _lblStepGuide.ForeColor = Color.FromArgb(22, 163, 74);
            _lblStepGuide.Text = $"Adım 2 ({_dstPoints.Count}/4): {DstLabels[_dstPoints.Count]} tıklayın";
        }
        else
        {
            _lblStepGuide.ForeColor = ModernTheme.Accent;
            _lblStepGuide.Text = "8/8 Nokta Hazır — Perspektif hesaplandı";
        }
    }

    private void PbInput_Paint(object? sender, PaintEventArgs e)
    {
        if (_pbInput.Image is null) return;

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var font = new Font("Consolas", 9F, FontStyle.Bold);

        // Kaynak dörtgeni (1→2→4→3→1 sırasıyla kenar çizimi)
        PointF[] srcScreen = _srcPoints.Select(p => ImageHelper.ImageToPictureBoxPoint(_pbInput, p)).ToArray();
        if (srcScreen.Length >= 2)
        {
            using var srcPen = new Pen(Color.FromArgb(239, 68, 68), 2F);
            DrawQuadEdges(g, srcPen, srcScreen);
        }

        // Hedef dörtgeni (a→b→d→c→a)
        PointF[] dstScreen = _dstPoints.Select(p => ImageHelper.ImageToPictureBoxPoint(_pbInput, p)).ToArray();
        if (dstScreen.Length >= 2)
        {
            using var dstPen = new Pen(Color.FromArgb(34, 197, 94), 2F);
            DrawQuadEdges(g, dstPen, dstScreen);
        }

        // Eşleşme çizgileri (1→a, 2→b, 3→c, 4→d)
        int pairCount = Math.Min(srcScreen.Length, dstScreen.Length);
        if (pairCount > 0)
        {
            using var matchPen = new Pen(Color.FromArgb(250, 204, 21), 1.6F) { DashStyle = DashStyle.Dash };
            for (int i = 0; i < pairCount; i++)
            {
                g.DrawLine(matchPen, srcScreen[i], dstScreen[i]);
            }
        }

        // Kırmızı kaynak noktalar (1, 2, 3, 4)
        for (int i = 0; i < srcScreen.Length; i++)
        {
            DrawLabeledMarker(g, srcScreen[i], (i + 1).ToString(), Color.FromArgb(239, 68, 68), font);
        }

        // Yeşil hedef noktalar (a, b, c, d)
        for (int i = 0; i < dstScreen.Length; i++)
        {
            DrawLabeledMarker(g, dstScreen[i], DstShort[i], Color.FromArgb(34, 197, 94), font);
        }
    }

    private static void DrawQuadEdges(Graphics g, Pen pen, PointF[] pts)
    {
        // Nokta sırası: 0=Sol-Üst, 1=Sağ-Üst, 2=Sol-Alt, 3=Sağ-Alt
        if (pts.Length >= 2) g.DrawLine(pen, pts[0], pts[1]);
        if (pts.Length >= 3) g.DrawLine(pen, pts[0], pts[2]);
        if (pts.Length == 4)
        {
            g.DrawLine(pen, pts[1], pts[3]);
            g.DrawLine(pen, pts[2], pts[3]);
        }
    }

    private static void DrawLabeledMarker(Graphics g, PointF p, string label, Color color, Font font)
    {
        using var fill = new SolidBrush(color);
        using var border = new Pen(Color.White, 1.8F);
        g.FillEllipse(fill, p.X - 8, p.Y - 8, 16, 16);
        g.DrawEllipse(border, p.X - 8, p.Y - 8, 16, 16);

        SizeF sz = g.MeasureString(label, font);
        g.DrawString(label, font, Brushes.White, p.X - sz.Width / 2f + 0.5f, p.Y - sz.Height / 2f + 0.5f);
    }

    private void RunPerspectiveTransform()
    {
        if (_sourceFast is null)
        {
            MessageBox.Show(this, "Lütfen önce bir görüntü yükleyin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_srcPoints.Count < 4 || _dstPoints.Count < 4)
        {
            MessageBox.Show(this, "Perspektif dönüşümü için 4 kaynak (1–4) ve 4 hedef (a–d) nokta seçilmelidir.", "Eksik Nokta", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // 8x8 Lineer Denklem Sistemi: A * h = b
        // X = (a00*x + a01*y + a02) / (a20*x + a21*y + 1)
        // Y = (a10*x + a11*y + a12) / (a20*x + a21*y + 1)
        var matA = new double[8, 8];
        var vecB = new double[8];

        for (int i = 0; i < 4; i++)
        {
            double x = _srcPoints[i].X;
            double y = _srcPoints[i].Y;
            double X = _dstPoints[i].X;
            double Y = _dstPoints[i].Y;

            int r0 = i * 2;
            int r1 = r0 + 1;

            matA[r0, 0] = x; matA[r0, 1] = y; matA[r0, 2] = 1;
            matA[r0, 3] = 0; matA[r0, 4] = 0; matA[r0, 5] = 0;
            matA[r0, 6] = -x * X; matA[r0, 7] = -y * X;
            vecB[r0] = X;

            matA[r1, 0] = 0; matA[r1, 1] = 0; matA[r1, 2] = 0;
            matA[r1, 3] = x; matA[r1, 4] = y; matA[r1, 5] = 1;
            matA[r1, 6] = -x * Y; matA[r1, 7] = -y * Y;
            vecB[r1] = Y;
        }

        double[,]? invA = MatrixHelper.MatrisTersiniAl(matA);
        if (invA is null)
        {
            MessageBox.Show(this, "Seçilen noktalar doğrusal/tekil olduğundan 8×8 matrisin tersi alınamadı. Farklı 4 köşe seçin.", "Matris Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        double[] h = MatrixHelper.MultiplyMatrixVector(invA, vecB);
        double a00 = h[0], a01 = h[1], a02 = h[2];
        double a10 = h[3], a11 = h[4], a12 = h[5];
        double a20 = h[6], a21 = h[7], a22 = 1.0;

        _lblMatrixSummary.Text =
            "3×3 Perspektif Matrisi (H):\n" +
            $"[{a00,7:0.000} {a01,7:0.000} {a02,7:0.0}]\n" +
            $"[{a10,7:0.000} {a11,7:0.000} {a12,7:0.0}]\n" +
            $"[{a20,7:0.000} {a21,7:0.000} {a22,7:0.000}]";

        int w = _sourceFast.Width;
        int hImg = _sourceFast.Height;

        // 1) İleri Perspektif Dönüşümü (Ham — Alias boşluklu) + bool[,] doluluk maskesi
        var rawForward = new FastBitmap(w, hImg);
        rawForward.Fill(0, 0, 0);
        var filledMask = new bool[hImg, w];

        for (int y = 0; y < hImg; y++)
        {
            for (int x = 0; x < w; x++)
            {
                double denom = a20 * x + a21 * y + a22;
                if (Math.Abs(denom) < 1e-8) continue;

                int dstX = (int)Math.Round((a00 * x + a01 * y + a02) / denom);
                int dstY = (int)Math.Round((a10 * x + a11 * y + a12) / denom);

                if (dstX >= 0 && dstX < w && dstY >= 0 && dstY < hImg)
                {
                    _sourceFast.GetPixel(x, y, out byte r, out byte g, out byte b);
                    rawForward.SetPixel(dstX, dstY, r, g, b);
                    filledMask[dstY, dstX] = true;
                }
            }
        }

        // 2) 9 Komşulu (3×3) Alias Giderme (boş pikselleri etrafındaki dolu komşuların ortalamasıyla doldur)
        FastBitmap aliasFixed = GeometryHelper.FillAliasHoles3x3(rawForward, filledMask);

        // 3) Ters Perspektif Haritalama (H⁻¹) + Bilinear İnterpolasyon
        var h3x3 = new double[3, 3]
        {
            { a00, a01, a02 },
            { a10, a11, a12 },
            { a20, a21, a22 }
        };
        double[,]? invH = MatrixHelper.MatrisTersiniAl(h3x3);

        var inverseBilinear = new FastBitmap(w, hImg);
        inverseBilinear.Fill(0, 0, 0);

        if (invH is not null)
        {
            double i00 = invH[0, 0], i01 = invH[0, 1], i02 = invH[0, 2];
            double i10 = invH[1, 0], i11 = invH[1, 1], i12 = invH[1, 2];
            double i20 = invH[2, 0], i21 = invH[2, 1], i22 = invH[2, 2];

            for (int dstY = 0; dstY < hImg; dstY++)
            {
                for (int dstX = 0; dstX < w; dstX++)
                {
                    double denom = i20 * dstX + i21 * dstY + i22;
                    if (Math.Abs(denom) < 1e-8) continue;

                    double srcX = (i00 * dstX + i01 * dstY + i02) / denom;
                    double srcY = (i10 * dstX + i11 * dstY + i12) / denom;

                    if (GeometryHelper.SampleBilinear(_sourceFast, srcX, srcY, out byte r, out byte g, out byte b))
                    {
                        inverseBilinear.SetPixel(dstX, dstY, r, g, b);
                    }
                }
            }
        }

        ImageHelper.SetPictureBoxImage(_pbRawForward, rawForward.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbAlias9Neighbor, aliasFixed.ToBitmap());
        ImageHelper.SetPictureBoxImage(_pbInverseBilinear, inverseBilinear.ToBitmap());

        _lblInfo.Text = "Perspektif dönüşümü tamamlandı! Sekmelerden Ham, 9 Komşu Alias Düzeltmeli ve Ters Bilinear sonuçlarını karşılaştırabilirsiniz.";
    }

    private void SaveActiveResult()
    {
        (Image? img, string name) = _tabResults.SelectedIndex switch
        {
            0 => (_pbAlias9Neighbor.Image, "hafta04_odev01_perspektif_9komsu.png"),
            1 => (_pbRawForward.Image, "hafta04_odev01_perspektif_ham.png"),
            _ => (_pbInverseBilinear.Image, "hafta04_odev01_perspektif_ters_bilinear.png")
        };
        ImageHelper.SaveImageDialog(img, name, this);
    }

    private void DisposeImages()
    {
        _sourceFast = null;
        ImageHelper.SetPictureBoxImage(_pbInput, null);
        ImageHelper.SetPictureBoxImage(_pbRawForward, null);
        ImageHelper.SetPictureBoxImage(_pbAlias9Neighbor, null);
        ImageHelper.SetPictureBoxImage(_pbInverseBilinear, null);
    }
}
