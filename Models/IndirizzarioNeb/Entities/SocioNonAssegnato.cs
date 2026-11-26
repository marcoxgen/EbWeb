namespace EbWeb.Models.IndirizzarioNeb.Entities;

public class SocioNonAssegnato
{
    public int NAG { get; set; }
	public string? Intestazione { get; set; }
	public short Piazza_Cod { get; set; }
    public string? Piazza_Des { get; set; }
    public DateOnly? Data_Ammissione { get; set; }
}