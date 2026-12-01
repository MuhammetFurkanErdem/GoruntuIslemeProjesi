using System.Drawing.Drawing2D;
using System.Text;
using GoruntuIslemeProjesi.Ortak;

namespace GoruntuIslemeProjesi.Hafta12;

/// <summary>
/// Hafta 12 — Uygulama 1: XOR Problemini Çözen 2-2-1 Yapay Sinir Ağı (YSA) ve Adım Adım Momentumlu Geri Yayılım.
/// W12 Slayt 39 ve Slayt 43–58'e birebir sadık: Slayt 45 başlangıç ağırlıkları, 6 ondalıklı 1. iterasyon çözüm raporu,
/// MSE Hata Grafiği, 4 XOR tahmin tablosu ve canlı ağırlıklı 2-2-1 görsel ağ diyagramı.
/// </summary>
public sealed class FrmHafta12Odev01 : Form
{
    private static readonly (double G1, double G2, double Target)[] XorDataset =
    [
        (0, 0, 0),
        (0, 1, 1),
        (1, 0, 1),
        (1, 1, 0)
    ];

    // Ağ ağırlıkları (Slayt 44–45 isimlendirmesiyle birebir aynı)
    private double _a11, _a21, _a31;
    private double _a12, _a22, _a32;
    private double _a41, _a51, _a61;

    // Momentum için önceki ağırlık değişimleri ΔA(t-1)
    private double _d11, _d21, _d31;
    private double _d12, _d22, _d32;
    private double _d41, _d51, _d61;

    private int _stepCount;
    private int _trainedEpochs;
    private readonly List<(int Epoch, double Mse)> _errorHistory = [];

    // Canlı test düğüm değerleri (diyagramda göstermek için)
    private double _liveG1, _liveG2, _liveNet1, _liveC4, _liveNet2, _liveC5, _liveNet3, _liveC7;

    // Kontroller
    private readonly NumericUpDown _nudLambda;
    private readonly NumericUpDown _nudAlpha;
    private readonly NumericUpDown _nudTargetErr;
    private readonly NumericUpDown _nudMaxEpochs;
    private readonly CheckBox _chkSlide45Weights;
    private readonly ComboBox _cmbStepSample;

    // Sekme 1: Adım Adım Çözüm Raporu
    private readonly RichTextBox _rtbStepReport;
    private readonly DataGridView _dgvStepWeights;

    // Sekme 2: Eğitim & Hata Grafiği
    private readonly Panel _pnlErrorChart;
    private readonly DataGridView _dgvXorResults;
    private readonly Label _lblTrainSummary;

    // Sekme 3: Görsel Ağ Diyagramı & Canlı Test
    private readonly Panel _pnlNetworkDiagram;
    private readonly ComboBox _cmbTestG1;
    private readonly ComboBox _cmbTestG2;
    private readonly Label _lblLiveResult;
    private readonly Label _lblStatus;

    public FrmHafta12Odev01()
    {
        Text = "Hafta 12 - Uygulama 1: XOR Problemini Çözen Yapay Sinir Ağı (YSA)";
        MinimumSize = new Size(1200, 750);
        ModernTheme.StyleForm(this);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
            Padding = new Padding(14), BackColor = ModernTheme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // 1. Üst Parametre ve Komut Çubuğu
        var topFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        _nudLambda = new NumericUpDown { Minimum = 0.05M, Maximum = 2.0M, Increment = 0.05M, DecimalPlaces = 2, Value = 0.50M, Width = 60, Margin = new Padding(0, 6, 8, 2) };
        _nudAlpha = new NumericUpDown { Minimum = 0.00M, Maximum = 0.99M, Increment = 0.05M, DecimalPlaces = 2, Value = 0.80M, Width = 60, Margin = new Padding(0, 6, 8, 2) };
        _nudTargetErr = new NumericUpDown { Minimum = 0.0001M, Maximum = 0.1M, Increment = 0.0005M, DecimalPlaces = 4, Value = 0.0010M, Width = 76, Margin = new Padding(0, 6, 8, 2) };
        _nudMaxEpochs = new NumericUpDown { Minimum = 100, Maximum = 100000, Increment = 1000, Value = 10000, Width = 78, Margin = new Padding(0, 6, 8, 2) };

        _chkSlide45Weights = new CheckBox
        {
            Text = "Slayt 45 Başlangıç Ağırlıkları", Checked = true, AutoSize = true,
            Font = ModernTheme.FontCaption, ForeColor = ModernTheme.Accent, Margin = new Padding(4, 8, 8, 2)
        };

        _cmbStepSample = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 148, Margin = new Padding(0, 6, 6, 2) };
        _cmbStepSample.Items.AddRange(["(0, 0) → 0 [Slayt]", "(0, 1) → 1", "(1, 0) → 1", "(1, 1) → 0"]);
        _cmbStepSample.SelectedIndex = 0;

        var btnReset = ModernTheme.CreateButton("Ağırlıkları Sıfırla", ModernButtonVariant.Secondary);
        var btnOneStep = ModernTheme.CreateButton("1 Adım İlerlet", ModernButtonVariant.Primary);
        var btnTrainAll = ModernTheme.CreateButton("Ağı Tam Eğit (XOR)", ModernButtonVariant.Accent);

