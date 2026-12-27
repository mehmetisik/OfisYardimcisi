// Konu dosyalarını okuma, arama ve formül dili çevirisi. Arayüzden bağımsızdır (test\Test.cs bunu dener).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

public class Formul { public string Kod, Aciklama; }

public class Konu
{
    public string Program;      // "E" Excel, "W" Word, "N" kullanıcının notu
    public string Baslik { get; set; }   // ekrandaki liste buna bağlanır, property olmalı
    public string Kategori = "", Anahtar = "";
    public string Yol, YolEn;
    public List<string> Adimlar = new List<string>(), Ornekler = new List<string>(), Dikkat = new List<string>();
    public List<Formul> Formuller = new List<Formul>();
    public string Metin = "";   // yalnızca kullanıcının notunda
    public string Kimlik;       // favori ve notlar buna bağlıdır
    internal string[] wBaslik, wAnahtar, wKategori, wGovde;

    public string ProgramAdi { get { return Program == "E" ? "Excel" : Program == "W" ? "Word" : "Notum"; } }
    public string AltYazi { get { return Program == "N" ? "Kendi notum" : ProgramAdi + " · " + Kategori; } }

    public void Hazirla(string ekNot)
    {
        wBaslik = Arama.Kelimeler(Baslik);
        wAnahtar = Arama.Kelimeler(Anahtar);
        wKategori = Arama.Kelimeler(Kategori);
        var b = new StringBuilder();
        b.Append(Yol).Append(' ').Append(YolEn).Append(' ').Append(Metin).Append(' ').Append(ekNot).Append(' ');
        foreach (var s in Adimlar) b.Append(s).Append(' ');
        foreach (var s in Ornekler) b.Append(s).Append(' ');
        foreach (var s in Dikkat) b.Append(s).Append(' ');
        foreach (var f in Formuller)
        {
            if (f.Kod.Length < 200) b.Append(f.Kod).Append(' ').Append(Dil.Ingilizce(f.Kod)).Append(' ');
            b.Append(f.Aciklama).Append(' ');
        }
        wGovde = Arama.Kelimeler(b.ToString()).Distinct().ToArray();
    }
}

public static class Konular
{
    public static List<Konu> Yukle()
    {
        var l = new List<Konu>();
        foreach (var ad in new[] { "konular-excel.txt", "konular-word.txt" })
            using (var r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(ad), Encoding.UTF8))
                l.AddRange(Oku(r.ReadToEnd()));
        return l;
    }

    public static List<Konu> Oku(string metin)
    {
        var l = new List<Konu>();
        Konu k = null;
        foreach (var ham in metin.Split('\n'))
        {
            var s = ham.Trim();
            if (s.Length == 0 || s.StartsWith("//")) continue;
            if (s.Length < 3 || s[1] != ' ') throw new FormatException("Anlaşılmayan satır: " + s);
            var d = s.Substring(2).Trim();
            if (s[0] == '#')
            {
                var p = d.Split('|');
                if (p.Length != 4) throw new FormatException("Başlık 4 parça olmalı: " + s);
                k = new Konu { Program = p[0].Trim(), Kategori = p[1].Trim(), Baslik = p[2].Trim(), Anahtar = p[3].Trim() };
                k.Kimlik = k.Program + ":" + k.Baslik;
                l.Add(k);
                continue;
            }
            int i;
            switch (s[0])
            {
                case '>':
                    i = d.IndexOf("||");
                    k.Yol = i < 0 ? d : d.Substring(0, i).Trim();
                    k.YolEn = i < 0 ? null : d.Substring(i + 2).Trim();
                    break;
                case '-': k.Adimlar.Add(d); break;
                case '*': k.Ornekler.Add(d); break;
                case '!': k.Dikkat.Add(d); break;
                case '=':
                    i = d.LastIndexOf(" :: ");
                    if (i < 0) throw new FormatException("Formül açıklaması yok: " + s);
                    k.Formuller.Add(new Formul { Kod = d.Substring(0, i).Trim().Replace("\\n", "\r\n"), Aciklama = d.Substring(i + 4).Trim() });
                    break;
                default: throw new FormatException("Anlaşılmayan satır: " + s);
            }
        }
        return l;
    }
}

