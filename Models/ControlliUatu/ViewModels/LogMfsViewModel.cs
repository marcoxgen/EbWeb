namespace EbWeb.Models.ControlliUatu.ViewModels;

public class LogMfsViewModel
{
    public int IdLog { get; set; }
    public DateTime DataLog { get; set; }
    public int IdPacchetto { get; set; }
    public string Pacchetto { get; set; }
    public string Cartella { get; set; }
    public string NomeSchedulazione { get; set; }
    public DateTime? UltimaEsecuzione { get; set; }
    public string TipoFile { get; set; }
    public string NomeFile { get; set; }
    public DateTime? DataCreazione { get; set; }
    public DateTime? DataLavorazione { get; set; }
    public bool? TipoFileValido { get; set; }
    public bool? TracciatoValido { get; set; }
    public string? MessaggioErrore { get; set; }

    public string TipoFileBadge =>
        TipoFileValido switch
        {
            true => "bg-success",
            false => "bg-danger",
            _ => "bg-secondary"
        };
}