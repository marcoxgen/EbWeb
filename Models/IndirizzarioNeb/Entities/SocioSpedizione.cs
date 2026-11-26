using EbWeb.Models.AlimentazioneBudget.ViewModels;
using System.ComponentModel.DataAnnotations.Schema;

namespace EbWeb.Models.IndirizzarioNeb.Entities;

public class SocioSpedizione
{
	public int Id_Spedizione { get; set; } 
	public DateTime Data_Modifica { get; set; } = DateTime.Now;
	public string Utente { get; set; } = default!;

	public virtual ICollection<SocioDestinatario> Destinatari { get; set; } = new List<SocioDestinatario>();
    [NotMapped]
    public SocioDestinatario? DestinatarioPrincipale => Destinatari.FirstOrDefault(x => x.Flag_Principale);
}