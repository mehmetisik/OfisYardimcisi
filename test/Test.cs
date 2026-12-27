using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

public static class Test
{
    static int hata;
    static void Dogru(bool d, string ad) { if (!d) { hata++; Console.WriteLine("HATA: " + ad); } }

    [STAThread]
    public static int Main(string[] a)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        var klasor = Path.Combine(Path.GetTempPath(), "OfisYardimcisiTest-" + Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("OFISYARDIMCISI_VERI", klasor);
        try { Icerik(); Aramalar(); VeriTesti(); if (a.Length > 0) Ekran(a[0]); }
        finally { if (Directory.Exists(klasor)) Directory.Delete(klasor, true); }
        Console.WriteLine(hata == 0 ? "Bütün testler geçti." : hata + " hata var.");
        return hata == 0 ? 0 : 1;
    }

    static void Icerik()
    {
        var l = Konular.Yukle();
        Console.WriteLine(l.Count(k => k.Program == "E") + " Excel, " + l.Count(k => k.Program == "W") + " Word konusu, " + l.Sum(k => k.Formuller.Count) + " formül/örnek");
        foreach (var g in l.GroupBy(k => k.Kimlik).Where(g => g.Count() > 1)) Dogru(false, "aynı başlık iki kez: " + g.Key);
        foreach (var k in l)
        {
            Dogru(k.Adimlar.Count + k.Formuller.Count > 0, "boş konu: " + k.Baslik);
            Dogru(k.Yol == null || k.YolEn != null, "İngilizce yol yok: " + k.Baslik);
            foreach (var f in k.Formuller.Where(f => f.Kod.StartsWith("=")))
            {
                int d = 0; bool t = false;
                foreach (var c in f.Kod) { if (c == '"') t = !t; if (t) continue; if (c == '(') d++; if (c == ')') d--; if (d < 0) break; }
                Dogru(d == 0 && !t, "parantez/tırnak: " + f.Kod);
                var disi = string.Join("\"", f.Kod.Split('"').Where((x, i) => i % 2 == 0));
                foreach (System.Text.RegularExpressions.Match m in Dil.Islev.Matches(disi)) Dogru(Dil.Sozluk.ContainsKey(m.Value), "sözlükte yok: " + m.Value);
            }
        }
        Dogru(Dil.Ingilizce("=EĞERHATA(DÜŞEYARA(A2;B:C;2;YANLIŞ);\"EĞER(\")") == "=IFERROR(VLOOKUP(A2;B:C;2;FALSE);\"EĞER(\")", "çeviri");
    }

