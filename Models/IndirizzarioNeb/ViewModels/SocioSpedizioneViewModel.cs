    using EbWeb.Models.IndirizzarioNeb.Enums;

namespace EbWeb.Models.IndirizzarioNeb.ViewModels;

    public class SocioSpedizioneViewModel
    {
        public int IdSpedizione { get; set; }
        public List<SocioViewModel> Destinatari { get; set; } = [];
        public SocioViewModel? DestinatarioPrincipale => Destinatari.FirstOrDefault(x => x.Principale);
        public ForzaturaViewModel? ForzaturaIndirizzo =>  DestinatarioPrincipale?.Forzature
            .FirstOrDefault(x => x.IdTipoForzatura == TipoForzaturaEnum.ForzaIndirizzo);
        public string? IndirizzoEffettivo => ForzaturaIndirizzo?.Indirizzo ?? DestinatarioPrincipale?.RES_Indirizzo;
        public string? CapEffettivo => ForzaturaIndirizzo?.CAP ?? DestinatarioPrincipale?.RES_CAP;
        public string? ComuneEffettivo => ForzaturaIndirizzo?.Comune ?? DestinatarioPrincipale?.RES_Comune;
        public string? ProvEffettiva => ForzaturaIndirizzo?.Prov ?? DestinatarioPrincipale?.RES_Prov;
    }