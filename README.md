# FitTrack AI

Spor salonu üyelik yönetimi için Türkçe Windows masaüstü uygulaması.

Öğretim elemanı, DevExpress yerine standart Windows Forms kullanımını onaylamıştır.

## Final teslimi · 1.3.0

[FitTrack AI kaynak deposu](https://github.com/nedim512/FitTrack-AI) ve [uygulama kaynaklarının 1.3.0 sürümü](https://github.com/nedim512/FitTrack-AI/tree/015e26a) üzerinden proje geçmişi incelenebilir. Öğrenci numarası yalnızca yerel akademik teslim kopyalarının kapağında yer alır.

- [Windows x64 kurulum paketi](https://github.com/nedim512/FitTrack-AI/releases/download/v1.3.0/Setup.exe)
- [Final raporu (PDF)](docs/FitTrack-AI-Final-Rapor.pdf) ve [düzenlenebilir rapor (DOCX)](docs/FitTrack-AI-Final-Rapor.docx)
- [Türkçe konuşmacı notlarıyla PowerPoint](docs/FitTrack-AI-Sunum.pptx)
- [Ekranlar, diyaloglar ve kurulum](docs/Ekranlar) ile [yedi diyagram](docs/Diyagramlar)
- [Örnek işletme özeti](docs/Ornekler/FitTrack-Demo.pdf) ve [doğrulama kayıtları](docs/Testler/Final-Dogrulama.md)

YMH219 için hazırlanan bu bireysel projede öğrenci kapsamı ve gereksinimleri belirledi, görsel tasarımı yönlendirdi, Gemini yapılandırmasını ve canlı denemeleri yaptı. Kod geliştirme, hata giderme, test ve belgelemede ChatGPT ve Codex desteği kullanıldı. Ayrıntılar raporun sonuç bölümündedir.

## Teknolojiler ve mimari

C#, .NET 10, Windows Forms, PostgreSQL 17, EF Core/Npgsql ve Gemini REST API kullanılır. PDF çıktısı MIT lisanslı PDFsharp ile üretilir. PDFsharp bağımlılığındaki Pkcs paketi güvenlik uyarılarını gidermek için 10.0.16 sürümüne sabitlenmiştir.

- Domain — üye, paket, üyelik, ödeme, ziyaret modelleri ve Genel Bakış özeti.
- Data — EF Core bağlamı, ilişkiler, mevcut veritabanları için idempotent şema güncellemesi.
- Application — doğrulama, üyelik işlemleri, tahsilat, giriş/çıkış, Gemini ve PDF üretimi.
- Desktop — sol navigasyon menüsü, Türkçe formlar ve veri tabloları.
- Checks — gerçek PostgreSQL üzerinde iş akışı kontrolleri ve Gemini HTTP sözleşmesi testi.

## Modüller

Genel Bakış toplam üye, aktif üyelik, 7 gün içinde bitecek üyelik, tüm zamanların tahsilatı, kalan borç ve bugünkü ziyaret sayısını gösterir. Günlük ziyaret sınırları bilgisayarın yerel saatine göre hesaplanır, zaman damgaları PostgreSQL'de UTC saklanır.

Üyeler ekranında ekleme, düzenleme, ad/telefon arama, aktif/pasif yapma ve arşivleme bulunur. Arşivleme fiziksel silme yapmaz. Üyelik, ödeme ve ziyaret geçmişi ilgili ekranlarda korunur. Pasif veya arşivlenmiş üye giriş yapamaz. Açık ziyareti olan arşivlenmiş üyenin çıkışı kaydedilebilir.

Paketlerde ad, gün cinsinden süre ve TL fiyatı düzenlenir. Üyelik başlatılırken ücret üyelik kaydına kopyalanır. Paket değişiklikleri geçmiş ücretleri değiştirmez. Başlangıç ve bitiş günleri dahildir. Yenileme ayrı bir üyelik kaydı oluşturur. Aynı üyenin üyelik tarihleri çakışamaz. Dondurulan üyelikte giriş engellenir, devam ettirmede geçen günler bitişe eklenir. Başka üyelikle çakışan uzatma reddedilir. İptal ve dondurmadan önce açık ziyaretin çıkışı alınır.

Ödemeler kısmi tahsilatı destekler. Kalan borcu aşan veya sıfır tahsilat reddedilir. İptal işlemi geçmiş tahsilatları veya sözleşme ücretini değiştirmez, otomatik iade yapmaz. Genel Bakış borcu tüm üyelik ücretleri eksi tüm tahsilatlar olarak hesaplanır. Para hareketi düzeltme/iade iş akışı bu sürümün kapsamına dahil değildir.

Giriş/çıkış ekranı aktif üye ve geçerli, iptal edilmemiş, dondurulmamış üyelik arar. Aynı üyede birden fazla açık ziyaret engellenir. Ödeme borcu tek başına giriş engeli oluşturmaz.

## Windows x64 kurulumu

1. [Docker Desktop](https://www.docker.com/products/docker-desktop/) kurun ve Linux konteynerleriyle başlatın. Docker komutu PATH üzerinde bulunmalı. İlk açılışta PostgreSQL 17 imajını indirmek için internet ve boş bir 15432 TCP portu gerekir.
2. Teslim klasöründeki `Setup.exe` dosyasını çalıştırın. Uygulama mevcut Windows kullanıcısına kurulur. .NET 10 masaüstü çalışma zamanı pakete dahildir. PostgreSQL ayrı bir Docker konteynerinde çalışır.
3. Başlat menüsünden **FitTrack AI** uygulamasını açın. Uygulama otomatik olarak Demo moduna bağlanır. İlk indirme zaman alabilir. Docker hazır olduktan sonra gerekirse **Bağlan / Mod değiştir** ile tekrar deneyin.

Veriler `fittrack-postgres-data` biriminde, yerel veritabanı parolası `%LOCALAPPDATA%\FitTrackAI\database.local.json` dosyasında tutulur. Bu dosya kişiseldir. Kurulum paketine veya repoya eklemeyin. Önceki sürümle oluşturulan birimi kullanıyorsanız eski yerel ayar dosyasını bu konuma kopyalayın. Kaldırma işlemi Docker verilerini ve bu dosyayı korur.

Mevcut bir PostgreSQL sunucusu için uygulamayı başlatmadan önce `FITTRACK_DEMO_CONNECTION` ve `FITTRACK_STANDARD_CONNECTION` ortam değişkenlerini güvenli biçimde tanımlayabilirsiniz. İlgili veritabanlarını önceden oluşturun ve kullanıcıya tablo oluşturma, okuma ve yazma yetkisi verin. İki bağlantı da tanımlıysa Docker gerekmez.

## Kaynaktan çalıştırma

Windows, .NET 10 hedefini destekleyen SDK, PowerShell 7.2+ ve Docker Desktop gerekir. Visual Studio ile `FitTrackAI.slnx` açılabilir.

```powershell
./scripts/Start-Local.ps1
```

Başlatıcı PostgreSQL konteynerini localhost 15432 portunda çalıştırır, `fittrack_standard` ve `fittrack_demo` veritabanlarını oluşturur. Parola yerelde rastgele üretilip Git dışında tutulan `database.local.json` dosyasına yazılır. PostgreSQL verileri Docker biriminde korunur. Parola dosyası mevcut veritabanının parolasıyla birlikte korunmalıdır.

Üst menüde mod seçip **Bağlan / Mod değiştir** düğmesine basın. Aynı oturumda modlar arasında geçiş yapılabilir. Demo ilk açılışında 12 sentetik üye, 3 paket, 12 üyelik, 12 ödeme ve 4 kapalı ziyaret eklenir. Standard veritabanına örnek veri eklenmez.

Eski aktivite prototipinin tabloları mevcut veritabanlarında korunur, uygulama modellerinden ve arayüzünden kaldırılmıştır. Yeni tablolar işlemsel, tekrar çalıştırılabilir DDL ile eklenir. Şema güncellemesi mevcut kayıtları silmez.

## Gemini

1. [Google AI Studio](https://aistudio.google.com/apikey) üzerinden projeniz için bir anahtar oluşturun.
2. **Yapay Zekâ Asistanı → Gemini ayarları** bölümünde anahtarınızı maskeli alana yapıştırın. Varsayılan model `gemini-3.5-flash-lite` olarak ayarlıdır.
3. **Kaydet → Anonim verileri analiz et** düğmelerine basın. Yalnızca Genel Bakış ekranındaki altı toplam ve analiz talimatı gönderilir. API kotası ve ücretler hesaba bağlıdır.

Açılışta geçerli biçimde tanımlanmış `GEMINI_MODEL` önceliklidir. Değişken tanımsızsa, boşsa veya geçersiz karakter içeriyorsa `gemini-3.5-flash-lite` kullanılır. Varsayılana dönmek için `GEMINI_MODEL` değerini kaldırıp uygulamayı yeniden açın. Modelin hesabınızdaki erişimi ve kotası yerel olarak doğrulanmaz.

**Gemini ayarları** içindeki model seçimi o oturumda önceliklidir. Geçersiz bir model adı kaydedilmez. Girilen anahtar Windows DPAPI ile geçerli kullanıcıya bağlı olarak şifrelenir ve yerel uygulama verilerinde tutulur. Demo ve Standard aynı kaydı kullanır. Windows hesabınıza erişen uygulamalar da bu kaydı çözebilir.

Anahtarı bir kez kaydettikten sonra **Anonim verileri analiz et** doğrudan tek istek gönderir. İşlem sırasında ilerleme göstergesi görünür ve isteği iptal edebilirsiniz. Anahtarı değiştirmek için **Gemini ayarları** bölümüne yeni değeri girip kaydedin. Silmek için **Kaydettiğim anahtarı sil** seçeneğini işaretleyin, **Kaydet** düğmesine basın ve onaylayın. Kayıt yoksa önceden tanımlanmış `GEMINI_API_KEY` kullanılır. Yerel kaydı silmek ortam değişkenini veya Google hesabındaki anahtarı silmez. Anahtarınızı paylaşmayın veya kaynak koda yazmayın.

Model seçimi ve yanıt işleme kontrollerini sahte HTTP yanıtlarıyla, PostgreSQL veya gerçek API anahtarı gerektirmeden çalıştırabilirsiniz.

```powershell
dotnet run --project checks/FitTrack.Checks -- --gemini-only
```

İstemci bir analiz isteği için en fazla 180 saniye bekler. **Analizi iptal et** düğmesi bekleyen isteği iptal eder. Uygulama otomatik olarak tekrar denemez. Zaman aşımı, kullanıcı iptali ve bağlantı hataları ayrı mesajlarla bildirilir. HTTP hata yanıtlarında durum kodu gösterilir. [Gemini API belgeleri](https://ai.google.dev/api/generate-content)

## PDF

**PDF Raporu → PDF kaydet**, seçili veritabanının güncel Genel Bakış değerlerini tek sayfalık PDF dosyasına yazar. Türkçe karakterler için Windows Arial fontları kullanılır.

## Kurulum paketini yeniden üretme

Proje kökünde Inno Setup 6 ile aşağıdaki PowerShell komutlarını çalıştırın. Derleyici yolu kullanıcı başına kurulum içindir.

```powershell
dotnet publish src/FitTrack.Desktop -c Release -r win-x64 --self-contained true -o output/publish
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" scripts/Setup.iss
```

Çıktı `output/Teslim/Setup.exe` konumundadır.

## Arayüz ve marka • 1.3.0

Sol menüde mor zemin ve sarı çizgi açık modülü gösterir. Gece modu düğmesi uygulamanın renklerini değiştirir. Bağlantı etiketi Demo için sarı, Standard için yeşildir. Üyelik durumları renk ve metinle birlikte gösterilir.

FT logosunun PNG ve altı boyutlu ICO dosyaları `src/FitTrack.Desktop/Assets` altında bulunur. Pencere, çalıştırılabilir dosya, kurulum paketi ve kısayol aynı simgeyi kullanır.

Genel Bakış kartları seçili veritabanını kullanır. Aranacak üyeler, aktif üyelerin iptal edilmemiş en ileri bitişli üyeliğini dikkate alır. Dondurulmuş dönemler hariç tutulur. Satırdaki Yenile düğmesi onay sonrası aynı paketi yeniler. Üstteki Yenile düğmesi yalnızca ekranı tazeler. Son altı ayın tahsilatı yerel ödeme tarihlerine göre hesaplanır. Paket dağılımı geçerli üyeliklere sahip farklı üye sayısını gösterir. Diğer toplamları ve grafikleri görmek için sayfayı aşağı kaydırın. Ziyaret grafiği bugünü ve önceki altı yerel günü gösterir. Tahsilat oranı toplam tahsilatın tahsilat ve kalan borç toplamına bölümüdür. Tutar yoksa oran yerine çizgi görünür. Yenile düğmesi değerleri tekrar okur.

Yapay Zekâ Asistanı başlıkları, vurguları, paragrafları ve listeleri biçimlendirir. Tam bir Markdown tarayıcısı değildir.

## Doğrulama

```powershell
./scripts/Start-Local.ps1 -DatabaseOnly
dotnet build FitTrackAI.slnx
```

Kontroller kendilerine ait geçici Demo kayıtlarını oluşturur ve bitince temizler. Son doğrulamada ayrı bir PostgreSQL 17 konteynerinde 44 otomatik kontrol geçti. Bunların 20'si Gemini ile ilgili yerel kontrollerdir. Debug ve Release derlemeleri sıfır hata ve sıfır uyarıyla tamamlandı.

1.3.0 sürümünde ayrı bir test kaydıyla dört Windows Forms sürecinde ilk kayıt, yeniden açılış, iki modda tek tıklama, anahtar değişikliği, silme ve silme sonrasında yeniden giriş doğrulandı. Gerçek Windows DPAPI ve taklit HTTP kullanıldı.

Windows x64 üzerinde Setup.exe 1.3.0 ile mevcut kullanıcı kurulumu güncellendi. 296 dosyanın SHA-256 değerleri yayın çıktısıyla eşleşti. Kurulu uygulama geçici PostgreSQL 17 ile Demo modunda açıldı ve 12 üye oluştu. EXE, kurulum simgesi ve masaüstü kısayolunun simge hedefi doğrulandı. Temiz Windows kurulumu ve görev çubuğu simgesinin önbelleği sınanmadı.

Windows Forms testinde sekiz modül 1050×700 ve 1280×820 boyutlarında açıldı. Örnek yanıtta başlık, kalın yazı ve madde işareti doğrulandı. Mod geçişi, yenileme, arama ve veri giriş pencerelerinin açılıp kapatılması kontrol edildi. Örnek PDF'nin altı değeri Genel Bakış ile eşleşti. Tüm kayıt ve onay düğmeleri elle doğrulanmadı.

Gemini otomatik testleri taklit HTTP yanıtları kullanır. Kullanıcı arayüz değişikliği öncesinde canlı Gemini testinin başarıyla tamamlandığını bildirdi. Final belge kontrolünde 1.3.0 uygulamasından geçici Demo verileriyle tek bir canlı istek gönderildi ve yanıt alındı. [Canlı yanıtın görünen bölümü](docs/Ekranlar/13-Gemini-Canli.png) kayıtlıdır. Bu deneme 44 otomatik kontrole dahil değildir.

### Demo modunda kısa manuel kontrol

1. Test üyesi ekleyin, telefonunu düzenleyip arayın. Pasif yapın ve tekrar etkinleştirin.
2. Bir paket kaydedin ve fiyatını 500 TL olarak güncelleyin. Üyeye bu paketi bugün başlatın.
3. 200 TL tahsil edin. Üyelik borcunun 300 TL olduğunu ve ödemenin geçmişte göründüğünü kontrol edin.
4. Üyeliği dondurun ve girişin reddedildiğini doğrulayın. Devam ettirin, giriş ve çıkış kaydedin.
5. Üyeliği yenileyin, yeni dönemi iptal edin. Test üyesini arşivleyip ödeme ve ziyaret geçmişinin korunduğunu kontrol edin.
6. PDF kaydedin ve Genel Bakış ile karşılaştırın. Geçerli Gemini ayarlarıyla anonim analizi çalıştırıp Türkçe yanıtı kontrol edin.