public static class Dil
{
    // Türkçe = İngilizce. Yeni formül kullanan konu eklenirse buraya da eklenmeli (test denetler).
    const string Liste = "TOPLA=SUM ORTALAMA=AVERAGE EĞERORTALAMA=AVERAGEIF MAK=MAX MİN=MIN BÜYÜK=LARGE KÜÇÜK=SMALL ÇOKEĞERMAK=MAXIFS " +
        "ETOPLA=SUMIF ÇOKETOPLA=SUMIFS BAĞ_DEĞ_DOLU_SAY=COUNTA BAĞ_DEĞ_SAY=COUNT BOŞLUKSAY=COUNTBLANK EĞERSAY=COUNTIF ÇOKEĞERSAY=COUNTIFS " +
        "EĞER=IF VE=AND YADA=OR ÇOKEĞER=IFS YUVARLA=ROUND YUKARIYUVARLA=ROUNDUP AŞAĞIYUVARLA=ROUNDDOWN KYUVARLA=MROUND TAMSAYI=INT " +
        "ALTTOPLAM=SUBTOTAL RANK.EŞİT=RANK.EQ DEVRESEL_ÖDEME=PMT TOPLA.ÇARPIM=SUMPRODUCT RASTGELEARADA=RANDBETWEEN DÜŞEYARA=VLOOKUP " +
        "EĞERHATA=IFERROR ÇAPRAZARA=XLOOKUP İNDİS=INDEX KAÇINCI=MATCH BENZERSİZ=UNIQUE FİLTRE=FILTER BUGÜN=TODAY ŞİMDİ=NOW ETARİHLİ=DATEDIF " +
        "SERİTARİH=EDATE SERİAY=EOMONTH TAMİŞGÜNÜ=NETWORKDAYS İŞGÜNÜ=WORKDAY GÜN=DAY AY=MONTH YIL=YEAR METNEÇEVİR=TEXT HAFTANINGÜNÜ=WEEKDAY " +
        "ISOHAFTASAY=ISOWEEKNUM TARİHSAYISI=DATEVALUE MOD=MOD SOLDAN=LEFT SAĞDAN=RIGHT PARÇAAL=MID BUL=FIND MBUL=SEARCH KIRP=TRIM " +
        "YERİNEKOY=SUBSTITUTE YİNELE=REPT METİNBİRLEŞTİR=TEXTJOIN BÜYÜKHARF=UPPER KÜÇÜKHARF=LOWER YAZIM.DÜZENİ=PROPER DAMGA=CHAR UZUNLUK=LEN " +
        "SAYIYAÇEVİR=VALUE ESAYIYSA=ISNUMBER DEVRİK_DÖNÜŞÜM=TRANSPOSE SATIR=ROW KÖPRÜ=HYPERLINK SUM=SUM YAZIYLA=YAZIYLA";

    public static readonly Dictionary<string, string> Sozluk = Liste.Split(' ').Select(x => x.Split('=')).ToDictionary(x => x[0], x => x[1]);
    public static readonly Regex Islev = new Regex(@"[A-ZÇĞİÖŞÜ][A-ZÇĞİÖŞÜ0-9_.]*(?=\()");
    static readonly Regex Mantik = new Regex(@"\b(DOĞRU|YANLIŞ)\b");
    static readonly string[,] Hatalar = { { "#YOK", "#N/A" }, { "#DEĞER!", "#VALUE!" }, { "#SAYI/0!", "#DIV/0!" }, { "#AD?", "#NAME?" }, { "#BAŞV!", "#REF!" }, { "#TAŞMA!", "#SPILL!" }, { "#SAYI!", "#NUM!" } };

    public static string Ingilizce(string s)
    {
        if (string.IsNullOrEmpty(s) || s.StartsWith("Function ")) return s;
        // Tırnak içindeki yazılara dokunma
        var p = s.Split('"');
        for (int i = 0; i < p.Length; i += 2)
        {
            p[i] = Islev.Replace(p[i], m => { string e; return Sozluk.TryGetValue(m.Value, out e) ? e : m.Value; });
            p[i] = Mantik.Replace(p[i], m => m.Value == "DOĞRU" ? "TRUE" : "FALSE");
        }
        return string.Join("\"", p);
    }

    public static string IngilizceMetin(string s)
    {
        s = Ingilizce(s);
        for (int i = 0; i < Hatalar.GetLength(0); i++) s = s.Replace(Hatalar[i, 0], Hatalar[i, 0] + " (" + Hatalar[i, 1] + ")");
        return s;
    }
}

public static class Arama
{
    static readonly HashSet<string> Bos = new HashSet<string>(("nasil yapilir yapilir yaparim yapiyorum yapabilirim yapacagim yapmak yapma yap olur ne nedir bir ve veya ile icin mi mu " +
        "bu su o nerede nereden istiyorum lazim gerek etme etmek edilir ederim olan de da ki the in to how excel exel eksel excell excelde exelde ekselde word worl vord wordde worlde").Split(' '));

    public static string Sade(string s)
    {
        var b = new StringBuilder(s.Length);
        foreach (var c in s)
        {
            switch (c)
            {
                case 'I': case 'ı': case 'İ': case 'î': case 'Î': b.Append('i'); break;
                case 'ş': case 'Ş': b.Append('s'); break;
                case 'ğ': case 'Ğ': b.Append('g'); break;
                case 'ü': case 'Ü': case 'û': b.Append('u'); break;
                case 'ö': case 'Ö': b.Append('o'); break;
                case 'ç': case 'Ç': b.Append('c'); break;
                case 'â': case 'Â': b.Append('a'); break;
                case '²': b.Append('2'); break;
                default:
                    if (char.IsLetterOrDigit(c)) b.Append(char.ToLowerInvariant(c));
                    else if (c == '#' || c == '_' || c == '\'' || c == '’') { if (c == '\'' || c == '’') b.Append(' '); else b.Append(c); }
                    else b.Append(' ');
                    break;
            }
        }
        return b.ToString();
    }

