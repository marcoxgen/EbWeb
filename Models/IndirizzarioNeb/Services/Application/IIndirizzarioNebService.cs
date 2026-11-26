using EbWeb.Models.IndirizzarioNeb.InputModels;
using EbWeb.Models.IndirizzarioNeb.Results;
using EbWeb.Models.IndirizzarioNeb.ViewModels;

namespace EbWeb.Models.IndirizzarioNeb.Services.Application;

public interface IIndirizzarioNebService
{
    Task<ListViewModel<SocioSpedizioneViewModel>> GetIndirizzarioNebAsync(IndirizzarioNebListInputModel model);
    Task<List<SocioViewModel>> SearchAsync(string search, bool includeFuoriPiazza = false);
    Task<List<GruppoSociViewModel>> TrovaGruppiEsattiAsync();
    Task<List<GruppoSociViewModel>> TrovaGruppiFuzzyAsync();
    Task<int> PopolaIndirizziNormalizzatiAsync();
    Task<List<ForzaturaViewModel>> GetForzatureAsync(int nag);
    Task RemoveDestinatarioAsync(int idDestinatario);
    Task<DropValidationResult> SaveDestinatarioAsync(int nag, int? idSpedizione, bool force = false);
    Task<bool> SaveForzatureAsync(ForzatureListInputModel input);
    Task<List<SocioSpedizioneViewModel>> GetAllIndirizzarioNebAsync();
    Task<byte[]> ExportIndirizzarioNebAsync();
}