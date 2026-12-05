using System.Text;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Transforms;
using Microsoft.ML.Vision;
using static Microsoft.ML.DataOperationsCatalog;

namespace YMH219_ImageClassifier
{
    // Toplu tahminde tek bir dosyanın sonucu
    public record BatchResult(string FileName, string PredictedLabel, float Confidence, string? Error);

    // Modeli eğiten, kaydeden, yükleyen ve tahmin yapan sınıf
    public class ImageClassifierService
    {
        private static readonly string[] SupportedExtensions = { ".jpg", ".jpeg", ".png" };

        // Model, programın yanındaki Model klasöründe durur
        public static string ModelPath => Path.Combine(AppContext.BaseDirectory, "Model", "model.zip");
        public static string LabelsPath => Path.Combine(AppContext.BaseDirectory, "Model", "labels.txt");
        private static string WorkspacePath => Path.Combine(AppContext.BaseDirectory, "workspace");

        private readonly MLContext mlContext = new MLContext(seed: 1);
        private PredictionEngine<ModelInput, ModelOutput>? engine;
        private string[] labels = Array.Empty<string>();

        public bool IsModelLoaded => engine != null;
        public IReadOnlyList<string> Labels => labels;

        // ================= Eğitim =================

        public double Train(string datasetFolder, Action<string> log)
        {
            List<ImageData> images = LoadImages(datasetFolder, log);
            log($"Toplam {images.Count} görüntü bulundu.");

            IDataView data = mlContext.Data.ShuffleRows(mlContext.Data.LoadFromEnumerable(images));

            var preprocessing = mlContext.Transforms.Conversion
                .MapValueToKey(outputColumnName: "LabelAsKey", inputColumnName: "Label",
                               keyOrdinality: ValueToKeyMappingEstimator.KeyOrdinality.ByValue)
                .Append(mlContext.Transforms.LoadRawImageBytes(
                               outputColumnName: "Image", imageFolder: null, inputColumnName: "ImagePath"));

            IDataView prepared = preprocessing.Fit(data).Transform(data);

            Directory.CreateDirectory(Path.GetDirectoryName(ModelPath)!);

            VBuffer<ReadOnlyMemory<char>> keys = default;
            prepared.Schema["LabelAsKey"].GetKeyValues(ref keys);
            File.WriteAllLines(LabelsPath, keys.DenseValues().Select(k => k.ToString()));

            TrainTestData split = mlContext.Data.TrainTestSplit(prepared, testFraction: 0.2, seed: 1);

            var options = new ImageClassificationTrainer.Options
            {
                FeatureColumnName = "Image",
                LabelColumnName = "LabelAsKey",
                ValidationSet = split.TestSet,
                Arch = ImageClassificationTrainer.Architecture.MobilenetV2,
                Epoch = 50,
                BatchSize = 10,
                WorkspacePath = WorkspacePath,
                ReuseTrainSetBottleneckCachedValues = false,
                ReuseValidationSetBottleneckCachedValues = false,
                MetricsCallback = metrics => log(metrics.ToString())
            };

            var pipeline = mlContext.MulticlassClassification.Trainers.ImageClassification(options)
                .Append(mlContext.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

            log("Eğitim başladı (ilk seferde hazır ağ internetten indirilir)...");
            ITransformer model = pipeline.Fit(split.TrainSet);

            double accuracy = Evaluate(model, split.TestSet);
            log($"Test doğruluğu: %{accuracy * 100:0.0}");

            mlContext.Model.Save(model, split.TrainSet.Schema, ModelPath);
            log("Model kaydedildi: " + ModelPath);

            LoadModel();
            return accuracy;
        }

        // ================= Model yükleme ve tahmin =================

        public void LoadModel()
        {
            if (!File.Exists(ModelPath) || !File.Exists(LabelsPath))
                throw new FileNotFoundException("Model dosyası bulunamadı. Önce modeli eğitin.", ModelPath);

            ITransformer model = mlContext.Model.Load(ModelPath, out _);
            labels = File.ReadAllLines(LabelsPath);

            engine?.Dispose();
            engine = mlContext.Model.CreatePredictionEngine<ModelInput, ModelOutput>(model);
        }

        public (string Label, List<(string Label, float Score)> Scores) Predict(string imagePath)
        {
            if (engine == null)
                throw new InvalidOperationException("Model yüklenmedi. Önce modeli eğitin.");

            var input = new ModelInput { Image = File.ReadAllBytes(imagePath) };
            ModelOutput output = engine.Predict(input);

            var scores = output.Score
                .Select((score, i) => (Label: i < labels.Length ? labels[i] : $"Sınıf {i}", Score: score))
                .OrderByDescending(x => x.Score)
                .ToList();

            return (output.PredictedLabel, scores);
        }

        // Klasördeki tüm görüntüleri tahmin eder; bozuk dosyada durmaz, HATA olarak işaretler
        public List<BatchResult> PredictFolder(string folder, Action<int, int>? progress = null)
        {
            if (!Directory.Exists(folder))
                throw new DirectoryNotFoundException("Klasör bulunamadı:\n" + folder);

            var files = Directory.GetFiles(folder)
                .Where(f => SupportedExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .OrderBy(f => f)
                .ToList();

            if (files.Count == 0)
                throw new InvalidOperationException("Seçilen klasörde .jpg / .png görüntü bulunamadı.");

            var results = new List<BatchResult>();
            for (int i = 0; i < files.Count; i++)
            {
                string name = Path.GetFileName(files[i]);
                try
                {
                    var (label, scores) = Predict(files[i]);
                    results.Add(new BatchResult(name, label, scores[0].Score, null));
                }
                catch (Exception ex)
                {
                    results.Add(new BatchResult(name, "-", 0, ex.Message));
                }
                progress?.Invoke(i + 1, files.Count);
            }

            return results;
        }

        // Sonuçları Excel'de açılabilen CSV dosyasına yazar
        public static void SaveResultsCsv(IEnumerable<BatchResult> results, string path)
        {
            // BOM'lu UTF-8 ve ; ayırıcı: Türkçe Excel'de doğru görünsün
            using var writer = new StreamWriter(path, false, new UTF8Encoding(true));

            writer.WriteLine("Dosya;Tahmin;Guven (%);Hata");
            foreach (var r in results)
                writer.WriteLine($"{r.FileName};{r.PredictedLabel};{r.Confidence * 100:0.0};{r.Error}");
        }

        // ================= Yardımcılar =================

        private static List<ImageData> LoadImages(string folder, Action<string> log)
        {
            if (!Directory.Exists(folder))
                throw new DirectoryNotFoundException("Veri seti klasörü bulunamadı:\n" + folder);

            var list = new List<ImageData>();
            foreach (string dir in Directory.GetDirectories(folder))
            {
                string label = Path.GetFileName(dir);
                var files = Directory.GetFiles(dir)
                    .Where(f => SupportedExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                    .ToList();

                log($"  {label}: {files.Count} görüntü");
                list.AddRange(files.Select(f => new ImageData { ImagePath = f, Label = label }));
            }

            if (list.Select(x => x.Label).Distinct().Count() < 2)
                throw new InvalidOperationException(
                    "En az 2 kategori (alt klasör) ve içlerinde .jpg/.png görüntü gerekli.");

            return list;
        }

        private double Evaluate(ITransformer model, IDataView testSet)
        {
            var rows = mlContext.Data
                .CreateEnumerable<EvaluationRow>(model.Transform(testSet), reuseRowObject: false)
                .ToList();

            if (rows.Count == 0) return 0;
            return rows.Count(r => r.Label == r.PredictedLabel) / (double)rows.Count;
        }
    }
}