using EbWeb.Models.IndirizzarioNeb.Entities;

public class SocioDestinatario
{
    public int Id_Destinatario { get; set; }
    public int Id_Spedizione { get; set; }
    public int NAG_Destinatario { get; set; }
    public bool Flag_Principale { get; set; }
    public DateTime Data_Modifica { get; set; } = DateTime.Now;
    public string Utente { get; set; } = default!;
    public bool Flag_Attivo { get; set; } = true;

    public virtual SocioSpedizione Spedizione { get; set; } = default!;
    public virtual SocioEffettivo Socio { get; set; } = default!;
}