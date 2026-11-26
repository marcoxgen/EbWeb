using EbWeb.Models.ControlliUatu.Enums;
using EbWeb.Models.ControlliUatu.InputModels;
using EbWeb.Models.ControlliUatu.Options;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Options;

namespace EbWeb.Customizations.ModelBinders;

public class LogMfsListInputModelBinder : IModelBinder
{
    private readonly IOptionsMonitor<ControlliUatuOptions> _controlliUatuOptions;

    public LogMfsListInputModelBinder(IOptionsMonitor<ControlliUatuOptions> controlliUatuOptions)
    {
        _controlliUatuOptions = controlliUatuOptions;
    }

    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        int? idPacchetto = int.TryParse(bindingContext.ValueProvider.GetValue("idPacchetto").FirstValue, out var parsedId) ? parsedId : null;
        string cartella = bindingContext.ValueProvider.GetValue("cartella").FirstValue!;
        string nomeFile = bindingContext.ValueProvider.GetValue("nomeFile").FirstValue!;
        var statoLavorazione = Enum.TryParse<StatoLavorazione>(
            bindingContext.ValueProvider.GetValue("statoLavorazione").FirstValue, out var stato) ? stato : StatoLavorazione.NonLavorati;

        int page = int.TryParse(bindingContext.ValueProvider.GetValue("page").FirstValue, out var parsedPage) ? parsedPage : 1;
        string orderBy = bindingContext.ValueProvider.GetValue("orderBy").FirstValue!;
        bool ascending = Convert.ToBoolean(bindingContext.ValueProvider.GetValue("ascending").FirstValue);

        var options = _controlliUatuOptions.CurrentValue.LogMfs;
        int limit = options.PerPage > 0 ? options.PerPage : 15;

        LogMfsListInputModel inputModel = new LogMfsListInputModel(idPacchetto, cartella, nomeFile, statoLavorazione, page, orderBy, ascending, options.PerPage, options.Order);
        bindingContext.Result = ModelBindingResult.Success(inputModel);

        return Task.CompletedTask;
    }
}