using EbWeb.Models.ControlliUatu.InputModels;

namespace EbWeb.Models.ControlliUatu.ViewModels;

public class LogMfsListViewModel
{
    public ListViewModel<LogMfsViewModel> LogMfs { get; set; } = new();
    public LogMfsListInputModel Input { get; set; } = default!;
}