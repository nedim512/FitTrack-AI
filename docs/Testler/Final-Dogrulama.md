# Final doğrulaması

30 Aralık 2026, Windows x64. Uygulama kaynağı [015e26a](https://github.com/nedim512/FitTrack-AI/tree/015e26a).

| İnceleme | Sonuç ve kanıt |
| --- | --- |
| Otomatik kontroller | PostgreSQL 17 kullanan geçici ortamda [44/44 geçti](Final-44-Kontrol.txt). Son 20 kontrol Gemini için yerel doğrulama veya taklit HTTP kullanır. |
| Veri modeli | [Beş yabancı anahtar](PostgreSQL-Iliskiler.txt) PostgreSQL sistem kataloğundan sorgulandı. Tümünde ON DELETE RESTRICT var. |
| Kurulum | 1.3.0 sürümünün [ilk doğrulama kaydı](Dogrulama.txt) korunmuştur. Ek olarak aynı paket, doğrulama modunda ayrı hedefte açıldı. Üç sihirbaz ekranı kaydedildi. Kurulan 296 dosyanın SHA-256 değerleri yayın çıktısıyla eşleşti. |
| Arayüz | [İlk arayüz kaydında](ui.txt) arama, geçişler ve Markdown denetimi bulunur. Son oturumda dokuz veri giriş diyaloğu açılıp iptal edildi. Bu kontrol kayıt işlemlerinin tümünü sınamaz. |
| Canlı Gemini | 30 Aralık 2026 saat 01.40’ta (UTC+3) tek istek yanıt verdi. 12 sentetik üye, 11 aktif üyelik, 4 yaklaşan bitiş, 10.800 TL tahsilat, 3.600 TL borç ve 0 günlük ziyaret özetlendi. [Uygulamada görünen yanıt](../Ekranlar/13-Gemini-Canli.png) ayrı tutuldu. |
| PDF | [Örnek dosyanın](../Ornekler/FitTrack-Demo.pdf) altı değeri Demo özetiyle karşılaştırıldı. |
| Sınırlar | Temiz bilgisayar kurulumu, kapsamlı yük testi, kaldırma, tüm kayıt ve onay işlemleri ile görev çubuğu önbelleği doğrulanmadı. Bir başarılı analiz hizmet sürekliliğini veya modelin yorumlarının doğruluğunu kanıtlamaz. |

Kurulum dosyasının SHA-256 değeri `99607ADAB7A494AD47A8B9FB525E35A2B6ADAEBBDCFADEBCAF9CB62BD9058A52`.
