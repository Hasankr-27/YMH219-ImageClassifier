namespace YMH219_ImageClassifier
{
    public partial class Form1 : Form
    {
        private readonly ImageClassifierService classifier = new ImageClassifierService();

        private readonly TextBox txtDataset;
        private readonly Button btnBrowse;
        private readonly Button btnTrain;
        private readonly Label lblModelStatus;
        private readonly TextBox txtLog;
        private readonly PictureBox picture;
        private readonly Button btnSelect;
        private readonly Label lblResult;
        private readonly Label lblScores;
        private readonly ListBox lstScores;
        private readonly Button btnBatch;

        public Form1()
        {
            InitializeComponent();

            Text = "Görüntü Sınıflandırma (ML.NET)";
            ClientSize = new Size(900, 600);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Font = new Font("Segoe UI", 10);

            // ----- Sol: Eğitim -----
            var grpTrain = new GroupBox { Text = "1. Model Eğitimi", Location = new Point(20, 15), Size = new Size(340, 570) };

            var lblDataset = new Label { Text = "Veri seti klasörü:", AutoSize = true, Location = new Point(15, 30) };
            txtDataset = new TextBox { Location = new Point(15, 55), Width = 230, ReadOnly = true };
            btnBrowse = new Button { Text = "Gözat", Location = new Point(250, 53), Size = new Size(75, 28) };
            btnTrain = new Button { Text = "🧠 Modeli Eğit", Location = new Point(15, 92), Size = new Size(310, 40) };

            lblModelStatus = new Label
            {
                AutoSize = false,
                Location = new Point(15, 140),
                Size = new Size(310, 40),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };

            txtLog = new TextBox
            {
                Location = new Point(15, 190),
                Size = new Size(310, 365),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Consolas", 8)
            };

            grpTrain.Controls.AddRange(new Control[] { lblDataset, txtDataset, btnBrowse, btnTrain, lblModelStatus, txtLog });

            // ----- Sağ: Tahmin -----
            var grpPredict = new GroupBox { Text = "2. Tahmin", Location = new Point(375, 15), Size = new Size(505, 570) };

            picture = new PictureBox
            {
                Location = new Point(15, 30),
                Size = new Size(475, 300),
                SizeMode = PictureBoxSizeMode.Zoom,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.WhiteSmoke
            };

            btnSelect = new Button { Text = "🖼 Görüntü Seç", Location = new Point(15, 342), Size = new Size(200, 40) };

            lblResult = new Label
            {
                Text = "Tahmin: -",
                AutoSize = false,
                Location = new Point(225, 342),
                Size = new Size(265, 40),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 13, FontStyle.Bold)
            };

            lblScores = new Label { Text = "Tüm sınıfların olasılıkları:", AutoSize = true, Location = new Point(15, 392) };
            lstScores = new ListBox { Location = new Point(15, 415), Size = new Size(475, 100), Font = new Font("Consolas", 10) };

            btnBatch = new Button { Text = "📁 Klasörü Toplu Tahmin Et (CSV'ye kaydet)", Location = new Point(15, 522), Size = new Size(475, 38) };

            grpPredict.Controls.AddRange(new Control[] { picture, btnSelect, lblResult, lblScores, lstScores, btnBatch });

            Controls.AddRange(new Control[] { grpTrain, grpPredict });

            btnBrowse.Click += (s, e) => BrowseDataset();
            btnTrain.Click += async (s, e) => await TrainAsync();
            btnSelect.Click += (s, e) => SelectAndPredict();
            btnBatch.Click += async (s, e) => await BatchPredictAsync();

            TryLoadModel();
        }

        // ================= Model =================

        private void TryLoadModel()
        {
            try
            {
                classifier.LoadModel();
                Log("Kayıtlı model yüklendi.");
            }
            catch (FileNotFoundException)
            {
                Log("Kayıtlı model yok. Veri setini seçip modeli eğitin.");
            }
            catch (Exception ex)
            {
                Log("Model yüklenemedi: " + ex.Message);
            }
            UpdateModelStatus();
        }

        private void BrowseDataset()
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = "Kategori klasörlerini içeren veri seti klasörünü seçin"
            };

            if (dialog.ShowDialog() == DialogResult.OK)
                txtDataset.Text = dialog.SelectedPath;
        }

        private async Task TrainAsync()
        {
            if (string.IsNullOrWhiteSpace(txtDataset.Text))
            {
                MessageBox.Show("Önce veri seti klasörünü seçin.", "Uyarı",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SetBusy(true, "⏳ EĞİTİM DEVAM EDİYOR...");
            txtLog.Clear();

            try
            {
                string folder = txtDataset.Text;
                double accuracy = await Task.Run(() => classifier.Train(folder, Log));

                MessageBox.Show($"Eğitim tamamlandı.\nTest doğruluğu: %{accuracy * 100:0.0}",
                                "Eğitim Bitti", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Log("HATA: " + ex.Message);
                MessageBox.Show("Eğitim başarısız oldu:\n" + ex.Message, "Hata",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
                UpdateModelStatus();
            }
        }

        // ================= Tek görüntü tahmini =================

        private void SelectAndPredict()
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Görüntü Seç",
                Filter = "Resim dosyaları (*.jpg, *.png)|*.jpg;*.jpeg;*.png|Tüm dosyalar|*.*"
            };

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            string path = dialog.FileName;

            try
            {
                using var stream = File.OpenRead(path);
                using var image = Image.FromStream(stream);
                var old = picture.Image;
                picture.Image = new Bitmap(image);
                old?.Dispose();
            }
            catch (Exception ex) when (ex is ArgumentException || ex is OutOfMemoryException || ex is IOException)
            {
                MessageBox.Show("Seçilen dosya geçerli bir görüntü değil ya da okunamıyor.\nDesteklenen biçimler: .jpg, .png",
                                "Geçersiz Dosya", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!classifier.IsModelLoaded)
            {
                lblResult.Text = "Tahmin: -";
                MessageBox.Show("Model bulunamadı. Önce sol taraftan modeli eğitin.", "Model Yok",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                Cursor = Cursors.WaitCursor;
                var (label, scores) = classifier.Predict(path);

                // Güven düşükse modelin emin olmadığını belirt
                lblResult.Text = scores[0].Score < 0.6f
                    ? $"Emin değil (en yakın: {label} %{scores[0].Score * 100:0})"
                    : $"Tahmin: {label}  (%{scores[0].Score * 100:0.0})";
                lblScores.Text = "Tüm sınıfların olasılıkları:";

                lstScores.Items.Clear();
                foreach (var (name, score) in scores)
                    lstScores.Items.Add($"{name,-15} %{score * 100,5:0.0}");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Tahmin yapılamadı:\n" + ex.Message, "Hata",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        // ================= Toplu tahmin =================

        private async Task BatchPredictAsync()
        {
            if (!classifier.IsModelLoaded)
            {
                MessageBox.Show("Model bulunamadı. Önce modeli eğitin.", "Model Yok",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var folderDialog = new FolderBrowserDialog
            {
                Description = "Tahmin edilecek görüntülerin olduğu klasörü seçin"
            };
            if (folderDialog.ShowDialog() != DialogResult.OK)
                return;

            string folder = folderDialog.SelectedPath;
            List<BatchResult> results;

            SetBusy(true, "⏳ TOPLU TAHMİN YAPILIYOR...");
            try
            {
                results = await Task.Run(() => classifier.PredictFolder(folder,
                    (done, total) => RunOnUi(() => lblResult.Text = $"İşleniyor {done}/{total}")));
            }
            catch (Exception ex) when (ex is DirectoryNotFoundException || ex is InvalidOperationException)
            {
                MessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                lblResult.Text = "Tahmin: -";
                return;
            }
            finally
            {
                SetBusy(false);
                UpdateModelStatus();
            }

            // Sonuçları listele
            int errorCount = results.Count(r => r.Error != null);
            lblResult.Text = "Toplu tahmin bitti";
            lblScores.Text = $"Toplu tahmin sonuçları ({results.Count} görüntü, {errorCount} hata):";

            lstScores.Items.Clear();
            foreach (var r in results)
            {
                lstScores.Items.Add(r.Error == null
                    ? $"{Shorten(r.FileName, 24),-24} {r.PredictedLabel,-10} %{r.Confidence * 100,5:0.0}"
                    : $"{Shorten(r.FileName, 24),-24} HATA");
            }

            // CSV'ye kaydetmek ister mi?
            var answer = MessageBox.Show("Sonuçlar CSV dosyasına kaydedilsin mi?", "Kaydet",
                                         MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes)
                return;

            using var saveDialog = new SaveFileDialog
            {
                Title = "Sonuçları Kaydet",
                Filter = "CSV dosyası (*.csv)|*.csv",
                FileName = $"tahmin_sonuclari_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
            };
            if (saveDialog.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                ImageClassifierService.SaveResultsCsv(results, saveDialog.FileName);
                MessageBox.Show("Sonuçlar kaydedildi:\n" + saveDialog.FileName, "Başarılı",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show("Dosya kaydedilemedi:\n" + ex.Message, "Hata",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ================= Yardımcılar =================

        private static string Shorten(string text, int max)
        {
            return text.Length <= max ? text : text.Substring(0, max - 3) + "...";
        }

        private void UpdateModelStatus()
        {
            if (classifier.IsModelLoaded)
            {
                lblModelStatus.Text = $"● MODEL HAZIR ({classifier.Labels.Count} sınıf: {string.Join(", ", classifier.Labels)})";
                lblModelStatus.BackColor = Color.SeaGreen;
            }
            else
            {
                lblModelStatus.Text = "■ MODEL YOK – önce eğitin";
                lblModelStatus.BackColor = Color.Firebrick;
            }
        }

        private void SetBusy(bool busy, string busyText = "")
        {
            btnTrain.Enabled = !busy;
            btnBrowse.Enabled = !busy;
            btnSelect.Enabled = !busy;
            btnBatch.Enabled = !busy;

            if (busy)
            {
                lblModelStatus.Text = busyText;
                lblModelStatus.BackColor = Color.DarkOrange;
            }
        }

        private void Log(string text)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => Log(text)));
                return;
            }
            txtLog.AppendText(text + Environment.NewLine);
        }

        private void RunOnUi(Action action)
        {
            if (InvokeRequired)
                BeginInvoke(action);
            else
                action();
        }
    }
}