        topFlow.Controls.AddRange(new Control[]
        {
            ModernTheme.CreateFieldLabel("λ (Öğrenme):"), _nudLambda,
            ModernTheme.CreateFieldLabel("α (Momentum):"), _nudAlpha,
            ModernTheme.CreateFieldLabel("Hedef MSE:"), _nudTargetErr,
            ModernTheme.CreateFieldLabel("Maks Epoch:"), _nudMaxEpochs,
            _chkSlide45Weights, btnReset,
            _cmbStepSample, btnOneStep, btnTrainAll
        });

        // 2. 3 Zengin Sekmeli Çalışma Alanı
        var tabs = new TabControl { Dock = DockStyle.Fill, Font = ModernTheme.FontBody, Padding = new Point(14, 6) };

        // --- SEKME 1: 1. İTERASYON ADIM ADIM ÇÖZÜM RAPORU ---
        var tabStep = new TabPage("1. Adım Adım Geri Yayılım Çözüm Raporu (Slayt 46–57)") { BackColor = ModernTheme.Background, Padding = new Padding(12) };
        var stepGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
        stepGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
        stepGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
        stepGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        _rtbStepReport = new RichTextBox
        {
            Dock = DockStyle.Fill, ReadOnly = true, BorderStyle = BorderStyle.None,
            BackColor = ModernTheme.Surface, ForeColor = ModernTheme.TextPrimary,
            Font = new Font("Consolas", 9.5F, FontStyle.Regular)
        };
        var reportCard = new ModernCard { Dock = DockStyle.Fill, Padding = new Padding(12), Margin = new Padding(6), BorderRadius = 10 };
        reportCard.Controls.Add(_rtbStepReport);

        _dgvStepWeights = new DataGridView
        {
            Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
            AllowUserToDeleteRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        ModernTheme.StyleDataGridView(_dgvStepWeights);
        _dgvStepWeights.RowTemplate.Height = 32;
        _dgvStepWeights.ColumnHeadersHeight = 34;
        _dgvStepWeights.Columns.Add("Bag", "Bağlantı");
        _dgvStepWeights.Columns.Add("Eski", "Eski Ağırlık");
        _dgvStepWeights.Columns.Add("Delta", "ΔA(t)");
        _dgvStepWeights.Columns.Add("Yeni", "Yeni Ağırlık");

        var weightTableCard = new ModernCard { Dock = DockStyle.Fill, Padding = new Padding(12), Margin = new Padding(6), BorderRadius = 10 };
        weightTableCard.Controls.Add(_dgvStepWeights);

        stepGrid.Controls.Add(reportCard, 0, 0);
        stepGrid.Controls.Add(weightTableCard, 1, 0);
        tabStep.Controls.Add(stepGrid);

        // --- SEKME 2: AĞI EĞİT & HATA GRAFİĞİ (SLAYT 39) ---
        var tabTrain = new TabPage("2. Eğitim Süreci, Hata Grafiği (MSE) & XOR Tahminleri") { BackColor = ModernTheme.Background, Padding = new Padding(12) };
        var trainGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Color.Transparent };
        trainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
        trainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
        trainGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        trainGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        _lblTrainSummary = new Label
        {
            Text = "'Ağı Tam Eğit (XOR)' butonuna tıklayarak 4 XOR örneği üzerinde eğitimi başlatın ve MSE hata düşüş grafiğini izleyin.",
            AutoSize = true, Dock = DockStyle.Fill, Font = ModernTheme.FontMono,
            ForeColor = ModernTheme.Accent, Padding = new Padding(6, 4, 6, 8)
        };
        trainGrid.Controls.Add(_lblTrainSummary, 0, 0);
        trainGrid.SetColumnSpan(_lblTrainSummary, 2);

        _pnlErrorChart = new DoubleBufferedCanvas { Dock = DockStyle.Fill, BackColor = ModernTheme.CanvasDark };
        _pnlErrorChart.Paint += PnlErrorChart_Paint;
        var chartCard = new ModernCard { Dock = DockStyle.Fill, Padding = new Padding(12), Margin = new Padding(6), BorderRadius = 10 };
        var chartWrap = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
        chartWrap.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        chartWrap.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        chartWrap.Controls.Add(new Label { Text = "Eğitim Hata Grafiği — İterasyonlara Göre MSE Düşüşü (Slayt 39)", AutoSize = true, Font = ModernTheme.FontCaption, ForeColor = ModernTheme.TextPrimary, Padding = new Padding(2, 0, 2, 8) }, 0, 0);
        chartWrap.Controls.Add(_pnlErrorChart, 0, 1);
        chartCard.Controls.Add(chartWrap);

