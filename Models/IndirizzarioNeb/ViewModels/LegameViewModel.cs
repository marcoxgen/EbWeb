namespace EbWeb.Models.IndirizzarioNeb.ViewModels;

public class LegameViewModel
{
    public int NagPrincipale { get; set; }
    public int NagCollegato { get; set; }
    public string CollegamentoCod { get; set; }
    public string CollegamentoDes { get; set; } = string.Empty;
    public bool Bidirezionale { get; set; }
}