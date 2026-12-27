namespace Quality.Application.Production;

public record LogQuery(DateOnly? From, DateOnly? To, string? Q, string? Code, string? Shift,
    string? Machine, string? Status, string? Defect, string? Line);
public record FactoryRow(string Serial, string Product, int? Photo, Guid? ImageKey, string Code, string Line,
    string Machine,string Employee,string Shift,DateOnly Day,DateTime Time,string Status,string[] Defects,
    int Sequence,string? Action,string Area,string Lot,string? Fabric=null,
    string? Color=null,long? UploadJob=null,string? UploadRegions=null);

public record FactoryLog(string Section, LogQuery Query, DateOnly From, DateOnly To, FactoryRow[] Rows,
    string[] Orders,string[] Machines,string[] Lines,string[] Defects)
{
    public bool Quality => Section=="quality";
    public bool Reports => Section=="reports";
    public bool Filtered => new[]{Query.Q,Query.Code,Query.Shift,Query.Machine,Query.Status,Query.Defect,Query.Line}
        .Any(x=>!string.IsNullOrWhiteSpace(x));
}
