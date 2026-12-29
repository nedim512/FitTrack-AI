# FitTrack AI

C#, Windows Forms, DevExpress 26.2.3, PostgreSQL ve EF Core ile aktivite takip uygulaması.

## İlk aşama

Domain katmanı modelleri ve aktivite geçmişi arayüzünü, Data katmanı EF Core bağlamını, Application katmanı iş mantığını, Desktop katmanı Türkçe DevExpress ekranını içerir. Mevcut çağrılarla uyumluluk için ActivityService sınıfının ad alanı FitTrack.Data olarak korunmuştur. Aktivite CRUD kodu, ayrı Standard/Demo bağlantıları ve sentetik Demo verileri eklendi. AI entegrasyonu henüz uygulanmadı.

İş katmanı tarih aralığına göre geçmiş ve özet sunar. Özet aktivite sayısını, toplam dakikayı ve aktif gün sayısını içerir. Tarih belirtilmeden yapılan güncellemeler mevcut aktivite tarihini korur. İlk profil oluşturma ve Demo tohumlama işlemleri PostgreSQL işlem kilidiyle eşzamanlı çağrılara karşı korunur. Bu işlevler arayüze henüz bağlanmadı.

DevExpress yerel lisans dosyası mevcut. Son derleme DX1000 değerlendirme uyarısı verdi. Kurulu ürünün Support/eula.txt dosyası ve resmî WinForms sözleşmesinin 1.4 maddesi deneme sürümünü değerlendirme amacıyla sınırlar, proje geliştirme ve yeniden dağıtımı yasaklar. Hesaba özel eğitim hakkı ve kesin deneme bitiş tarihi doğrulanmadı. Kaynak https://www.devexpress.com/Support/EULAs/pdf/devexpress-eula-winforms.pdf. Lisans dosyasının bulunması geliştirme ve dağıtım yetkisini tek başına doğrulamaz.

## Gereksinimler

Windows, .NET 10 çalışma zamanı ve uygun SDK, Visual Studio, Docker Desktop ve geçerli DevExpress WinForms kullanım yetkisi gerekir. Bu makinede DevExpress derlemesi DX1000 değerlendirme uyarısı verdi. Arayüz çalıştırma ve dağıtım doğrulaması lisans doğrulaması bekliyor.

## Çalıştırma

Docker Desktop açıkken PowerShell üzerinden `./scripts/Start-Local.ps1 -DatabaseOnly` PostgreSQL konteynerini, `fittrack_standard` ve `fittrack_demo` veritabanlarını oluşturur ve gerçek veritabanı doğrulamasını çalıştırır. Konteyner yalnızca localhost 15432 portuna bağlanır. Mevcut diğer PostgreSQL konteynerlerine dokunulmaz.

DevExpress yetkisi doğrulandıktan sonra `./scripts/Start-Local.ps1` arayüzü açar. Mod seçip Bağlan düğmesini kullanın. Mod değiştirmek için uygulamayı yeniden açın. Mevcut ilk aşamada tek kullanıcı profili kullanılır. Aktivite tarihi ekleme günüdür.

Parola yerelde üretilir ve Git tarafından dışlanan `database.local.json` içinde tutulur. Bağlantılar yalnızca süreç ortamına aktarılır. Lisans dosyaları, API anahtarları ve yerel ayarlar repoya eklenmemelidir.

## Kapsam

Önceki ana proje promptu bu oturumda bulunamadı. İlk aşama güncel kullanıcı isteği ve sağlanan PDF belgelerine göre başlatıldı. Rapor, PowerPoint, uygulama içi PDF çıktısı, kurulum paketi ve AI entegrasyonu sonraki aşamalardadır.
