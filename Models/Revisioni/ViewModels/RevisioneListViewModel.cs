using EbWeb.Models.Revisioni.InputModels;

namespace EbWeb.Models.Revisioni.ViewModels;

public class RevisioneListViewModel
{
    public ListViewModel<RevisioneViewModel> Revisioni { get; set; } = new();
    public RevisioneListInputModel Input { get; set; } = default!;
}