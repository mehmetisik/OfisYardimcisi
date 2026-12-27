// Kullanıcının ayarları, favorileri ve notları: %APPDATA%\OfisYardimcisi\veri.xml
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

public class Veri
{
    public bool Ingilizce, Ustte;
    public double En = 1000, Boy = 680;
    public HashSet<string> Favoriler = new HashSet<string>();
    public Dictionary<string, string> Notlar = new Dictionary<string, string>();
    public List<Konu> Kendi = new List<Konu>();

    static string Klasor
    {
        get
        {
            var t = Environment.GetEnvironmentVariable("OFISYARDIMCISI_VERI");   // testler gerçek veriye dokunmasın
            return string.IsNullOrEmpty(t) ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OfisYardimcisi") : t;
        }
    }
    static string Dosya { get { return Path.Combine(Klasor, "veri.xml"); } }

    public static Veri Oku()
    {
        var v = new Veri();
        if (!File.Exists(Dosya)) return v;
        try
        {
            var x = XElement.Load(Dosya);
            v.Ingilizce = (bool?)x.Attribute("ingilizce") ?? false;
            v.Ustte = (bool?)x.Attribute("ustte") ?? false;
            v.En = (double?)x.Attribute("en") ?? v.En;
            v.Boy = (double?)x.Attribute("boy") ?? v.Boy;
            foreach (var f in x.Elements("favori")) v.Favoriler.Add(f.Value);
            foreach (var n in x.Elements("not")) v.Notlar[(string)n.Attribute("konu")] = n.Value.Replace("\r", "").Replace("\n", "\r\n");
            foreach (var n in x.Elements("kendi"))
                v.Kendi.Add(YeniNot((string)n.Attribute("kimlik"), (string)n.Attribute("baslik"), n.Value.Replace("\r", "").Replace("\n", "\r\n")));
            return v;
        }
        catch (Exception)
        {
            // Bozuk dosyanın üstüne yazma, kenara koy
            try { File.Copy(Dosya, Dosya + ".bozuk-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), true); } catch (IOException) { }
            return new Veri();
        }
    }

    public static Konu YeniNot(string kimlik, string baslik, string metin)
    {
        return new Konu { Program = "N", Kategori = "Notlarım", Kimlik = kimlik ?? "N:" + Guid.NewGuid().ToString("N"), Baslik = baslik ?? "", Metin = metin ?? "" };
    }

    public void Yaz()
    {
        var x = new XElement("veri", new XAttribute("ingilizce", Ingilizce), new XAttribute("ustte", Ustte), new XAttribute("en", En), new XAttribute("boy", Boy),
            Favoriler.Select(f => new XElement("favori", f)),
            Notlar.Where(n => n.Value.Trim().Length > 0).Select(n => new XElement("not", new XAttribute("konu", n.Key), Temiz(n.Value))),
            Kendi.Select(k => new XElement("kendi", new XAttribute("kimlik", k.Kimlik), new XAttribute("baslik", Temiz(k.Baslik)), Temiz(k.Metin))));
        Directory.CreateDirectory(Klasor);
        var gecici = Dosya + ".yeni";
        x.Save(gecici);
        if (File.Exists(Dosya)) File.Replace(gecici, Dosya, Dosya + ".onceki"); else File.Move(gecici, Dosya);
    }

    // Yapıştırılan yazıda XML'in kabul etmediği karakterler olabilir
    static string Temiz(string s) { return new string(s.Where(c => c >= ' ' && c != '\uFFFE' && c != '\uFFFF' && !char.IsSurrogate(c) || c == '\n' || c == '\r' || c == '\t').ToArray()); }
}
