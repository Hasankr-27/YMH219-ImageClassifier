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
        private readonly ListBox lstScores;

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

            var lblScores = new Label { Text = "Tüm sınıfların olasılıkları:", AutoSize = true, Location = new Point(15, 395) };
            lstScores = new ListBox { Location = new Point(15, 420), Size = new Size(475, 135), Font = new Font("Consolas", 11) };

            grpPredict.Controls.AddRange(new Control[] { picture, btnSelect, lblResult, lblScores, lstScores });

            Controls.AddRange(new Control[] { grpTrain, grpPredict });

            btnBrowse.Click += (s, e) => BrowseDataset();
            btnTrain.Click += async (s, e) => await TrainAsync();
            btnSelect.Click += (s, e) => SelectAndPredict();

            TryLoadModel();
        }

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

            SetBusy(true);
            txtLog.Clear();

            try
            {
                string folder = txtDataset.Text;
                double accuracy = await Task.Run(() => classifier.Train(folder, Log));   // arayüz donmasın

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

            // 1) Görüntüyü göster (dosya kilitlenmesin diye kopyasını alıyoruz)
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

            // 2) Model var mı?
            if (!classifier.IsModelLoaded)
            {
                lblResult.Text = "Tahmin: -";
                MessageBox.Show("Model bulunamadı. Önce sol taraftan modeli eğitin.", "Model Yok",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 3) Tahmin et
            try
            {
                Cursor = Cursors.WaitCursor;
                var (label, scores) = classifier.Predict(path);

                lblResult.Text = $"Tahmin: {label}  (%{scores[0].Score * 100:0.0})";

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

        private void SetBusy(bool busy)
        {
            btnTrain.Enabled = !busy;
            btnBrowse.Enabled = !busy;
            btnSelect.Enabled = !busy;
            btnTrain.Text = busy ? "⏳ Eğitiliyor..." : "🧠 Modeli Eğit";

            if (busy)
            {
                lblModelStatus.Text = "⏳ EĞİTİM DEVAM EDİYOR...";
                lblModelStatus.BackColor = Color.DarkOrange;
            }
        }

        // Arka plan iş parçacığından da güvenle log yazar
        private void Log(string text)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => Log(text)));
                return;
            }
            txtLog.AppendText(text + Environment.NewLine);
        }
    }
}