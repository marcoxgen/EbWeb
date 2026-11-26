using EbWeb.Models.IndirizzarioNeb.InputModels;

namespace EbWeb.Models.IndirizzarioNeb.ViewModels;

public class IndirizzarioNebListViewModel
{
    public ListViewModel<SocioSpedizioneViewModel> SocioSpedizione { get; set; } = new();
    public IndirizzarioNebListInputModel Input { get; set; } = default!;
}