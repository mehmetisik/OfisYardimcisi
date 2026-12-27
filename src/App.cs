// Ana pencere ve program girişi
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

[assembly: AssemblyTitle("Ofis Yardımcısı")]
[assembly: AssemblyProduct("Ofis Yardımcısı")]
[assembly: AssemblyVersion("1.0.0.0")]

public static class Program
{
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);

    [STAThread]
    public static void Main()
    {
        bool ilk;
        using (new Mutex(true, "OfisYardimcisi.TekKopya", out ilk))
        {
            if (!ilk)
            {
                // Zaten açık: kısayola yeniden basılınca o pencere öne gelsin
                foreach (var p in Process.GetProcessesByName(Process.GetCurrentProcess().ProcessName))
                    if (p.MainWindowHandle != IntPtr.Zero)
                    {
                        if (IsIconic(p.MainWindowHandle)) ShowWindow(p.MainWindowHandle, 9);
                        SetForegroundWindow(p.MainWindowHandle);
                    }
                return;
            }
            var app = new Application();
            app.DispatcherUnhandledException += (s, e) =>
            {
                MessageBox.Show("Beklenmeyen bir sorun oldu:\n\n" + e.Exception.Message, "Ofis Yardımcısı", MessageBoxButton.OK, MessageBoxImage.Warning);
                e.Handled = true;
            };
            app.Run(new AnaPencere().Pencere);
        }
    }
}

public class AnaPencere
{
    public readonly Window Pencere;
    public readonly Veri Veri = Veri.Oku();
    readonly List<Konu> konular = Konular.Yukle();
    readonly TextBox ara;
    readonly ListBox liste;
    readonly StackPanel ayrinti;
    readonly DispatcherTimer kayit = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
    string kategori;    // "E|Tarih ve saat" gibi, boşsa süzülmez
    Konu acik;

    T Bul<T>(string ad) where T : class { return Pencere.FindName(ad) as T; }

    public AnaPencere() : this(null) { }

    public AnaPencere(bool? koyu)
    {
        using (var s = Kaynak("pencere.xaml")) Pencere = (Window)XamlReader.Load(s);
        using (var s = Kaynak("simge.ico")) Pencere.Icon = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        Renkler(koyu ?? KoyuMu());
        Pencere.Width = Math.Max(760, Math.Min(Veri.En, SystemParameters.WorkArea.Width));
        Pencere.Height = Math.Max(480, Math.Min(Veri.Boy, SystemParameters.WorkArea.Height));
        foreach (var k in konular) k.Hazirla(NotuAl(k));
        foreach (var k in Veri.Kendi) k.Hazirla(null);

        ara = Bul<TextBox>("Ara"); liste = Bul<ListBox>("Liste"); ayrinti = Bul<StackPanel>("Ayrinti");
        ara.TextChanged += (s, e) =>
        {
            Bul<TextBlock>("Ipucu").Visibility = ara.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            Bul<Button>("Sil").Visibility = ara.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            if (ara.Text.Length > 0) kategori = null;
            Listele();
        };
        Bul<Button>("Sil").Click += (s, e) => AnaSayfa();
        Bul<Button>("Kategoriler").Click += (s, e) => AnaSayfa();
        Bul<Button>("YeniNot").Click += (s, e) => NotEkle(ara.Text.Trim());
        foreach (var ad in new[] { "Tumu", "Excel", "Word", "Favori", "Notlar" })
            Bul<RadioButton>(ad).Checked += (s, e) => { kategori = null; Listele(); };
        liste.SelectionChanged += (s, e) => { var k = liste.SelectedItem as Konu; if (k != null && k != acik) Goster(k); };
        Pencere.PreviewKeyDown += Tus;

        Bul<RadioButton>(Veri.Ingilizce ? "En" : "Tr").IsChecked = true;
        Bul<RadioButton>("En").Checked += (s, e) => DilSec(true);
        Bul<RadioButton>("Tr").Checked += (s, e) => DilSec(false);
        var ustte = Bul<CheckBox>("Ustte");
        ustte.IsChecked = Pencere.Topmost = Veri.Ustte;
        RoutedEventHandler ustteDegisti = (s, e) => { Pencere.Topmost = Veri.Ustte = ustte.IsChecked == true; Kaydet(); };
        ustte.Checked += ustteDegisti; ustte.Unchecked += ustteDegisti;
        var kis = Bul<CheckBox>("Kisayol");
        kis.IsChecked = Kisayol.Var;
        RoutedEventHandler kisDegisti = (s, e) =>
        {
            if ((kis.IsChecked == true) == Kisayol.Var) return;
            try { if (kis.IsChecked == true) Kisayol.Ekle(); else Kisayol.Kaldir(); }
            catch (Exception x) { MessageBox.Show(Pencere, "Kısayol ayarlanamadı: " + x.Message, "Ofis Yardımcısı"); }
            kis.IsChecked = Kisayol.Var;
        };
        kis.Checked += kisDegisti; kis.Unchecked += kisDegisti;
        kayit.Tick += (s, e) => Kaydet();
        Pencere.Closing += (s, e) =>
        {
            if (Pencere.WindowState == WindowState.Normal) { Veri.En = Pencere.ActualWidth; Veri.Boy = Pencere.ActualHeight; }
            Kaydet();
        };
        Pencere.Loaded += (s, e) => ara.Focus();
        Listele();
    }

