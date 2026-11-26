namespace EbWeb.Models.IndirizzarioNeb.Entities;

public class SocioForzatura
{
	public int Id_Forzatura { get; set; }
    public int NAG { get; set; }
	public int Id_Tipo_Forzatura { get; set; }
	public string? Note { get; set; }
	public string? Comune { get; set; }
    public string? CAP { get; set; }
    public string? Prov { get; set; }
    public string? Indirizzo { get; set; }

    public IndirizzoNormalizzato IndirizzoNormalizzato { get; set; } = null!;
}