    public static string[] Kelimeler(string s)
    {
        return Sade(s ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.StartsWith("#") && x.Trim('#').Length > 0 ? x.Trim('#') : x).ToArray();
    }

    // 0..1 arası benzerlik: q aranan, w konudaki kelime
    public static double Benzer(string q, string w)
    {
        if (q == w) return 1;
        if (q.Length >= 2 && w.StartsWith(q, StringComparison.Ordinal)) return q.Length == 2 ? 0.55 : 0.85;
        if (w.Length >= 3 && q.StartsWith(w, StringComparison.Ordinal)) return w.Length == 3 ? 0.6 : 0.8;
        int o = 0, n = Math.Min(q.Length, w.Length);
        while (o < n && q[o] == w[o]) o++;
        if (o >= 4 && o >= n - 1) return 0.6;
        if (q.Length < 4 || w.Length < 4 || char.IsDigit(q[0])) return 0;
        int izin = n >= 7 ? 2 : 1;
        // Yarım yazılmış ve ek almış kelimeler için uzun olanın başıyla da karşılaştır
        int u = Uzaklik(q, w);
        if (w.Length > q.Length) u = Math.Min(u, Uzaklik(q, w.Substring(0, q.Length)));
        else if (q.Length > w.Length && w.Length >= 5) u = Math.Min(u, Uzaklik(q.Substring(0, w.Length), w));
        return u > izin ? 0 : u == 1 ? 0.5 : 0.35;
    }

    static int Uzaklik(string a, string b)
    {
        if (Math.Abs(a.Length - b.Length) > 2) return 9;
        var d = new int[a.Length + 1, b.Length + 1];
        for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (int j = 0; j <= b.Length; j++) d[0, j] = j;
        for (int i = 1; i <= a.Length; i++)
            for (int j = 1; j <= b.Length; j++)
            {
                int m = a[i - 1] == b[j - 1] ? 0 : 1;
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + m);
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1]) d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + 1);
            }
        return d[a.Length, b.Length];
    }

    // Uzun açıklamalarda uzaktan benzerlik yanlış sonuç getirir, yalnızca sağlam eşleşme sayılır
    static double Kesin(double b) { return b >= 0.8 ? b : 0; }

    static double EnIyi(string q, string[] l)
    {
        double e = 0;
        foreach (var w in l) { var b = Benzer(q, w); if (b > e) { e = b; if (e == 1) break; } }
        return e;
    }

    public static List<Konu> Bul(IList<Konu> konular, string sorgu)
    {
        var hepsi = Kelimeler(sorgu);
        bool excel = hepsi.Any(x => x.StartsWith("exc") || x.StartsWith("exe") || x.StartsWith("eks")), word = hepsi.Any(x => x.StartsWith("wor") || x.StartsWith("vord"));
        var q = hepsi.Where(x => !Bos.Contains(x)).Distinct().ToArray();
        if (q.Length == 0)
        {
            if (excel == word) return hepsi.Length == 0 ? konular.ToList() : new List<Konu>();
            return konular.Where(k => k.Program == (excel ? "E" : "W")).ToList();
        }
        var puan = new double[konular.Count, q.Length];
        var agirlik = new double[q.Length];
        for (int j = 0; j < q.Length; j++)
        {
            int gecen = 0;
            for (int i = 0; i < konular.Count; i++)
            {
                var k = konular[i];
                double p = Math.Max(Math.Max(10 * EnIyi(q[j], k.wBaslik), 8 * EnIyi(q[j], k.wAnahtar)), Math.Max(3 * EnIyi(q[j], k.wKategori), 2.5 * Kesin(EnIyi(q[j], k.wGovde))));
                puan[i, j] = p;
                if (p >= 4) gecen++;
            }
            agirlik[j] = Math.Log(1 + (double)konular.Count / (1 + gecen));   // seyrek kelime daha belirleyici
        }
        var tam = Sade(sorgu).Trim();
        var sonuc = new List<KeyValuePair<Konu, double>>();
        for (int i = 0; i < konular.Count; i++)
        {
            double t = 0, a = 0, bulunan = 0;
            for (int j = 0; j < q.Length; j++) { t += puan[i, j] * agirlik[j]; a += agirlik[j]; if (puan[i, j] > 0) bulunan += agirlik[j]; }
            if (bulunan < a * 0.5) continue;
            t = t / a * (0.4 + 0.6 * bulunan / a);
            if (q.Length > 1 && (Sade(konular[i].Baslik).Contains(tam) || Sade(konular[i].Anahtar).Contains(tam))) t += 3;
            if (excel && !word && konular[i].Program == "E" || word && !excel && konular[i].Program == "W") t *= 1.4;
            if (t >= 1) sonuc.Add(new KeyValuePair<Konu, double>(konular[i], t));
        }
        if (sonuc.Count == 0) return new List<Konu>();
        double enCok = sonuc.Max(x => x.Value);
        return sonuc.Where(x => x.Value >= enCok * 0.45).OrderByDescending(x => x.Value).Take(30).Select(x => x.Key).ToList();
    }
}
