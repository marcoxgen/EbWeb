namespace EbWeb.Models.IndirizzarioNeb.ViewModels;

public class SocioCollegamentoViewModel : SocioViewModel
{
    public bool GiaInSpedizione { get; set; }
    public int? IdSpedizione { get; set; }
    public int? MatchFuzzy { get; set; }
}