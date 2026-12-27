# Bluetooth Universe V3 · Kaynak kodu

Windows 10 x64, .NET Framework, Windows SDK 10.0.26100.0, Unity 6000.6.11f1, Mono ve Direct3D 11 ile geliştirildi. Depodaki `work/Orbit` klasörü Unity projesidir. Üst dizinde Build.ps1 çalıştırıldığında Windows yardımcısı ve Unity paketi outputs/UniverseV3 dizinine derlenir. -Editor ve -WindowsSdk parametreleri değiştirilebilir. Derleme sırasında aynı projeyi Unity Editor'da açık tutmayın. Forge.Build ana sahneyi yeniden oluşturur. Build adımından sonra Unity'nin oluşturduğu BackUpThisFolder_ButDontShipItWithYourGame klasörünü dağıtmayın.

[Kullanım kılavuzu](Kullanim.md) · [Test sonuçları](Testler.md)

## Kaynaklar

- work/HostV3.cs Windows masaüstünü, sistem tepsisini, Ctrl + Space kısayolunu, pasif BLE taramasını ve GATT okumalarını yönetir. Standart girdi/çıktı ile yalnızca üst süreçle konuşur.
- Assets/AirPacket.cs ham AD alanlarını ayrıştırır. Bluetooth SIG Assigned Numbers tablosunun sınırlı bir alt kümesini yorumlar. Kimliklerin bir kısmı protokol sahibini tanımlar. https://www.bluetooth.com/specifications/assigned-numbers/
- Assets/Atlas.cs yerel kayıtlar ve Windows SQLite erişimini sağlar. Konum, kategori ve kayıt sırasından türetilir.
- Assets/Universe.cs kamerayı, odak noktasını, eğik yörüngeleri, adaptif çizim ölçeğini ve GPU geçişlerini yönetir. Yön ve konum Unity kamera dönüşümünden okunur. Ekrana çizim özel perspektif ışınları ile yapılır. Sahnedeki mesafeler görselleştirme içindir.
- Assets/Resources/Cosmos.compute üç geçiş içerir. Sky, 3D ışınlarla küre ve halka kesişimleri, PBR aydınlatma ve hacimsel gaz katmanlarını hesaplar. Dust, 3D konumlarından izdüşümü alınan parçacıkları piksel altı ağırlıklarla toplar. Reflect, derinlik ve ekran rengi üzerinden yaklaşık yansıma, ton eşleme ve son birleşimi yapar. Umbra konumu C# sahnesinden GPU programına tek bir dünya koordinatı olarak verilir. Eğrisel ışınların disk kesişimleri, yakalanma derinliği ve gezegenin ilk yüzey uzaklığına göre birleştirilir. Kara delik bir görsel modeldir. Fiziksel görelilik simülasyonu değildir.
- Assets/Panel.cs kamera ile aynı perspektif hesabını kullanarak etiketleri ve seçim alanlarını yerleştirir. Onaylar ayrı değişkenlerde tutulur. Sayfa değişimi bunları sıfırlar.
- Assets/Editor/OrbitStrip.cs standart HDRP kamera efektleri ile kullanılmayan gölgelendiricileri eler. Proje HDRP 17.6.0 kullanır. GPU hesaplaması ve görüntü birleştirme özel kodla yapılır. HDRP mesh sahneleri eklenirse eleme kurallarını yeniden değerlendirin.

## Testler

AirTests.ps1 sentetik paketlerle 16 kontrolü çalıştırır. Kullanıcı verisine erişmez. Unity sürümü varsayılan derleme yolu ile aynı olmalıdır.

Uygulamayı -smoke ile başlatmak geçici harita ve pasif yayınlarla kısa test yapar. -tour ikili görünüm taramasını ve ön/arka hizalama senaryolarını çalıştırır, geçici örnek saat ile kamera görüntülerini kaydeder. -deskcheck ise masaüstü bağlama ve keşif geçişini sistem içi komutla sınar. Bunlar bir GATT bağlantısı başlatmaz. Görüntüler %TEMP%\Astral\Bluetooth Universe V3\OrbitTestV3 dizininde kalabilir, gerçek yayın içerebilir ve paylaşılmadan önce incelenmelidir.