    static Stream Kaynak(string ad) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(ad); }
    string NotuAl(Konu k) { string n; return Veri.Notlar.TryGetValue(k.Kimlik, out n) ? n : ""; }

    void Kaydet()
    {
        kayit.Stop();
        try { Veri.Yaz(); }
        catch (Exception x) { MessageBox.Show("Notlarınız kaydedilemedi: " + x.Message, "Ofis Yardımcısı", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    static bool KoyuMu()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            return k != null && Equals(k.GetValue("AppsUseLightTheme"), 0);
    }

    void Renkler(bool koyu)
    {
        var r = koyu
            ? "Zemin=#1B1E1D Panel=#232726 Kutu=#2C3130 Yazi=#ECEFED Soluk=#A3ADA8 Cizgi=#424A47 Vurgu=#3FB57C VurguYazi=#0C1F15 Secili=#28453A Uyari=#3A3220 UyariYazi=#EBCB85"
            : "Zemin=#F3F5F4 Panel=#FFFFFF Kutu=#FFFFFF Yazi=#1D2421 Soluk=#5C6863 Cizgi=#CDD5D1 Vurgu=#187A4A VurguYazi=#FFFFFF Secili=#D3EADF Uyari=#FFF5DC UyariYazi=#6B4E09";
        foreach (var p in r.Split(' ').Select(x => x.Split('=')))
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(p[1]));
            b.Freeze();
            Pencere.Resources[p[0]] = b;
        }
    }

    void Tus(object s, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            if (ara.Text.Length > 0 || kategori != null || acik != null) AnaSayfa(); else Pencere.WindowState = WindowState.Minimized;
            e.Handled = true;
        }
        else if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) { ara.Focus(); ara.SelectAll(); e.Handled = true; }
        else if (ara.IsKeyboardFocused && (e.Key == Key.Down || e.Key == Key.Up) && liste.Items.Count > 0)
        {
            int i = liste.SelectedIndex + (e.Key == Key.Down ? 1 : -1);
            liste.SelectedIndex = Math.Max(0, Math.Min(liste.Items.Count - 1, i));
            liste.ScrollIntoView(liste.SelectedItem);
            e.Handled = true;
        }
    }

    void DilSec(bool en) { Veri.Ingilizce = en; Kaydet(); if (acik != null) Goster(acik); }

    void AnaSayfa()
    {
        kategori = null; acik = null;
        Bul<RadioButton>("Tumu").IsChecked = true;
        if (ara.Text.Length > 0) ara.Text = ""; else Listele();
        ara.Focus();
    }

    // ---- Liste ----
    IEnumerable<Konu> Suzulen()
    {
        var hepsi = konular.Concat(Veri.Kendi);
        if (Bul<RadioButton>("Excel").IsChecked == true) hepsi = hepsi.Where(k => k.Program == "E");
        else if (Bul<RadioButton>("Word").IsChecked == true) hepsi = hepsi.Where(k => k.Program == "W");
        else if (Bul<RadioButton>("Favori").IsChecked == true) hepsi = hepsi.Where(k => Veri.Favoriler.Contains(k.Kimlik));
        else if (Bul<RadioButton>("Notlar").IsChecked == true) hepsi = hepsi.Where(k => k.Program == "N" || NotuAl(k).Trim().Length > 0);
        if (kategori != null) hepsi = hepsi.Where(k => k.Program + "|" + k.Kategori == kategori);
        return hepsi;
    }

    void Listele()
    {
        var sorgu = ara.Text.Trim();
        var l = Arama.Bul(Suzulen().ToList(), sorgu);
        acik = null;
        liste.ItemsSource = l;
        if (l.Count > 0) liste.ScrollIntoView(l[0]);
        Bul<TextBlock>("Sayi").Text = kategori != null ? kategori.Substring(2) + " · " + l.Count + " konu" : sorgu.Length > 0 ? l.Count + " sonuç" : l.Count + " konu";
        if (sorgu.Length > 0 && l.Count == 0) Bulunamadi(sorgu);
        else if (sorgu.Length > 0 || kategori != null) liste.SelectedIndex = 0;
        else Karsilama(l.Count == 0);
    }

    // ---- Sağ taraf ----
    TextBlock Yazi(string metin, double boy, string renk, Thickness bosluk, bool kalin = false)
    {
        var t = new TextBlock { Text = metin, FontSize = boy, TextWrapping = TextWrapping.Wrap, Margin = bosluk, LineHeight = Math.Round(boy * 1.45) };
        if (kalin) t.FontWeight = FontWeights.SemiBold;
        t.SetResourceReference(TextBlock.ForegroundProperty, renk);
        return t;
    }

    void Temizle() { ayrinti.Children.Clear(); Bul<ScrollViewer>("Kaydir").ScrollToTop(); }
    void Bolum(string ad) { ayrinti.Children.Add(Yazi(ad, 13, "Soluk", new Thickness(0, 18, 0, 6), true)); }

    void Karsilama(bool bosListe)
    {
        Temizle();
        if (Bul<RadioButton>("Favori").IsChecked == true && bosListe)
        {
            ayrinti.Children.Add(Yazi("Henüz favoriniz yok", 20, "Yazi", new Thickness(0, 0, 0, 6), true));
            ayrinti.Children.Add(Yazi("Bir konuyu açıp sağ üstündeki yıldıza basın, burada durur.", 14, "Soluk", new Thickness(0)));
            return;
        }
        if (Bul<RadioButton>("Notlar").IsChecked == true && bosListe)
        {
            ayrinti.Children.Add(Yazi("Henüz notunuz yok", 20, "Yazi", new Thickness(0, 0, 0, 6), true));
            ayrinti.Children.Add(Yazi("\"+ Yeni not\" ile kendi bilginizi ekleyin. Her konunun altına da not yazabilirsiniz. Notlarınız aramada çıkar.", 14, "Soluk", new Thickness(0)));
            return;
        }
        ayrinti.Children.Add(Yazi("Yukarıya kendi cümlenizle yazın", 20, "Yazi", new Thickness(0, 0, 0, 4), true));
        ayrinti.Children.Add(Yazi("Yanlış yazsanız da bulur. Şunları deneyebilirsiniz:", 14, "Soluk", new Thickness(0, 0, 0, 8)));
        var w = new WrapPanel();
        foreach (var o in new[] { "aynı olanları sil", "şarta göre topla", "tek sayfaya sığdır", "başlık kaybolmasın", "word sayfa numarası", "#YOK" })
        {
            var metin = o;
            w.Children.Add(Dugme(metin, () => { ara.Text = metin; ara.CaretIndex = metin.Length; ara.Focus(); }));
        }
        ayrinti.Children.Add(w);
        foreach (var g in Suzulen().Where(k => k.Program != "N").GroupBy(k => k.Program))
        {
            Bolum(g.Key == "E" ? "Excel konuları" : "Word konuları");
            w = new WrapPanel();
            foreach (var kat in g.GroupBy(k => k.Kategori))
            {
                var anahtar = g.Key + "|" + kat.Key;
                w.Children.Add(Dugme(kat.Key + "  " + kat.Count(), () => { kategori = anahtar; if (ara.Text.Length > 0) ara.Text = ""; else Listele(); }));
            }
            ayrinti.Children.Add(w);
        }
    }

    Button Dugme(string yazi, Action is_)
    {
        var b = new Button { Content = yazi, Margin = new Thickness(0, 0, 6, 6) };
        b.Click += (s, e) => is_();
        return b;
    }

    void Bulunamadi(string sorgu)
    {
        Temizle();
        ayrinti.Children.Add(Yazi("Bu konu arşivde yok", 20, "Yazi", new Thickness(0, 0, 0, 6), true));
        ayrinti.Children.Add(Yazi("Daha az ve daha basit kelimelerle deneyin ya da internette arayın. Cevabı bulunca not olarak ekleyin, bir dahaki sefere burada çıkar.", 14, "Soluk", new Thickness(0, 0, 0, 12)));
        var w = new WrapPanel();
        w.Children.Add(Dugme("İnternette ara", () => InternetteAra(sorgu)));
        w.Children.Add(Dugme("Not olarak ekle", () => NotEkle(sorgu)));
        if (Bul<RadioButton>("Tumu").IsChecked != true) w.Children.Add(Dugme("Bütün konularda ara", () => Bul<RadioButton>("Tumu").IsChecked = true));
        ayrinti.Children.Add(w);
    }

    void InternetteAra(string s)
    {
        var k = Arama.Sade(s);
        if (!k.Contains("exc") && !k.Contains("word")) s = (Bul<RadioButton>("Word").IsChecked == true ? "Word " : "Excel ") + s;
        try { Process.Start("https://www.google.com/search?q=" + Uri.EscapeDataString(s)); }
        catch (Exception x) { MessageBox.Show(Pencere, "Tarayıcı açılamadı: " + x.Message, "Ofis Yardımcısı"); }
    }

    public void Goster(Konu k)
    {
        acik = k;
        Temizle();
        if (k.Program == "N") { NotGoster(k); return; }
        Func<string, string> c = s => k.Program == "E" && Veri.Ingilizce ? Dil.IngilizceMetin(s) : s;

        var ust = new DockPanel();
        var yildiz = new Button { FontSize = 17, Padding = new Thickness(9, 2, 9, 4), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(12, 0, 0, 0) };
        Action ciz = () =>
        {
            bool f = Veri.Favoriler.Contains(k.Kimlik);
            yildiz.Content = f ? "★" : "☆";
            yildiz.ToolTip = f ? "Favorilerden çıkar" : "Favorilere ekle";
            yildiz.SetResourceReference(Control.ForegroundProperty, f ? "Vurgu" : "Soluk");
        };
        ciz();
        yildiz.Click += (s, e) => { if (!Veri.Favoriler.Remove(k.Kimlik)) Veri.Favoriler.Add(k.Kimlik); ciz(); Kaydet(); };
        DockPanel.SetDock(yildiz, Dock.Right);
        ust.Children.Add(yildiz);
        var b = new StackPanel();
        b.Children.Add(Yazi(k.AltYazi, 12, "Soluk", new Thickness(0)));
        b.Children.Add(Yazi(k.Baslik, 20, "Yazi", new Thickness(0, 2, 0, 0), true));
        ust.Children.Add(b);
        ayrinti.Children.Add(ust);

        if (k.Yol != null)
        {
            Bolum("Nerede?");
            var yol = Veri.Ingilizce && k.YolEn != null ? k.YolEn : k.Yol;
            var kutu = new Border { CornerRadius = new CornerRadius(6), Padding = new Thickness(12, 8, 12, 8), HorizontalAlignment = HorizontalAlignment.Left };
            kutu.SetResourceReference(Border.BackgroundProperty, "Secili");
            kutu.Child = Yazi(yol.Replace("→", " → ").Replace("  ", " "), 15, "Yazi", new Thickness(0), true);
            ayrinti.Children.Add(kutu);
        }
        if (k.Adimlar.Count > 0)
        {
            bool liste_ = k.Kategori == "Kısayollar";
            Bolum(liste_ ? "Tuşlar" : "Adım adım");
            for (int i = 0; i < k.Adimlar.Count; i++)
            {
                var d = new DockPanel { Margin = new Thickness(0, 0, 0, 5) };
                var no = Yazi(liste_ || k.Adimlar.Count == 1 ? "•" : (i + 1) + ".", 14, "Vurgu", new Thickness(0), true);
                no.Width = 24;
                d.Children.Add(no);
                d.Children.Add(Yazi(c(k.Adimlar[i]), 14, "Yazi", new Thickness(0)));
                ayrinti.Children.Add(d);
            }
        }
        if (k.Formuller.Count > 0)
        {
            Bolum(k.Formuller.Any(f => f.Kod.StartsWith("=")) ? "Hazır formüller" : "Kopyalanacaklar");
            foreach (var f in k.Formuller) FormulEkle(k.Program == "E" && Veri.Ingilizce ? Dil.Ingilizce(f.Kod) : f.Kod, c(f.Aciklama));
            if (k.Formuller.Any(f => f.Kod.StartsWith("=") && f.Kod.Contains("A2")))
                ayrinti.Children.Add(Yazi("A2, C100 gibi hücre adlarını kendi tablonuza göre değiştirin.", 12, "Soluk", new Thickness(0, 2, 0, 0)));
        }
        if (k.Ornekler.Count > 0) { Bolum("Örnek"); foreach (var o in k.Ornekler) ayrinti.Children.Add(Yazi(c(o), 14, "Yazi", new Thickness(0, 0, 0, 4))); }
        if (k.Dikkat.Count > 0)
        {
            var p = new StackPanel();
            p.Children.Add(Yazi("Dikkat", 13, "UyariYazi", new Thickness(0, 0, 0, 2), true));
            foreach (var o in k.Dikkat) p.Children.Add(Yazi(c(o), 14, "UyariYazi", new Thickness(0, 0, 0, 3)));
            var kutu = new Border { CornerRadius = new CornerRadius(6), Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(0, 18, 0, 0), Child = p };
            kutu.SetResourceReference(Border.BackgroundProperty, "Uyari");
            ayrinti.Children.Add(kutu);
        }
        Bolum("Notum");
        var not = new TextBox { Text = NotuAl(k), AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 54, ToolTip = "Yazdığınız kendiliğinden kaydedilir ve aramada çıkar." };
        not.TextChanged += (s, e) => { Veri.Notlar[k.Kimlik] = not.Text; k.Hazirla(not.Text); kayit.Stop(); kayit.Start(); };
        ayrinti.Children.Add(not);
    }

    void FormulEkle(string kod, string aciklama)
    {
        var p = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
        p.Children.Add(Yazi(aciklama, 14, "Yazi", new Thickness(0, 0, 0, 3)));
        var d = new DockPanel();
        var dugme = new Button { Content = "Kopyala", Width = 96, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Top };
        dugme.Click += (s, e) =>
        {
            dugme.Content = Kopyala(kod) ? "Kopyalandı" : "Olmadı, tekrar";
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
            t.Tick += (s2, e2) => { t.Stop(); dugme.Content = "Kopyala"; };
            t.Start();
        };
        DockPanel.SetDock(dugme, Dock.Right);
        d.Children.Add(dugme);
        d.Children.Add(new TextBox { Text = kod, IsReadOnly = true, FontFamily = new FontFamily("Consolas"), FontSize = 14, TextWrapping = TextWrapping.Wrap, MaxHeight = 220, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        p.Children.Add(d);
        ayrinti.Children.Add(p);
    }

    static bool Kopyala(string s)
    {
        // Pano o an başka programca kullanılıyor olabilir
        for (int i = 0; i < 5; i++)
        {
            try { Clipboard.SetDataObject(s, true); return true; }
            catch (COMException) { Thread.Sleep(40); }
        }
        return false;
    }

    // ---- Kullanıcının kendi notları ----
    public void NotEkle(string baslik)
    {
        var k = Veri.YeniNot(null, baslik.Length > 0 ? baslik : "Yeni not", "");
        k.Hazirla(null);
        Veri.Kendi.Insert(0, k);
        Kaydet();
        kategori = null;
        if (ara.Text.Length > 0) ara.Text = "";
        Bul<RadioButton>("Notlar").IsChecked = true;
        Listele();
        liste.SelectedItem = k;
        var kutu = ayrinti.Children.OfType<TextBox>().FirstOrDefault();
        if (kutu != null) { kutu.Focus(); kutu.SelectAll(); }
    }

    void NotGoster(Konu k)
    {
        ayrinti.Children.Add(Yazi("Başlık", 13, "Soluk", new Thickness(0, 0, 0, 6), true));
        var b = new TextBox { Text = k.Baslik, FontSize = 17 };
        ayrinti.Children.Add(b);
        Bolum("Not");
        var m = new TextBox { Text = k.Metin, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 220 };
        ayrinti.Children.Add(m);
        TextChangedEventHandler degisti = (s, e) => { k.Baslik = b.Text; k.Metin = m.Text; k.Hazirla(null); kayit.Stop(); kayit.Start(); };
        b.TextChanged += degisti; m.TextChanged += degisti;
        b.LostFocus += (s, e) => liste.Items.Refresh();
        ayrinti.Children.Add(Yazi("Kendiliğinden kaydedilir.", 12, "Soluk", new Thickness(0, 4, 0, 10)));
        var sil = Dugme("Bu notu sil", () =>
        {
            if (MessageBox.Show(Pencere, "\"" + k.Baslik + "\" notu silinsin mi?", "Ofis Yardımcısı", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            Veri.Kendi.Remove(k); Veri.Favoriler.Remove(k.Kimlik); Kaydet(); Listele();
        });
        sil.HorizontalAlignment = HorizontalAlignment.Left;
        ayrinti.Children.Add(sil);
    }
}

// Başlat menüsündeki .lnk dosyasına tuş atanır. Program kapalıyken de çalışır, arka planda bir şey durmaz.
public static class Kisayol
{
    static string Yol { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Ofis Yardımcısı.lnk"); } }
    public static bool Var { get { return File.Exists(Yol); } }
    public static void Kaldir() { File.Delete(Yol); }
    public static void Ekle()
    {
        dynamic kabuk = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic l = kabuk.CreateShortcut(Yol);
        l.TargetPath = Process.GetCurrentProcess().MainModule.FileName;
        l.Hotkey = "Ctrl+Alt+Y";
        l.Save();
    }
}