        _dgvXorResults = new DataGridView
        {
            Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
            AllowUserToDeleteRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        ModernTheme.StyleDataGridView(_dgvXorResults);
        _dgvXorResults.RowTemplate.Height = 36;
        _dgvXorResults.ColumnHeadersHeight = 36;
        _dgvXorResults.Columns.Add("G1", "G1");
        _dgvXorResults.Columns.Add("G2", "G2");
        _dgvXorResults.Columns.Add("Beklenen", "Beklenen");
        _dgvXorResults.Columns.Add("Cikti", "Ç7 (Tahmin)");
        _dgvXorResults.Columns.Add("Karar", "Karar");
        _dgvXorResults.Columns.Add("Hata", "|Hata|");

        var xorCard = new ModernCard { Dock = DockStyle.Fill, Padding = new Padding(12), Margin = new Padding(6), BorderRadius = 10 };
        var xorWrap = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
        xorWrap.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        xorWrap.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        xorWrap.Controls.Add(new Label { Text = "4 XOR Doğruluk Tablosu — Güncel Ağ Tahminleri", AutoSize = true, Font = ModernTheme.FontCaption, ForeColor = ModernTheme.TextPrimary, Padding = new Padding(2, 0, 2, 8) }, 0, 0);
        xorWrap.Controls.Add(_dgvXorResults, 0, 1);
        xorCard.Controls.Add(xorWrap);

        trainGrid.Controls.Add(chartCard, 0, 1);
        trainGrid.Controls.Add(xorCard, 1, 1);
        tabTrain.Controls.Add(trainGrid);

        // --- SEKME 3: GÖRSEL AĞ DİYAGRAMI (2-2-1) & CANLI TEST ---
        var tabDiagram = new TabPage("3. Görsel Ağ Diyagramı (2-2-1) & Canlı XOR Testi") { BackColor = ModernTheme.Background, Padding = new Padding(12) };
        var diagRoot = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };
        diagRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        diagRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _pnlNetworkDiagram = new DoubleBufferedCanvas { Dock = DockStyle.Fill, BackColor = ModernTheme.Surface };
        _pnlNetworkDiagram.Paint += PnlNetworkDiagram_Paint;
        var diagCard = new ModernCard { Dock = DockStyle.Fill, Padding = new Padding(12), Margin = new Padding(6), BorderRadius = 10 };
        diagCard.Controls.Add(_pnlNetworkDiagram);

