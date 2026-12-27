# Ofis Yardımcısı – geliştirme kılavuzu

Bu dosya, programı ileride geliştirecek yapay zekâ (veya kişi) içindir.

## Program ne yapar
Excel ve Word'de "bu nasıl yapılır?" sorusunun cevabını internetsiz, Türkçe aramayla bulur. Adımlar, kopyalanabilir formüller, uyarılar, favoriler ve kullanıcının kendi notları vardır. Arka planda çalışmaz.

## Kullanıcı ve beklentileri
- Programcı değil, Türkçe konuşur; metinler sade olmalı. Bilgisayarı zayıf; uzun listeleri ve kaydırmayı sevmez.
- Bu bilgisayarda Office kurulu değildi (2026-12-24): formüller gerçek Excel'de denenmedi, yalnızca parantez/tırnak ve işlev adı denetlendi. Kullanıcı bir hata bildirirse önce konu metnini düzeltin.
- Biten exe sürüm numarasıyla masaüstüne kopyalanır (`OfisYardimcisi-X.Y.exe`). Kullanıcının açık programını kapatmayın.

## Derleme
- C# 5 / .NET Framework 4.8, Windows'taki `csc.exe`; `?.`, `$""`, `nameof` derlenmez. WPF arayüzü `XamlReader` ile çalışırken yüklenir (x:Class ve olay adı yazılamaz). Listeye bağlanan alanlar **property** olmalı, yoksa boş görünür.
- `DERLE.bat [klasör]` derler, testleri çalıştırır; klasör verilirse ekran görüntüsü de kaydeder. Görünüm değiştiyse bakın.
- Sürüm: `DERLE.bat` ve `App.cs` (AssemblyVersion).

## Dosyalar
- `src/konular-excel.txt`, `src/konular-word.txt` – bütün konular
- `src/Arama.cs` – konu okuma, arama puanlaması, Türkçe→İngilizce işlev adları (`Dil`)
- `src/Veri.cs` – `%APPDATA%\OfisYardimcisi\veri.xml` (testte `OFISYARDIMCISI_VERI`)
- `src/App.cs`, `src/pencere.xaml` – arayüz; `Kisayol` Başlat menüsüne tuş atanmış .lnk koyar
- `test/Test.cs` – içerik denetimi, 40'tan fazla örnek arama, veri, ekran

## Konu ekleme
```
# E | Kategori | Başlık | halkın kullanacağı arama kelimeleri      (E Excel, W Word)
> Türkçe menü yolu || İngilizce menü yolu
- adım
= formül :: açıklama        (çok satırlı kodda satır sonu \n)
* örnek
! dikkat
```
- Başlık favori ve notların anahtarıdır; yayımlanmış bir başlığı değiştirirseniz kullanıcının o konudaki notu görünmez olur.
- Formülleri Türkçe adla ve noktalı virgülle yazın. Yeni işlevi `Dil.Liste`'ye ekleyin. Microsoft'un Türkçe işlev listesi sayfası makine çevirisidir, hatalı adlar içerir (KAÇINCI yerine EŞLEŞME, YADA yerine VEYA gibi).
- Ayırıcı `;` İngilizce Excel'de de kalır, çünkü ayırıcıyı Windows'un bölge ayarı belirler.
- Yeni konu için `Test.cs`'ye bir örnek arama ekleyin.

## Bilinen tuzaklar
- Kısayol Ctrl+Alt+Y'dir. Türkçe klavyede Ctrl+Alt = AltGr olduğundan E (€), Q (@), T (₺) gibi harfler kullanılamaz.
