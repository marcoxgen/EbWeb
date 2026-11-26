namespace EbWeb.Models.ControlliUatu.Entities;

public class PacchettoMfs
{
    public int IdPacchetto { get; set; }
    public string Pacchetto { get; set; }
    public string Cartella { get; set; }
    public string TipoFile { get; set; }
    public bool IsChanged { get; set; }
    public bool FlagSviluppo { get; set; }

    public ICollection<FoglioPacchettoMfs> Fogli { get; set; }
        = new List<FoglioPacchettoMfs>();
    public ICollection<LogMfs> LogMfs { get; set; }
        = new List<LogMfs>();
}