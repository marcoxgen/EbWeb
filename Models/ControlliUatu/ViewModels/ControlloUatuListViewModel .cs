namespace EbWeb.Models.ControlliUatu.ViewModels;

public class ControlloUatuListViewModel
{
    public bool IsProd { get; set; }

    public List<ControlloUatuViewModel> Controlli { get; set; } = [];
}