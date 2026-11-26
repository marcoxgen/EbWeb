namespace EbWeb.Models.IndirizzarioNeb.ViewModels;

public class GruppoSociViewModel
{
    public string ChiaveGruppo { get; set; } = string.Empty;
    public List<SocioCollegamentoViewModel> Soci { get; set; } = [];
    public List<LegameViewModel> Legami { get; set; } = [];
}