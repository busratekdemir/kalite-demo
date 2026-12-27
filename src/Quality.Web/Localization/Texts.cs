using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Quality.Web.Localization;

/// <summary>Arayüz Türkçe yazılır, Türkçe metin aynı zamanda çeviri anahtarıdır. İngilizce karşılıklar en.json içinde.</summary>
public static partial class Texts
{
    public static readonly CultureInfo Turkish=CultureInfo.GetCultureInfo("tr-TR"), British=CultureInfo.GetCultureInfo("en-GB");
    private static readonly Dictionary<string,string> Words=Load();

    // site.js ve calendar.js içinde kullanılan metinler.
    private static readonly string[] Script=["Kontrol görüntüsü","Temsilî kusur örneği","Kusur maskesi","Kusurlu bölgeyi göster",
        "Kumaşa dön","İşareti gizle","Tarih","Hat ve operatör","Parti","Kontrol alanı","Kontrol sırası","Düzeltme","Görsel yok",
        "Görsel seçin","En fazla 5 MB büyüklüğünde bir JPEG, PNG veya WebP seçin.","Seçilen fotoğraf","Görsel okunamadı.",
        "Tarih seç","Kapat","Önceki ay","Sonraki ay","Ay","Yıl","Uygula","Sıfırla","Vazgeç","set","{0} dosya seçildi"];

    public static bool English => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en";
    public static string Language => English ? "en" : "tr";
    public static bool Known(string text) => Words.ContainsKey(text);

    /// <summary>Arayüz metni. Değişkenler {0} biçiminde verilir.</summary>
    public static string T(string text,params object?[] values)
    {
        var format=English ? Words.GetValueOrDefault(text,text) : text;
        return values.Length==0 ? format : string.Format(CultureInfo.CurrentCulture,format,values);
    }

    /// <summary>Veritabanından gelen değer. Kayıt Türkçe kalır, bilinen parçalar ekranda çevrilir.</summary>
    public static string D(string? value)
    {
        if(!English || string.IsNullOrEmpty(value)) return value??"";
        if(Words.TryGetValue(value,out var known)) return known;
        foreach(var separator in new[]{" · ",", "})
            if(value.Contains(separator)) return string.Join(separator,value.Split(separator).Select(D));
        return LineName().Replace(value,"Line $1");
    }

    public static string Json() => JsonSerializer.Serialize(English ? Script.ToDictionary(x=>x,x=>T(x)) : []);

    [GeneratedRegex(@"^Hat (\d+)$")]
    private static partial Regex LineName();

    private static Dictionary<string,string> Load()
    {
        using var stream=typeof(Texts).Assembly.GetManifestResourceStream("en.json")
            ?? throw new InvalidOperationException("İngilizce sözlük bulunamadı.");
        return JsonSerializer.Deserialize<Dictionary<string,string>>(stream)!;
    }
}
