using System.Collections;
using System.Collections.Specialized;
using System.Windows.Media;
using ReliosAra.Cekirdek;

namespace ReliosAra.Arayuz;

/// <summary>Bir sonuç satırı (yalnızca ekranda görünen satırlar için oluşturulur).</summary>
public sealed class SonucSatiri
{
    internal SonucSatiri(int sira, int no, string ad, string klasor, string boyut, string tarih, ImageSource? simge, bool klasorMu)
    {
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

    /// <summary>Tam yol (kökte diskin kendisi: "C:\\").</summary>
    public string Yol => Klasor.Length == 0 ? Ad : Klasor.EndsWith("\\", StringComparison.Ordinal) ? Klasor + Ad : Klasor + "\\" + Ad;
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

    public int[] Sonuclar => _sonuc;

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

        var d = _d!;
        var i = _sonuc[sira];
        var klasor = d.Klasor(i);
        var ad = d.Ad(i);
        var boyut = klasor ? (d.Toplam[i] > 0 ? Bicim.Boyut(d.Toplam[i]) : "") : Bicim.Boyut(d.Boyut[i]);
        s = new SonucSatiri(sira, i, d.Ust[i] < 0 ? ad + "\\" : ad, d.KlasorYolu(i), boyut, Bicim.Tarih(d.Zaman[i]), Kabuk.Simge(ad, klasor), klasor);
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

    public int IndexOf(object? value) => value is SonucSatiri s && s.Sira < _sonuc.Length && _onbellek.TryGetValue(s.Sira, out var o) && ReferenceEquals(o, s) ? s.Sira : -1;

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
