namespace EbWeb.Models.IndirizzarioNeb.Entities;

public class SocioEffettivo
{
    public int NAG { get; set; }
	public string? Intestazione { get; set; }
	public DateOnly? Data_Ammissione { get; set; }
	public string? Tipo_Controparte_Cod { get; set; }
	public short Piazza_Cod { get; set; }
	public string? Piazza_Des { get; set; }
	public string? RES_Comune { get; set; }
	public string? RES_CAP { get; set; }
	public string? RES_Prov { get; set; }
	public string? RES_Indirizzo { get; set; }
}