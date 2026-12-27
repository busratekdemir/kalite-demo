namespace Quality.Application.Production;

/// <summary>Pulak Deb Roy, Fabric defect detection P3 v1, CC BY 4.0. Kutular oransal x1, y1, x2, y2.</summary>
public sealed record BoxedSample(int Id,string Color,string Defect,string File,double[][] Boxes);

/// <summary>Ürün kumaşını aynı kumaştan gerçek WFDD kusur karelerine bağlar.</summary>
public static class FabricSamples
{
    public const string Grey="Gri dokuma", Yellow="Sarı dokuma";

    // Gri grupta tür klasör adından gelir. Sarı grupta tek "defect" klasörü var,
    // tür seçimi bu proje için gözle yapıldı ve veri setinin etiketi değildir.
    private static readonly Dictionary<(string Fabric,string Defect),(string Group,string Folder,int[] Images)> Map=new()
    {
        [(Grey,"Leke")]=("grey","contaminated",[..Enumerable.Range(1,20)]),
        [(Grey,"Dokuma hatası")]=("grey","line",[..Enumerable.Range(1,9)]),
        [(Grey,"İplik hatası")]=("grey","string",[..Enumerable.Range(1,16)]),
        [(Yellow,"Leke")]=("yellow","defect",[12,34,39,52,93]),
        [(Yellow,"Dokuma hatası")]=("yellow","defect",[2,5,10,16,61]),
        [(Yellow,"İplik hatası")]=("yellow","defect",[4,31,35,37,84,88])
    };

    // Seçili kutulu kareler düz kumaş. Belirgin deseni veya dokusu olan ürünlerde kullanılmaz.
    private static readonly string[] Patterns=["desen","ekose","kareli","çizgi","kadife","fitil","denim","jean","baskı","balıksırtı"];

    /// <summary>Kumaş, renk veya kusur eşleşmiyorsa null. Başka kumaştan örnek gösterilmez.</summary>
    public static (string Group,string Folder,int Image)? Find(string? fabric,string? color,string defect,long index) =>
        (fabric,color) is (Grey,"Açık gri") or (Yellow,"Sarı") && Map.TryGetValue((fabric,defect),out var s)
            ? (s.Group,s.Folder,s.Images[(int)(index%s.Images.Length)]) : null;

    /// <summary>Kutulu örnekte ürün rengi ve kusur türü eşleşmeli, ürün desensiz olmalı.</summary>
    public static BoxedSample? FindBoxed(IReadOnlyList<BoxedSample> all,string? color,string? fabric,string product,string defect,long index)
    {
        var text=(product+" "+fabric).ToLower(System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));
        if(string.IsNullOrWhiteSpace(fabric) || Patterns.Any(text.Contains)) return null;
        var key=color switch
        {
            "Antrasit" or "Koyu gri"=>"Koyu gri",
            "Haki" or "Zeytin"=>"Haki",
            "Açık bej" or "Taş" or "Bej"=>"Bej",
            _=>color
        };
        var matches=all.Where(s=>s.Color==key && s.Defect==defect).ToArray();
        return matches.Length==0 ? null : matches[(int)(index%matches.Length)];
    }

    public static bool Allowed(string group,string folder,int image) =>
        Map.Values.Any(s=>s.Group==group && s.Folder==folder && s.Images.Contains(image));
}
