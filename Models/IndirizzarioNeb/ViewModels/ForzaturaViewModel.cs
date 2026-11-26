using EbWeb.Models.IndirizzarioNeb.Enums;

namespace EbWeb.Models.IndirizzarioNeb.ViewModels;
public class ForzaturaViewModel
{
    public TipoForzaturaEnum IdTipoForzatura { get; set; }

    public string DesTipoForzatura { get; set; } = string.Empty;

    public string Icona => IdTipoForzatura switch
    {
        TipoForzaturaEnum.ForzaIndirizzo => "fa-location-dot",
        TipoForzaturaEnum.ForzaEsclusione => "fa-user-slash",
        TipoForzaturaEnum.ForzaAppXte => "fa-mobile-screen-button",
        TipoForzaturaEnum.IncludiInvio => "fa-envelope",
        _ => "fa-circle-question"
    };

    public bool Attiva { get; set; }
    public string? Note { get; set; }
    public string? Indirizzo { get; set; }
    public string? CAP { get; set; }
    public string? Comune { get; set; }
    public string? Prov { get; set; }
}