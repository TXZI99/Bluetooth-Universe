# Bluetooth Universe V3 · Windows x64

ZIP paketini tamamen çıkar. **Bluetooth Universe V3.exe** dosyasını kendi klasöründen başlat. OrbitHost.exe yardımcı süreçtir. Ayrı çalıştırma. V1 veya V2 açıksa bildirim alanından kapat. Tüm sürümler Ctrl + Space kullanır. Unity Editor, ESP32 ve Lively gerekmez.

## Umbra’yı bulma

**R** veya **Harita** ile ikili görünüme geç. Sağ tuşu basılı tutup yatay sürükle. Bu modda kamera iki cismi birleştiren eksenin çevresinde döner. Dikey açı ve minimum uzaklık, ikisi aynı karede kalacak şekilde sınırlıdır. Daha yakından bakmak için cisim seç veya F ile serbest uçuşa geç.

Keşif modunda **B** tuşuna bas. Kamera kara deliğin yörüngesine geçer. Sağ tuşla diskin üstünden ve yanından bakabilirsin. B’ye tekrar basmak görüşü başlangıç açısına getirir. **R** tüm haritaya döner.

Umbra'nın konumu sabittir. Serbest uçuşta ya da tek bir cisme odaklanırken Aurelia öne geçerse “örtülü” işareti, hedef ekran dışına çıkarsa yön etiketi belirir. Bu etiketler de tıklanabilir. Yörüngeye geçmek açık bir cihaz analizinden ayrılır. Duvar kâğıdı görünümünde işaretler gizlidir.

Halkaların yoğunluğu, boşlukları ve gölgeleri görüş açısına göre değişir. Kara delik için ışın bükülmesi ve eğimli bir disk kullanılır. Sahne görsel amaçlıdır ve astronomik ölçek taşımaz.

## İlk uçuş

- Ctrl + Space ile keşfe gir. Esc ile masaüstüne dön. Kısayol başka bir uygulamadaysa sistem tepsisindeki Bluetooth Universe V3 simgesine çift tıkla. Kapatmak için simgeye sağ tıkla ve Çıkış'ı seç.
- Bir yıldızın etiketini veya Blackbox listesindeki satırını seç. Servis satırları gezegene, okunabilen özellikler uyduya odaklanır. R veya Harita ile başlangıca dön.
- Sağ tuşu basılı tutup sürükleyerek bakış açısını değiştir. Tekerlekle yaklaş veya uzaklaş. Orta tuşla kaydır. Panel üzerindeki tekerlek yalnızca paneli kaydırır.
- WASD ile serbest uçuşa başla. Q aşağı, E yukarı hareket eder. Sol Shift ile hızlan. F ile izleme ve uçuş arasında geç. Hareket sırasında imleci sahnede tut.
- Aurelia'nın yüzeyine, halkalarına veya Umbra'nın merkezine tıklayabilirsin. Sağ panelde de ikisi için seçim düğmeleri var. Bunlar görsel simülasyonlar. Gerçek BLE verileri yalnızca cihaz sistemleriyle ilişkilidir.
- Ayarlarda adaptif veya tam çözünürlük, kamera hassasiyeti, etiket yoğunluğu, nebula, yıldız tozu, yansımalar ve yörünge hızı bulunur. Yörünge hızının sıfır olması Bluetooth ölçümlerini durdurmaz.

## Bluetooth ve Blackbox

Klasik Bluetooth eşleştirme listesi ile BLE yayınları farklıdır. Windows'un seçtiği radyo üzerinden alınabilen yayınlar görüntülenir. Her yayın bir isim, cihaz türü veya GATT listesi içermez.

Uygulama servis UUID listelerini, 16/32/128 bit servis verisini, şirket kimliğini, görünüm alanını, adları ve TX gücünü değerlendirir. Öncelik sırası görünüm, tanınan servis, ad ipucu ve yayın türüdür. “Google servisleri” gibi adlar bir protokol veya kayıtlı UUID sahibini belirtir. Ürünün markasını kanıtlamaz. Eşleşme yoksa sistem Bilinmeyenler'de kalır. Bir sistemin yeni kategoriye atanması konumunu değiştirebilir.

“Yayın” etiketi, bağlantı kurulmadan elde edilen servis bilgisidir. GATT bilgisi için yalnızca sana ait bir cihazı seç. **Derin Analiz** ardından **Cihaz bana ait / Bağlan** ile onayla. Sekiz saniye içinde onaylanmazsa istek iptal edilir. Okuma izinleri ve bildirimler cihaz desteğine bağlıdır. GATT değerlerine uygulama verisi yazılmaz. Bildirim için cihazın bildirim aboneliği ayarlanır. Analizi durdur veya başka bir sistem seçerek bağlantıyı kapat. Esc yalnızca görünümü değiştirir.

Standart pil, nabız, sıcaklık, nem, ad, model, üretici ve firmware alanları için belirli dönüşümler vardır. Desteklenmeyen veriler HEX gösterilir. İlk bayt grafiği ham veridir. Panel son 60 kaydı, CSV ve JSON dışa aktarma son 480 kayda kadar oturum verisini gösterebilir. UTC kayıt zamanları ve yerel son görülme saati farklı olabilir.

## Verilerin ve dosyaların

- V3 klasörü **%USERPROFILE%\AppData\LocalLow\Astral\Bluetooth Universe V3**. İlk normal çalıştırmada varsa V2’nin, o yoksa V1’in yerel anahtar ve harita dosyaları kopyalanır. Önceki sürümün klasörü değiştirilmez. Eski dışa aktarmalar taşınmaz.
- Harita yerel kayıt anahtarı, kategori, konum tohumu ve son görülme zamanından oluşur. Geçmişi temizleme işlemi yalnızca V3 haritasını etkiler. Dışa aktarılmış dosyalar kalır. Yeni yayınlar tekrar görünür.
- Ham paketler oturum belleğinde tutulur. Dışa aktarılan dosyalar tanımlayıcılar içerebilir. Bunları paylaşmadan önce incele.
- 35 saniye boyunca yayını alınmayan yıldız sönük gösterilir. Adresi değişen bir cihaz yeni bir sistem oluşturabilir. RSSI fiziksel yönü veya mesafeyi göstermez.
- Eşzamanlı çizim için 48 dinamik sahne öğesi sınırı vardır. Sisteme panelden odaklanmak onu önceliklendirir. Tek bir cihaz çok sayıda özellik sunarsa tümünü panelden incele.

## Sorun giderme

Masaüstü birincil ekranda Windows WorkerW penceresini kullanır. Kısayol çalışmazsa tepsiden keşfe geç. Windows masaüstü değişikliklerinden sonra uygulama tepsiden kapatılıp yeniden açılabilir. Pencere modunda açmak için uygulamanın klasöründe PowerShell'den **& '.\Bluetooth Universe V3.exe' -preview** çalıştır. Bu modda Esc uygulamayı kapatır. Windows'un Bluetooth erişimi ve adaptör sürücüsünü kontrol et. Hata günlüğü yerel veri klasöründe Player.log dosyasıdır.