    static void Aramalar()
    {
        var l = Konular.Yukle();
        foreach (var k in l) k.Hazirla("");
        // aranan => ilk 3 sonuçtan birinin başlığında geçmesi gereken
        var s = new[] {
            "iki tarih arası gün=İki tarih arasındaki", "exelde iki tarih arasındaki farkı bulma=İki tarih arasındaki", "aynı olanları sil=Tekrar eden (aynı)",
            "mükerrer kayıt silme=Tekrar eden (aynı)", "sayfa numarası=Sayfa numarası", "word sayfa numarası nasıl eklenir=Sayfa numarası ekleme", "topalma=Sayıları toplama",
            "toplama nasıl yapılır=Sayıları toplama", "vlookup=DÜŞEYARA", "düseyara=DÜŞEYARA", "#YOK=#YOK", "#n/a=#YOK", "başlık kaybolmasın=Başlık satırını sabitleme",
            "tek sayfaya sığdır=tek sayfaya", "şarta göre topla=Şarta göre toplama", "yüzde hesapla=Yüzde", "kdv=KDV", "açılır liste=açılır liste", "yaş hesaplama=yaş",
            "ad soyad ayırma=Ad ve soyadı", "boş satırları sil=Boş satırları", "bos sayfa silme=Boş sayfayı", "içindekiler=içindekiler", "pdf yapma=PDF",
            "pivot=Özet tablo", "grafik ekle=Grafik ekleme", "hücre birleştir=birleştirme", "sıfır kayboluyor=Baştaki sıfır", "filtreleme=Filtre", "satır aralığı=Satır aralığı",
            "yatay sayfa word=yatay", "kaydetmeden kapattım=Kaydetmeden", "sayıyı yazıya çevirme=yazıya", "dolar işareti sabitleme=sabitleme", "alfabetik sıralama=sıralama",
            "koşullu biçimlendirme=Koşullu", "şifre koyma=şifre", "saat toplama=Saat farkı", "büyük harf yapma=Büyük harf", "sutun genisligi=Sütun genişliğini", "filigran=Filigran",
            "renkli hücreleri süz=Filtre", "bugünün tarihi=Bugünün", "harf siliniyor=harfler siliniyor", "eğer formülü=Eğer formülü", "metrekare=Üst simge", "excel çok yavaş=yavaş" };
        foreach (var x in s)
        {
            int i = x.LastIndexOf('=');
            var r = Arama.Bul(l, x.Substring(0, i)).Take(3).Select(k => k.Baslik).ToArray();
            Dogru(r.Any(b => Arama.Sade(b).Contains(Arama.Sade(x.Substring(i + 1)))), "arama \"" + x.Substring(0, i) + "\" → " + string.Join(" / ", r));
        }
        Dogru(Arama.Bul(l, "buzdolabı tamiri").Count == 0, "alakasız arama sonuç verdi: " + string.Join(" / ", Arama.Bul(l, "buzdolabı tamiri").Select(k => k.Baslik).ToArray()));
        var t = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 20; i++) Arama.Bul(l, "exelde iki tarih arasındaki farkı bulma");
        Console.WriteLine("Bir arama: " + t.ElapsedMilliseconds / 20.0 + " ms");
    }

    static void VeriTesti()
    {
        var v = Veri.Oku();
        v.Ingilizce = true; v.Favoriler.Add("E:x"); v.Notlar["E:x"] = "bir\r\niki <&>\u0001"; v.Kendi.Add(Veri.YeniNot(null, "Başlığım", "metin"));
        v.Yaz(); v.Yaz();
        var o = Veri.Oku();
        Dogru(o.Ingilizce && o.Favoriler.Contains("E:x") && o.Notlar["E:x"] == "bir\r\niki <&>" && o.Kendi.Single().Baslik == "Başlığım" && o.Kendi[0].Kimlik == v.Kendi[0].Kimlik, "veri kaydet/oku");
        var d = Path.Combine(Environment.GetEnvironmentVariable("OFISYARDIMCISI_VERI"), "veri.xml");
        File.WriteAllText(d, "<bozuk");
        Dogru(Veri.Oku().Favoriler.Count == 0 && Directory.GetFiles(Path.GetDirectoryName(d), "*.bozuk-*").Length == 1, "bozuk dosya kenara konmalı");
        File.Delete(d);
    }

    static void Bekle() { Dispatcher.CurrentDispatcher.Invoke(new Action(() => { }), DispatcherPriority.ApplicationIdle); }

    static void Ekran(string yol)
    {
        foreach (var koyu in new[] { false, true })
        {
            var p = new AnaPencere(koyu);
            p.Pencere.ShowActivated = false; p.Pencere.ShowInTaskbar = false;
            p.Pencere.WindowStartupLocation = WindowStartupLocation.Manual; p.Pencere.Left = -5000; p.Pencere.Top = 0;
            p.Pencere.Show();
            var ara = (TextBox)p.Pencere.FindName("Ara");
            var n = koyu ? "koyu-" : "acik-";
            Cek(p, yol, n + "1ana");
            ara.Text = "exelde aynı olanları sil"; Cek(p, yol, n + "2arama");
            ara.Text = "listeden bilgi getir"; Cek(p, yol, n + "3formul");
            ((RadioButton)p.Pencere.FindName("En")).IsChecked = true; Cek(p, yol, n + "4ingilizce");
            ara.Text = "buzdolabı tamiri"; Cek(p, yol, n + "5yok");
            p.NotEkle("Deneme notu"); Cek(p, yol, n + "6not");
            Dogru(p.Veri.Kendi.Any(k => k.Baslik == "Deneme notu"), "not ekleme");
            ((RadioButton)p.Pencere.FindName("Tr")).IsChecked = true;
            // her konu hatasız açılmalı
            foreach (var k in Konular.Yukle()) p.Goster(k);
            p.Pencere.Close();
        }
    }

    static void Cek(AnaPencere p, string yol, string ad)
    {
        Bekle();
        var g = (FrameworkElement)p.Pencere.Content;
        var r = new RenderTargetBitmap((int)p.Pencere.ActualWidth, (int)p.Pencere.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        var d = new DrawingVisual();
        using (var c = d.RenderOpen()) c.DrawRectangle((Brush)p.Pencere.Resources["Zemin"], null, new Rect(0, 0, r.Width, r.Height));
        r.Render(d); r.Render(g);
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r));
        Directory.CreateDirectory(yol);
        using (var f = File.Create(Path.Combine(yol, ad + ".png"))) e.Save(f);
    }
}
