namespace Quality.Domain.Production;

public static class WorkState
{
    public const string Queued="Bekliyor", Active="Çalışıyor", Break="Molada", Paused="Duraklatıldı";
    public static readonly string[] Options=[Queued,Active,Break,Paused];
    public static bool NeedsReason(string state) => state is Break or Paused;
    public static string Tone(string state) => state switch
    {
        Active=>"running", Break=>"break", Paused=>"stopped", "Tamamlandı"=>"complete", _=>"idle"
    };
}
