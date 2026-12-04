namespace YMH219_ImageClassifier
{
    // Eğitim verisi: bir fotoğrafın yolu ve kategorisi (klasör adı)
    public class ImageData
    {
        public string ImagePath { get; set; } = "";
        public string Label { get; set; } = "";
    }

    // Tahmin için modele verilen girdi: fotoğrafın baytları
    public class ModelInput
    {
        public byte[] Image { get; set; } = Array.Empty<byte>();
    }

    // Modelin çıktısı: tahmin edilen kategori ve her sınıfın olasılığı
    public class ModelOutput
    {
        public string PredictedLabel { get; set; } = "";
        public float[] Score { get; set; } = Array.Empty<float>();
    }

    // Test doğruluğunu hesaplarken kullanılır
    public class EvaluationRow
    {
        public string Label { get; set; } = "";
        public string PredictedLabel { get; set; } = "";
    }
}