using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Media;
using ReliosAra.Cekirdek;

namespace ReliosAra.Arayuz;

/// <summary>Bir sonuç satırı (yalnızca ekranda görünen satırlar için oluşturulur).</summary>
public sealed class SonucSatiri : INotifyPropertyChanged
{
    private string _not = "";

    internal SonucSatiri(int kusak, int sira, int no, string ad, string klasor, string boyut, string tarih, ImageSource? simge, bool klasorMu)
    {
        Kusak = kusak;
        Sira = sira;
        No = no;
        Ad = ad;
        Klasor = klasor;
        Boyut = boyut;
        Tarih = tarih;
        Simge = simge;
        KlasorMu = klasorMu;
    }

    public int Sira { get; }

    public int No { get; }

    public string Ad { get; }

    public string Klasor { get; }

    public string Boyut { get; }

    public string Tarih { get; }

    public ImageSource? Simge { get; }

    public bool KlasorMu { get; }

    /// <summary>
    /// Adın yanında soluk yazılan kısa not ("bulutta", kopyalarda "aynı içerik A"…); yoksa boş. Yazıldığı gibi gösterilir (başında
    /// ayırıcıyla).
    /// </summary>
    public string Not
    {
        get => _not;
        internal set
        {
            var yeni = string.IsNullOrEmpty(value) ? "" : "   · " + value;
            if (yeni != _not)
            {
                _not = yeni;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Not)));
            }
        }
    }

    /// <summary>Notun kendisi (ayırıcısız).</summary>
    internal string NotMetni => _not.Length == 0 ? "" : _not.Substring(5);

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Tam yol (kökte diskin kendisi: "C:\\").</summary>
    public string Yol => Klasor.Length == 0 ? Ad : Klasor.EndsWith("\\", StringComparison.Ordinal) ? Klasor + Ad : Klasor + "\\" + Ad;

    /// <summary>Listenin hangi dolumuna ait (liste her yenilendiğinde artar).</summary>
    internal int Kusak { get; }

    /// <summary>
    /// Aynı dolumda aynı sıradaki aynı öğe, aynı satırdır: satır önbelleği boşalıp satır yeniden oluşturulsa da (çok kaydırınca) liste onu
    /// seçili satır olarak tanır (yoksa vurgu kaybolur, Enter ise görünmeyen seçimi açardı).
    /// </summary>
    public override bool Equals(object? obj) => obj is SonucSatiri s && s.Kusak == Kusak && s.Sira == Sira && s.No == No;

    public override int GetHashCode() => unchecked((Kusak * 397) ^ (Sira * 31) ^ No);
}

/// <summary>
/// Sanal sonuç listesi: milyonlarca sonuç olsa da yalnızca görünen satırlar oluşturulur (liste kutusu sanallaştırır).
/// </summary>
internal sealed class SonucListesi : IList, INotifyCollectionChanged
{
    private readonly Dictionary<int, SonucSatiri> _onbellek = new();
    private Dizin? _d;
    private int[] _sonuc = Array.Empty<int>();
    private int _kusak;

    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    public Dizin? Dizin => _d;

    /// <summary>Şimdiye kadar oluşturulan satır sayısı (denetimler için: liste yenilenirken bütün satırlar oluşturulmamalı).</summary>
    internal long OlusturulanSatir { get; private set; }

    public int[] Sonuclar => _sonuc;

    /// <summary>Öğeye özel not (kopyalarda karşılaştırma sonucu); null: yalnızca öğenin kendi notu ("bulutta").</summary>
    internal Func<int, string?>? NotVerici { get; set; }

    /// <summary>Notu değişmiş olabilecek, oluşturulmuş satırların notları yeniden yazılır (liste yenilenmeden).</summary>
    public void NotlariYenile()
    {
        foreach (var s in _onbellek.Values)
        {
            s.Not = NotBul(s.No);
        }
    }

    private string NotBul(int i)
    {
        var d = _d;
        if (d is null || i < 0 || i >= d.Bayrak.Length)
        {
            return "";
        }

        return NotVerici?.Invoke(i) ?? ((d.Bayrak[i] & Dizin.BayrakBulut) != 0 ? "bulutta" : "");
    }

    public void Ayarla(Dizin? d, int[] sonuc)
    {
        _d = d;
        _sonuc = sonuc;
        _kusak++;
        _onbellek.Clear();
        CollectionChanged?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }

    public int Count => _sonuc.Length;

    public object this[int index]
    {
        get => Satir(index);
        set => throw new NotSupportedException();
    }

    public SonucSatiri Satir(int sira)
    {
        if (_onbellek.TryGetValue(sira, out var s))
        {
            return s;
        }

        OlusturulanSatir++;
        var d = _d!;
        var i = _sonuc[sira];
        var klasor = d.Klasor(i);
        var ad = d.Ad(i);
        var boyut = klasor ? (d.Toplam[i] > 0 ? Bicim.Boyut(d.Toplam[i]) : "") : Bicim.Boyut(d.Boyut[i]);
        s = new SonucSatiri(_kusak, sira, i, d.Ust[i] < 0 ? ad + "\\" : ad, d.KlasorYolu(i), boyut, Bicim.Tarih(d.Zaman[i]), Kabuk.Simge(ad, klasor), klasor);
        s.Not = NotBul(i);
        if (_onbellek.Count > 2000)
        {
            _onbellek.Clear();
        }

        _onbellek[sira] = s;
        return s;
    }

    public bool IsReadOnly => true;

    public bool IsFixedSize => true;

    public object SyncRoot => this;

    public bool IsSynchronized => false;

    public int IndexOf(object? value) => value is SonucSatiri s && s.Kusak == _kusak && s.Sira >= 0 && s.Sira < _sonuc.Length && _sonuc[s.Sira] == s.No ? s.Sira : -1;

    public bool Contains(object? value) => IndexOf(value) >= 0;

    public IEnumerator GetEnumerator()
    {
        for (var i = 0; i < _sonuc.Length; i++)
        {
            yield return Satir(i);
        }
    }

    public int Add(object? value) => throw new NotSupportedException();

    public void Clear() => throw new NotSupportedException();

    public void Insert(int index, object? value) => throw new NotSupportedException();

    public void Remove(object? value) => throw new NotSupportedException();

    public void RemoveAt(int index) => throw new NotSupportedException();

    public void CopyTo(Array array, int index)
    {
        for (var i = 0; i < _sonuc.Length; i++)
        {
            array.SetValue(Satir(i), index + i);
        }
    }
}
