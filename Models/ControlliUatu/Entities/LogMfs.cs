namespace EbWeb.Models.ControlliUatu.Entities;

public class LogMfs
{
    public int IdLog { get; set; }
    public DateTime DataLog { get; set; }
    public int IdPacchetto { get; set; }
    public string NomeFile { get; set; }
    public DateTime? DataCreazione { get; set; }
    public DateTime? DataLavorazione { get; set; }
    public bool? TipoFileValido { get; set; }
    public bool? TracciatoValido { get; set; }
    public string? MessaggioErrore { get; set; }
    public string? TracciatoJson { get; set; }
    public PacchettoMfs Pacchetto { get; set; }
}