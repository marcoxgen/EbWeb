namespace EbWeb.Models.IndirizzarioNeb.Entities;

public class SocioDaCollegare
{
    public int NAG { get; set; }
	public string? Chiave_Normalizzata { get; set; }
	public string? Intestazione { get; set; }
	public DateOnly? Data_Ammissione { get; set; }
    public string? RES_CAP { get; set; }
    public string? RES_Comune { get; set; }
    public int? Id_Spedizione { get; set; }
}