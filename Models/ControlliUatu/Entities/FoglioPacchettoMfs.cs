namespace EbWeb.Models.ControlliUatu.Entities;

public class FoglioPacchettoMfs
{
    public int IdFoglio { get; set; }
    public int IdPacchetto { get; set; }

    public string? NomeFoglio { get; set; }
    public string? TabellaInput { get; set; }
    public bool? IsChanged { get; set; }
    public string? NomeFoglioChange { get; set; }
    public int RigaHeader { get; set; }

    public PacchettoMfs Pacchetto { get; set; } = null!;
    public ICollection<ColonnaPacchettoMfs> Colonne { get; set; }
        = new List<ColonnaPacchettoMfs>();
}