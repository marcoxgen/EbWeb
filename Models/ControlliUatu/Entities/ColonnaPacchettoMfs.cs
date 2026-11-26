namespace EbWeb.Models.ControlliUatu.Entities;

public class ColonnaPacchettoMfs
{
    public int IdColonna { get; set; }
    public int IdFoglio { get; set; }
    public int Ordine { get; set; }
    public string? Source { get; set; }
    public string? Target { get; set; }
    public bool IsChanged { get; set; }
    public string? SourceChange { get; set; }

    public FoglioPacchettoMfs Foglio { get; set; } = null!;
}