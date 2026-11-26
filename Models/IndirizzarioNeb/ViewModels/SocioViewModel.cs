namespace EbWeb.Models.IndirizzarioNeb.ViewModels;

public class SocioViewModel
{
    public int IdDestinatario { get; set; }
    public int NAG { get; set; }
    public string Intestazione { get; set; } = string.Empty;
    public DateOnly? Data_Ammissione { get; set; }
    public short Piazza_Cod { get; set; }
    public string Piazza_Des { get; set; } = string.Empty;
    public string RES_Comune { get; set; } = string.Empty;
    public string RES_CAP { get; set; } = string.Empty;
    public string RES_Prov { get; set; } = string.Empty;
    public string RES_Indirizzo { get; set; } = string.Empty;
    public string ChiaveNormalizzata { get; set; } = string.Empty;
    public bool Principale { get; set; }
    public bool MostraPrincipale { get; set; }
    public string? IconaPiazza =>
        Piazza_Cod switch
        {
            0 => "fa-house",
            998 => "fa-store",
            999 => "fa-globe",
            _ => null
        };
    public string ColorePiazza =>
        Piazza_Cod switch
        {
            0 => "text-info",
            998 => "text-warning",
            999 => "text-danger",
            _ => "text-muted"
        };

    public List<ForzaturaViewModel> Forzature { get; set; } = [];
}