        var testFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, BackColor = Color.Transparent };
        _cmbTestG1 = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 62, Margin = new Padding(0, 6, 10, 2) };
        _cmbTestG1.Items.AddRange(["0", "1"]);
        _cmbTestG1.SelectedIndex = 0;

        _cmbTestG2 = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 62, Margin = new Padding(0, 6, 10, 2) };
        _cmbTestG2.Items.AddRange(["0", "1"]);
        _cmbTestG2.SelectedIndex = 1;

        var btnTestNow = ModernTheme.CreateButton("Canlı Hesapla", ModernButtonVariant.Accent);
        _lblLiveResult = new Label
        {
            Text = "G1=0, G2=1 → Ç7 = -", AutoSize = true,
            Font = new Font("Consolas", 11F, FontStyle.Bold),
            ForeColor = ModernTheme.Accent, Margin = new Padding(14, 8, 6, 2)
        };
        testFlow.Controls.AddRange(new Control[]
        {
            ModernTheme.CreateFieldLabel("Canlı Giriş G1:"), _cmbTestG1,
            ModernTheme.CreateFieldLabel("Canlı Giriş G2:"), _cmbTestG2,
            btnTestNow, _lblLiveResult
        });

        diagRoot.Controls.Add(diagCard, 0, 0);
        diagRoot.Controls.Add(ModernTheme.CreateToolbarCard(testFlow, "Canlı XOR Giriş Test Paneli (Anlık İleri Besleme)"), 0, 1);
        tabDiagram.Controls.Add(diagRoot);

        tabs.TabPages.Add(tabStep);
        tabs.TabPages.Add(tabTrain);
        tabs.TabPages.Add(tabDiagram);

        _lblStatus = ModernTheme.CreateStatusLabel("Slayt 45 başlangıç ağırlıkları yüklendi. '1 Adım İlerlet' ile 1. iterasyonu 6 ondalıkla doğrulayın veya 'Ağı Tam Eğit (XOR)' ile tüm eğitimi çalıştırın.");

        root.Controls.Add(ModernTheme.CreateToolbarCard(topFlow, "Hafta 12 · Uygulama 1 — XOR Yapay Sinir Ağı (2-2-1 Sigmoid + Momentumlu Geri Yayılım)"), 0, 0);
        root.Controls.Add(tabs, 0, 1);
        root.Controls.Add(_lblStatus, 0, 2);
        Controls.Add(root);

        // Olay bağlantıları
        btnReset.Click += (_, _) => ResetWeights();
        _chkSlide45Weights.CheckedChanged += (_, _) => ResetWeights();
        btnOneStep.Click += (_, _) =>
        {
            RunSingleDetailedStep(_cmbStepSample.SelectedIndex);
            tabs.SelectedTab = tabStep;
        };
        btnTrainAll.Click += (_, _) =>
        {
            TrainFullXor();
            tabs.SelectedTab = tabTrain;
        };
        btnTestNow.Click += (_, _) => EvaluateLiveInput();
        _cmbTestG1.SelectedIndexChanged += (_, _) => EvaluateLiveInput();
        _cmbTestG2.SelectedIndexChanged += (_, _) => EvaluateLiveInput();

        // Başlangıç durumu: Slayt 45 ağırlıklarıyla başlat ve 1. adım örneğini hazırla
        ResetWeights();
        RunSingleDetailedStep(0);
    }

    private static double Sigmoid(double x) => 1.0 / (1.0 + Math.Exp(-x));

    private void ResetWeights()
    {
        if (_chkSlide45Weights.Checked)
        {
            // W12 Slayt 45 başlangıç ağırlıkları (birebir)
            _a11 = 0.129952; _a21 = -0.923123; _a31 = 0.341232;
            _a12 = 0.570345; _a22 = -0.328932; _a32 = -0.115223;
            _a41 = 0.164732; _a51 = 0.752621;  _a61 = -0.993423;
        }
        else
        {
            var rng = new Random();
            double Rnd() => rng.NextDouble() * 1.8 - 0.9;
            _a11 = Rnd(); _a21 = Rnd(); _a31 = Rnd();
            _a12 = Rnd(); _a22 = Rnd(); _a32 = Rnd();
            _a41 = Rnd(); _a51 = Rnd(); _a61 = Rnd();
        }

        _d11 = _d21 = _d31 = 0;
        _d12 = _d22 = _d32 = 0;
        _d41 = _d51 = _d61 = 0;
        _stepCount = 0;
        _trainedEpochs = 0;
        _errorHistory.Clear();

        _rtbStepReport.Text = "Ağırlıklar sıfırlandı. Adım adım çözüm raporunu görmek için '1 Adım İlerlet' butonuna basın.";
        _dgvStepWeights.Rows.Clear();
        RefreshXorPredictionsTable();
        EvaluateLiveInput();
        _pnlErrorChart.Invalidate();
        _pnlNetworkDiagram.Invalidate();
    }

    private void RunSingleDetailedStep(int sampleIndex)
    {
        (double g1, double g2, double target) = XorDataset[Math.Clamp(sampleIndex, 0, 3)];
        const double g3 = 1.0;
        const double g6 = 1.0;
        double lambda = (double)_nudLambda.Value;
        double alpha = (double)_nudAlpha.Value;

        // 1. İleri Besleme (Slayt 46–50)
        double net1 = g1 * _a11 + g2 * _a21 + g3 * _a31;
        double net2 = g1 * _a12 + g2 * _a22 + g3 * _a32;
        double c4 = Sigmoid(net1);
        double c5 = Sigmoid(net2);
        double net3 = c4 * _a41 + c5 * _a51 + g6 * _a61;
        double c7 = Sigmoid(net3);
        double em = target - c7;

        // 2. Geriye Yayılım — Çıkış Katmanı (Slayt 51–54)
        double deltaM = c7 * (1.0 - c7) * em;

        double oldA41 = _a41, oldA51 = _a51, oldA61 = _a61;
        double oldA11 = _a11, oldA21 = _a21, oldA31 = _a31;
        double oldA12 = _a12, oldA22 = _a22, oldA32 = _a32;

        double nd41 = lambda * deltaM * c4 + alpha * _d41;
        double nd51 = lambda * deltaM * c5 + alpha * _d51;
        double nd61 = lambda * deltaM * g6 + alpha * _d61;

        // 3. Geriye Yayılım — Ara Katman Deltaları (Slayt 55: eski A4-1 ve A5-1 kullanılır)
        double delta4 = c4 * (1.0 - c4) * (deltaM * oldA41);
        double delta5 = c5 * (1.0 - c5) * (deltaM * oldA51);

        // Slayt 56 düzeltmesi: A1_1, A2_1, A3_1 -> delta4; A1_2, A2_2, A3_2 -> delta5!
        double nd11 = lambda * delta4 * g1 + alpha * _d11;
        double nd21 = lambda * delta4 * g2 + alpha * _d21;
        double nd31 = lambda * delta4 * g3 + alpha * _d31;

        double nd12 = lambda * delta5 * g1 + alpha * _d12;
        double nd22 = lambda * delta5 * g2 + alpha * _d22;
        double nd32 = lambda * delta5 * g3 + alpha * _d32;

        // Ağırlıkları ve momentum belleklerini güncelle
        _d41 = nd41; _d51 = nd51; _d61 = nd61;
        _d11 = nd11; _d21 = nd21; _d31 = nd31;
        _d12 = nd12; _d22 = nd22; _d32 = nd32;

        _a41 += nd41; _a51 += nd51; _a61 += nd61;
        _a11 += nd11; _a21 += nd21; _a31 += nd31;
        _a12 += nd12; _a22 += nd22; _a32 += nd32;
        _stepCount++;

        var sb = new StringBuilder();
        sb.AppendLine($"=== ADIM #{_stepCount} · Örnek: G1={g1:0}, G2={g2:0}, G3(Eşik1)=1, G6(Eşik2)=1 | Beklenen={target:0} ===");
        sb.AppendLine($"Parametreler: λ = {lambda:F2}, α = {alpha:F2}");
        sb.AppendLine();
        sb.AppendLine("1) İLERİ DOĞRU HESAPLAMA (Slayt 46–50)");
        sb.AppendLine($"   NET1 = ({g1:0}*{oldA11:F6}) + ({g2:0}*{oldA21:F6}) + (1*{oldA31:F6}) = {net1:F6}");
        sb.AppendLine($"   NET2 = ({g1:0}*{oldA12:F6}) + ({g2:0}*{oldA22:F6}) + (1*{oldA32:F6}) = {net2:F6}");
        sb.AppendLine($"   Ç4   = F(NET1) = 1 / (1 + e^(-NET1)) = {c4:F6}");
        sb.AppendLine($"   Ç5   = F(NET2) = 1 / (1 + e^(-NET2)) = {c5:F6}");
        sb.AppendLine($"   NET3 = ({c4:F6}*{oldA41:F6}) + ({c5:F6}*{oldA51:F6}) + (1*{oldA61:F6}) = {net3:F6}");
        sb.AppendLine($"   Ç7   = F(NET3) = 1 / (1 + e^(-NET3)) = {c7:F6}");
        sb.AppendLine($"   Em   = Beklenen - Ç7 = {target:0} - {c7:F6} = {em:F6}");
        sb.AppendLine();
        sb.AppendLine("2) GERİYE DOĞRU HESAPLAMA — ARA → ÇIKIŞ KATMANI (Slayt 51–54)");
        sb.AppendLine($"   δm    = Ç7 * (1 - Ç7) * Em = {deltaM:F6}");
        sb.AppendLine($"   ΔA4-1 = {nd41:F6}   →  Yeni A4-1 = {oldA41:F6} + ({nd41:F6}) = {_a41:F6}");
        sb.AppendLine($"   ΔA5-1 = {nd51:F6}   →  Yeni A5-1 = {oldA51:F6} + ({nd51:F6}) = {_a51:F6}");
        sb.AppendLine($"   ΔA6-1 = {nd61:F6}   →  Yeni A6-1 = {oldA61:F6} + ({nd61:F6}) = {_a61:F6}");
        sb.AppendLine();
        sb.AppendLine("3) GERİYE DOĞRU HESAPLAMA — GİRDİ → ARA KATMAN (Slayt 55–57)");
        sb.AppendLine($"   δ4^a  = Ç4 * (1 - Ç4) * δm * A4-1(eski) = {delta4:F6}");
        sb.AppendLine($"   δ5^a  = Ç5 * (1 - Ç5) * δm * A5-1(eski) = {delta5:F6}");
        sb.AppendLine($"   ΔA1-1 (δ4) = {nd11:F6}  →  Yeni A1-1 = {_a11:F6}");
        sb.AppendLine($"   ΔA2-1 (δ4) = {nd21:F6}  →  Yeni A2-1 = {_a21:F6}");
        sb.AppendLine($"   ΔA3-1 (δ4) = {nd31:F6}  →  Yeni A3-1 = {_a31:F6}");
        sb.AppendLine($"   ΔA1-2 (δ5) = {nd12:F6}  →  Yeni A1-2 = {_a12:F6}");
        sb.AppendLine($"   ΔA2-2 (δ5) = {nd22:F6}  →  Yeni A2-2 = {_a22:F6}");
        sb.AppendLine($"   ΔA3-2 (δ5) = {nd32:F6}  →  Yeni A3-2 = {_a32:F6}");

        _rtbStepReport.Text = sb.ToString();

        _dgvStepWeights.Rows.Clear();
        _dgvStepWeights.Rows.Add("A4-1 (Ç4→Ç7)", $"{oldA41:F6}", $"{nd41:F6}", $"{_a41:F6}");
        _dgvStepWeights.Rows.Add("A5-1 (Ç5→Ç7)", $"{oldA51:F6}", $"{nd51:F6}", $"{_a51:F6}");
        _dgvStepWeights.Rows.Add("A6-1 (Eşik2→Ç7)", $"{oldA61:F6}", $"{nd61:F6}", $"{_a61:F6}");
        _dgvStepWeights.Rows.Add("A1-1 (G1→NET1)", $"{oldA11:F6}", $"{nd11:F6}", $"{_a11:F6}");
        _dgvStepWeights.Rows.Add("A2-1 (G2→NET1)", $"{oldA21:F6}", $"{nd21:F6}", $"{_a21:F6}");
        _dgvStepWeights.Rows.Add("A3-1 (Eşik1→NET1)", $"{oldA31:F6}", $"{nd31:F6}", $"{_a31:F6}");
        _dgvStepWeights.Rows.Add("A1-2 (G1→NET2)", $"{oldA12:F6}", $"{nd12:F6}", $"{_a12:F6}");
        _dgvStepWeights.Rows.Add("A2-2 (G2→NET2)", $"{oldA22:F6}", $"{nd22:F6}", $"{_a22:F6}");
        _dgvStepWeights.Rows.Add("A3-2 (Eşik1→NET2)", $"{oldA32:F6}", $"{nd32:F6}", $"{_a32:F6}");

        RefreshXorPredictionsTable();
        EvaluateLiveInput();
        _lblStatus.Text = $"Adım #{_stepCount} tamamlandı: Ç7 = {c7:F6}, Hata Em = {em:F6}, δm = {deltaM:F6}, δ4 = {delta4:F6}, δ5 = {delta5:F6}.";
    }

    private void TrainFullXor()
    {
        // Temiz eğitim için ağırlıkları sıfırdan başlat
        ResetWeights();

        double lambda = (double)_nudLambda.Value;
        double alpha = (double)_nudAlpha.Value;
        double targetMse = (double)_nudTargetErr.Value;
        int maxEpochs = (int)_nudMaxEpochs.Value;

        _errorHistory.Clear();
        int sampleStride = Math.Max(1, maxEpochs / 400);
        double finalMse = 1.0;

        for (int epoch = 1; epoch <= maxEpochs; epoch++)
        {
            double sumSqErr = 0.0;

            for (int s = 0; s < XorDataset.Length; s++)
            {
                (double g1, double g2, double target) = XorDataset[s];
                double net1 = g1 * _a11 + g2 * _a21 + _a31;
                double net2 = g1 * _a12 + g2 * _a22 + _a32;
                double c4 = Sigmoid(net1);
                double c5 = Sigmoid(net2);
                double net3 = c4 * _a41 + c5 * _a51 + _a61;
                double c7 = Sigmoid(net3);

                double em = target - c7;
                sumSqErr += em * em;

                double deltaM = c7 * (1.0 - c7) * em;
                double oldA41 = _a41, oldA51 = _a51;

                _d41 = lambda * deltaM * c4 + alpha * _d41;
                _d51 = lambda * deltaM * c5 + alpha * _d51;
                _d61 = lambda * deltaM + alpha * _d61;

                double delta4 = c4 * (1.0 - c4) * (deltaM * oldA41);
                double delta5 = c5 * (1.0 - c5) * (deltaM * oldA51);

                _d11 = lambda * delta4 * g1 + alpha * _d11;
                _d21 = lambda * delta4 * g2 + alpha * _d21;
                _d31 = lambda * delta4 + alpha * _d31;

                _d12 = lambda * delta5 * g1 + alpha * _d12;
                _d22 = lambda * delta5 * g2 + alpha * _d22;
                _d32 = lambda * delta5 + alpha * _d32;

                _a41 += _d41; _a51 += _d51; _a61 += _d61;
                _a11 += _d11; _a21 += _d21; _a31 += _d31;
                _a12 += _d12; _a22 += _d22; _a32 += _d32;
            }

            finalMse = sumSqErr / XorDataset.Length;
            if (epoch == 1 || epoch % sampleStride == 0 || finalMse <= targetMse || epoch == maxEpochs)
            {
                _errorHistory.Add((epoch, finalMse));
            }

            _trainedEpochs = epoch;
            if (finalMse <= targetMse) break;
        }

        RefreshXorPredictionsTable();
        EvaluateLiveInput();
        _pnlErrorChart.Invalidate();
        _pnlNetworkDiagram.Invalidate();

        bool converged = finalMse <= targetMse;
        _lblTrainSummary.Text = converged
            ? $"Eğitim BAŞARILI: {_trainedEpochs:N0} epoch'ta hedef MSE ({targetMse:F4}) altına inildi · Son MSE = {finalMse:F6} (λ={lambda:F2}, α={alpha:F2})."
            : $"Maksimum epoch ({maxEpochs:N0}) tamamlandı · Son MSE = {finalMse:F6} (İpucu: Ağırlıkları rastgele yenileyip tekrar eğitebilirsiniz).";
        _lblStatus.Text = _lblTrainSummary.Text;
    }

    private void RefreshXorPredictionsTable()
    {
        _dgvXorResults.Rows.Clear();
        foreach (var (g1, g2, target) in XorDataset)
        {
            double c4 = Sigmoid(g1 * _a11 + g2 * _a21 + _a31);
            double c5 = Sigmoid(g1 * _a12 + g2 * _a22 + _a32);
            double c7 = Sigmoid(c4 * _a41 + c5 * _a51 + _a61);
            int decision = c7 >= 0.5 ? 1 : 0;
            double absErr = Math.Abs(target - c7);
            string badge = decision == (int)target ? $"{decision} ✓" : $"{decision} ✗";
            _dgvXorResults.Rows.Add((int)g1, (int)g2, (int)target, $"{c7:F6}", badge, $"{absErr:F6}");
        }
    }

    private void EvaluateLiveInput()
    {
        _liveG1 = _cmbTestG1.SelectedIndex;
        _liveG2 = _cmbTestG2.SelectedIndex;
        _liveNet1 = _liveG1 * _a11 + _liveG2 * _a21 + _a31;
        _liveNet2 = _liveG1 * _a12 + _liveG2 * _a22 + _a32;
        _liveC4 = Sigmoid(_liveNet1);
        _liveC5 = Sigmoid(_liveNet2);
        _liveNet3 = _liveC4 * _a41 + _liveC5 * _a51 + _a61;
        _liveC7 = Sigmoid(_liveNet3);

        int decision = _liveC7 >= 0.5 ? 1 : 0;
        int expected = ((int)_liveG1) ^ ((int)_liveG2);
        string status = decision == expected ? "DOĞRU ✓" : "HENÜZ EĞİTİLMEDİ";
        _lblLiveResult.Text = $"({(int)_liveG1} XOR {(int)_liveG2})  →  Ç7 = {_liveC7:F6}  →  Karar: {decision}  [{status}]";
        _lblLiveResult.ForeColor = decision == expected ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);
        _pnlNetworkDiagram.Invalidate();
    }

    /// <summary>
    /// W12 Slayt 39: Eğitim süresince iterasyonlara göre MSE hata düşüş grafiğini özel Paint ile çizer.
    /// </summary>
    private void PnlErrorChart_Paint(object? sender, PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(ModernTheme.CanvasDark);

        int padL = 62, padR = 22, padT = 22, padB = 38;
        int plotW = _pnlErrorChart.Width - padL - padR;
        int plotH = _pnlErrorChart.Height - padT - padB;
        if (plotW < 60 || plotH < 60) return;

        using var gridPen = new Pen(Color.FromArgb(40, 255, 255, 255), 1F);
        using var axisPen = new Pen(Color.FromArgb(148, 163, 184), 1.5F);
        using var labelFont = new Font("Consolas", 8F);
        using var textBrush = new SolidBrush(Color.FromArgb(226, 232, 240));

        // Izgara ve eksenler
        for (int i = 0; i <= 4; i++)
        {
            float y = padT + plotH * (i / 4F);
            g.DrawLine(gridPen, padL, y, padL + plotW, y);
        }
        g.DrawLine(axisPen, padL, padT, padL, padT + plotH);
        g.DrawLine(axisPen, padL, padT + plotH, padL + plotW, padT + plotH);

        if (_errorHistory.Count < 2)
        {
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("Grafiği görmek için 'Ağı Tam Eğit (XOR)' butonuna basın.", ModernTheme.FontBody, textBrush, new RectangleF(padL, padT, plotW, plotH), sf);
            return;
        }

        double maxMse = Math.Max(0.05, _errorHistory.Max(p => p.Mse));
        int maxEp = Math.Max(1, _errorHistory[^1].Epoch);

        // Y ekseni MSE etiketleri
        for (int i = 0; i <= 4; i++)
        {
            double val = maxMse * (1.0 - i / 4.0);
            float y = padT + plotH * (i / 4F);
            g.DrawString($"{val:F3}", labelFont, textBrush, 6, y - 6);
        }

        // X ekseni Epoch etiketleri
        for (int i = 0; i <= 4; i++)
        {
            int ep = (int)Math.Round(maxEp * (i / 4.0));
            float x = padL + plotW * (i / 4F);
            g.DrawString(ep.ToString(), labelFont, textBrush, x - 14, padT + plotH + 8);
        }

        // Hedef MSE çizgisi
        double targetMse = (double)_nudTargetErr.Value;
        float ty = padT + plotH - (float)(Math.Min(targetMse, maxMse) / maxMse * plotH);
        using var targetPen = new Pen(Color.FromArgb(180, 34, 197, 94), 1.4F) { DashStyle = DashStyle.Dash };
        g.DrawLine(targetPen, padL, ty, padL + plotW, ty);

        // Hata eğrisi
        var pts = new PointF[_errorHistory.Count];
        for (int i = 0; i < _errorHistory.Count; i++)
        {
            float px = padL + (float)(_errorHistory[i].Epoch / (double)maxEp * plotW);
            float py = padT + plotH - (float)(Math.Clamp(_errorHistory[i].Mse / maxMse, 0, 1) * plotH);
            pts[i] = new PointF(px, py);
        }

        using var curvePen = new Pen(Color.FromArgb(56, 189, 248), 2.4F);
        g.DrawLines(curvePen, pts);

        g.DrawString($"Başlangıç MSE: {_errorHistory[0].Mse:F5}  →  Son MSE: {_errorHistory[^1].Mse:F6} ({maxEp:N0} Epoch)", labelFont, Brushes.LightGreen, padL + 10, padT + 4);
    }

    /// <summary>
    /// W12 Slayt 44 & 58: 2-2-1 Yapay Sinir Ağı şemasını ve tüm güncel ağırlık değerlerini canlı çizer.
    /// </summary>
    private void PnlNetworkDiagram_Paint(object? sender, PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(ModernTheme.Surface);

        int w = _pnlNetworkDiagram.Width;
        int h = _pnlNetworkDiagram.Height;
        if (w < 300 || h < 200) return;

        // Düğüm merkez koordinatları (Slayt 44 düzenine uygun)
        var pG1 = new PointF(w * 0.16F, h * 0.22F);
        var pG2 = new PointF(w * 0.16F, h * 0.56F);
        var pB1 = new PointF(w * 0.25F, h * 0.82F);

        var pH1 = new PointF(w * 0.52F, h * 0.25F);
        var pH2 = new PointF(w * 0.52F, h * 0.60F);
        var pB2 = new PointF(w * 0.60F, h * 0.85F);

        var pOut = new PointF(w * 0.84F, h * 0.44F);

        using var penBlue = new Pen(Color.FromArgb(37, 99, 235), 2.4F) { CustomEndCap = new AdjustableArrowCap(5, 6) };
        using var penRed = new Pen(Color.FromArgb(220, 38, 38), 2.4F) { CustomEndCap = new AdjustableArrowCap(5, 6) };
        using var penGreen = new Pen(Color.FromArgb(22, 163, 74), 2.4F) { CustomEndCap = new AdjustableArrowCap(5, 6) };
        using var wFont = new Font("Consolas", 8.5F, FontStyle.Bold);

        void DrawEdge(PointF from, PointF to, Pen pen, string name, double weight, float tPos, float yOff)
        {
            // Çizgiyi düğüm sınırında bitir
            float dx = to.X - from.X, dy = to.Y - from.Y;
            float len = Math.Max(1F, (float)Math.Sqrt(dx * dx + dy * dy));
            var start = new PointF(from.X + dx / len * 28F, from.Y + dy / len * 24F);
            var end = new PointF(to.X - dx / len * 36F, to.Y - dy / len * 24F);
            g.DrawLine(pen, start, end);

            float lx = start.X + (end.X - start.X) * tPos;
            float ly = start.Y + (end.Y - start.Y) * tPos + yOff;
            string txt = $"{name}={weight:F4}";
            SizeF sz = g.MeasureString(txt, wFont);
            var pill = new RectangleF(lx - sz.Width / 2F - 3, ly - sz.Height / 2F - 1, sz.Width + 6, sz.Height + 2);
            g.FillRectangle(new SolidBrush(Color.FromArgb(245, 255, 255, 255)), pill);
            g.DrawRectangle(new Pen(ModernTheme.Border, 1F), pill.X, pill.Y, pill.Width, pill.Height);
            g.DrawString(txt, wFont, new SolidBrush(pen.Color), pill.X + 3, pill.Y + 1);
        }

        // Bağlantılar + Güncel Ağırlıklar
        DrawEdge(pG1, pH1, penBlue, "A1-1", _a11, 0.45F, -14F);
        DrawEdge(pG1, pH2, penBlue, "A1-2", _a12, 0.28F, -8F);
        DrawEdge(pG2, pH1, penRed, "A2-1", _a21, 0.28F, -12F);
        DrawEdge(pG2, pH2, penRed, "A2-2", _a22, 0.46F, 14F);
        DrawEdge(pB1, pH1, penGreen, "A3-1", _a31, 0.62F, 12F);
        DrawEdge(pB1, pH2, penGreen, "A3-2", _a32, 0.56F, 16F);

        DrawEdge(pH1, pOut, penBlue, "A4-1", _a41, 0.50F, -15F);
        DrawEdge(pH2, pOut, penRed, "A5-1", _a51, 0.46F, -12F);
        DrawEdge(pB2, pOut, penGreen, "A6-1", _a61, 0.52F, 14F);

        // Düğümleri çiz
        void DrawCircleNode(PointF c, string topText, string bottomText, Color fill, Color border)
        {
            var r = new RectangleF(c.X - 34, c.Y - 24, 68, 48);
            g.FillEllipse(new SolidBrush(fill), r);
            g.DrawEllipse(new Pen(border, 2F), r);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(topText, ModernTheme.FontCaption, new SolidBrush(ModernTheme.TextPrimary), new RectangleF(r.X, r.Y + 5, r.Width, 18), sf);
            g.DrawString(bottomText, wFont, new SolidBrush(border), new RectangleF(r.X, r.Y + 23, r.Width, 18), sf);
        }

        void DrawBiasBox(PointF c, string title)
        {
            var r = new RectangleF(c.X - 34, c.Y - 18, 68, 36);
            g.FillRectangle(new SolidBrush(Color.FromArgb(240, 253, 244)), r);
            g.DrawRectangle(new Pen(Color.FromArgb(22, 163, 74), 2F), r.X, r.Y, r.Width, r.Height);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString($"{title}\n= 1", new Font("Segoe UI", 8F, FontStyle.Bold), new SolidBrush(Color.FromArgb(21, 128, 61)), r, sf);
        }

        DrawCircleNode(pG1, "G1 (Ç1)", $"{_liveG1:0}", Color.FromArgb(239, 246, 255), Color.FromArgb(37, 99, 235));
        DrawCircleNode(pG2, "G2 (Ç2)", $"{_liveG2:0}", Color.FromArgb(254, 242, 242), Color.FromArgb(220, 38, 38));
        DrawBiasBox(pB1, "Eşik 1 (G3)");

        DrawCircleNode(pH1, "NET1 / Ç4", $"{_liveC4:F3}", Color.FromArgb(248, 250, 252), ModernTheme.TextPrimary);
        DrawCircleNode(pH2, "NET2 / Ç5", $"{_liveC5:F3}", Color.FromArgb(248, 250, 252), ModernTheme.TextPrimary);
        DrawBiasBox(pB2, "Eşik 2 (G6)");

        Color outBorder = _liveC7 >= 0.5 ? Color.FromArgb(22, 163, 74) : Color.FromArgb(37, 99, 235);
        DrawCircleNode(pOut, "NET3 / Ç7", $"{_liveC7:F4}", ModernTheme.AccentSoft, outBorder);

        // Katman başlıkları
        using var hdrBrush = new SolidBrush(ModernTheme.TextSecondary);
        g.DrawString("GİRİŞ KATMANI", ModernTheme.FontCaption, hdrBrush, w * 0.10F, 10);
        g.DrawString("ARA (GİZLİ) KATMAN (Sigmoid)", ModernTheme.FontCaption, hdrBrush, w * 0.43F, 10);
        g.DrawString("ÇIKIŞ KATMANI", ModernTheme.FontCaption, hdrBrush, w * 0.78F, 10);
    }

    private sealed class DoubleBufferedCanvas : Panel
    {
        public DoubleBufferedCanvas()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }
}
