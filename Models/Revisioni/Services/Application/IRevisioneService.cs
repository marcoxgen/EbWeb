using EbWeb.Models.Revisioni.InputModels;
using EbWeb.Models.Revisioni.Results;
using EbWeb.Models.Revisioni.ViewModels;

namespace EbWeb.Models.Revisioni.Services.Application;

public interface IRevisioneService
{
    Task<ListViewModel<RevisioneViewModel>> GetRevisioniAsync(RevisioneListInputModel model);
    Task<List<RevisioneViewModel>> GetRevisioneAsync(int id);
    Task<int> EditNoteAsync(int id, string note);
    Task<CreatePdfResult> CreatePdfAsync(int nag);
}