using EbWeb.Models.IndirizzarioNeb.ViewModels;

namespace EbWeb.Models.IndirizzarioNeb.InputModels;

public class ForzatureListInputModel
{
    public int Nag { get; set; }
    public List<ForzaturaViewModel> Forzature { get; set; } = new();
}