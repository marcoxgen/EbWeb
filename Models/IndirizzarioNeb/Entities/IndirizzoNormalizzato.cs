namespace EbWeb.Models.IndirizzarioNeb.Entities;

public class IndirizzoNormalizzato
{
	public int NAG { get; set; }
	public string Chiave_Normalizzata { get; set; } = default!;
	public bool Socio_Attivo { get; set; }
	public DateTime Ultimo_Aggiornamento { get; set; }

    public ICollection<SocioForzatura> Forzature { get; set; }
        = new List<SocioForzatura>();
}