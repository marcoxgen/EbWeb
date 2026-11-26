namespace EbWeb.Models.IndirizzarioNeb.Entities;

public class LegameAnagrafico
{
    public byte Stato_cod { get; set; }
    public string Collegamento_Cod { get; set; } = string.Empty;
    public int Nag_Principale { get; set; }
    public int Nag_Collegato { get; set; }

    public LegameCollegamentoCod Legame { get; set; } = null!;
}