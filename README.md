\# Görüntü Sınıflandırma – C# Windows Forms (ML.NET)



YMH 219 Nesne Tabanlı Programlama dersi ek uygulama ödevi kapsamında geliştirilmiş, ML.NET ile eğitilmiş bir görüntü sınıflandırma uygulamasıdır. Kullanıcı bir görüntü seçtiğinde uygulama, görüntünün \*\*bardak\*\*, \*\*kalem\*\* veya \*\*telefon\*\* kategorilerinden hangisine ait olduğunu tahmin eder ve tüm sınıfların olasılıklarını gösterir.



\*\*Öğrenci:\*\* Hasan Kara – 250541015



\## Ekran Görüntüleri



| Model eğitimi | Tahmin |

|---|---|

| !\[Model eğitimi](screenshots/egitim.png) | !\[Tahmin](screenshots/tahmin.png) |



\## Kullanılan Teknolojiler ve NuGet Paketleri



\- C#, .NET 8, Windows Forms

\- `Microsoft.ML` – makine öğrenmesi altyapısı

\- `Microsoft.ML.Vision` – `ImageClassificationTrainer` ile görüntü sınıflandırma (transfer learning)

\- `Microsoft.ML.ImageAnalytics` – görüntülerin modele bayt olarak yüklenmesi

\- `SciSharp.TensorFlow.Redist` (2.10.x) – TensorFlow çalışma zamanı (CPU)



\## Veri Seti ve Eğitim Ortamı



| Bilgi | Değer |

|---|---|

| Veri seti | Öğrenci tarafından telefonla çekilmiş fotoğraflar (HEIC → JPG dönüştürüldü) |

| Kategoriler | 3: `bardak` (43), `kalem` (40), `telefon` (57) |

| Toplam görüntü | 140 |

| Eğitim / test ayrımı | %80 eğitim, %20 test |

| Model mimarisi | MobileNetV2 (önceden eğitilmiş ağ üzerine transfer learning) |

| Eğitim ortamı | Yerel CPU (GPU kullanılmadı) |

| Epoch | En fazla 50 (doğruluk iyileşmeyince erken durdurma) |

| Test doğruluğu | %100 (eğitimde kullanılmayan test görüntüleri üzerinde) |



Model başlangıçta Visual Studio \*\*Model Builder\*\* ile eğitilmeye çalışılmış, ancak Model Builder eğitim sırasında bir bileşen hatası verdiği için model \*\*ML.NET API'si ile kodla\*\* eğitilmiştir. Eğitim uygulama içinden yapılabilir.



Eğitilmiş model `Model/model.zip`, kategori isimleri `Model/labels.txt` dosyasında bulunur ve depoya eklenmiştir. Bu sayede veri seti olmadan da uygulama doğrudan tahmin yapabilir. Veri seti boyutu nedeniyle depoya eklenmemiştir.



\## Kurulum ve Çalıştırma



1\. Depoyu klonlayın:

&#x20;  ```

&#x20;  git clone https://github.com/Hasankr-27/YMH219-ImageClassifier.git

&#x20;  ```

2\. `.sln` / `.slnx` dosyasını Visual Studio 2022 veya üzeriyle açın. NuGet paketleri otomatik olarak indirilir (TensorFlow paketi büyük olduğu için ilk indirme zaman alabilir).

3\. `F5` ile çalıştırın. Hazır model otomatik yüklenir ve gösterge \*\*MODEL HAZIR\*\* olur.



\## Kullanım



\*\*Tahmin\*\*

1\. \*\*🖼 Görüntü Seç\*\* ile bir `.jpg` / `.png` görüntü seçin.

2\. Görüntü ekranda gösterilir; tahmin edilen kategori, güven skoru ve tüm sınıfların olasılıkları listelenir.



\*\*Toplu tahmin\*\*

1\. \*\*📁 Klasörü Toplu Tahmin Et\*\* ile bir klasör seçin.

2\. Klasördeki tüm görüntüler tahmin edilir ve listelenir.

3\. İstenirse sonuçlar Excel'de açılabilen bir `.csv` dosyasına kaydedilir.



\*\*Modeli yeniden eğitme (isteğe bağlı)\*\*

1\. \*\*Gözat\*\* ile veri seti klasörünü seçin. Klasör yapısı şöyle olmalıdır:

&#x20;  ```

&#x20;  veri-seti/

&#x20;    bardak/   (.jpg / .png görüntüler)

&#x20;    kalem/

&#x20;    telefon/

&#x20;  ```

2\. \*\*🧠 Modeli Eğit\*\* butonuna basın. Eğitim adımları log kutusunda izlenebilir; bitince test doğruluğu gösterilir ve yeni model kaydedilir.



\## Özellikler



\- ML.NET ile transfer learning kullanarak görüntü sınıflandırma modeli eğitme

\- Eğitimin arka planda yapılması (arayüz donmaz) ve canlı eğitim kaydı

\- Eğitim sonrası test doğruluğunun hesaplanması

\- Görüntü seçme ve PictureBox'ta gösterme

\- Tahmin edilen kategori ve güven skoru

\- \*\*Tüm sınıfların\*\* olasılıklarının listelenmesi

\- Bir klasördeki tüm görüntüleri \*\*toplu tahmin etme\*\*

\- Toplu tahmin sonuçlarını \*\*CSV dosyasına kaydetme\*\*

\- Model durum göstergesi (\*\*MODEL HAZIR / MODEL YOK / EĞİTİM DEVAM EDİYOR\*\*)

\- Hata yönetimi: model dosyası bulunamaması, geçersiz/bozuk görüntü dosyası, hatalı veri seti klasörü, en az iki kategori kontrolü, dosya yazma hataları. Toplu tahminde bozuk bir dosya işlemi durdurmaz, \*\*HATA\*\* olarak işaretlenir.



\## Proje Yapısı



| Dosya / Sınıf | Görevi |

|---|---|

| `ImageData`, `ModelInput`, `ModelOutput` | Eğitim verisi, modele verilen girdi ve modelin çıktısı |

| `ImageClassifierService` | Veri setini okuma, eğitme, değerlendirme, kaydetme/yükleme, tekli ve toplu tahmin, CSV'ye yazma |

| `Form1` | Arayüz: eğitim paneli, tahmin paneli, durum göstergesi ve geri bildirim |



Makine öğrenmesi işlemleri arayüzden ayrı bir servis sınıfında tutulmuştur.



\## Bilinen Sınırlamalar



\- Model yalnızca eğitildiği 3 sınıfı tanır. Farklı bir nesne (ör. kedi, uçak) gösterildiğinde "bilinmiyor" diyemez, en çok benzeyen sınıfı seçer. Bunun için ileride bir "diğer" sınıfı eklenebilir.

\- Veri seti küçüktür ve fotoğraflar aynı ortamda çekilmiştir; farklı ışık ve arka planlarda doğruluk düşebilir. Yine de transfer learning sayesinde veri setinde olmayan farklı bir bardak fotoğrafı da doğru tahmin edilmiştir.

\- Test doğruluğu yaklaşık 28 görüntüden oluşan küçük bir test kümesiyle ölçülmüştür.

\- Yalnızca `.jpg`, `.jpeg` ve `.png` desteklenir; iPhone'un varsayılan `.HEIC` biçimi desteklenmez.

\- İlk eğitimde önceden eğitilmiş MobileNetV2 ağı internetten indirilir.

\- Uygulama Windows'a özeldir (x64).

