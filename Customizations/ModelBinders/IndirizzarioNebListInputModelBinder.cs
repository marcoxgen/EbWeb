using EbWeb.Models.IndirizzarioNeb.InputModels;
using EbWeb.Models.IndirizzarioNeb.Options;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Options;

namespace EbWeb.Customizations.ModelBinders;

public class IndirizzarioNebListInputModelBinder : IModelBinder
{
    private readonly IOptionsMonitor<IndirizzarioNebOptions> _indirizzarioNebOptions;

    public IndirizzarioNebListInputModelBinder(
        IOptionsMonitor<IndirizzarioNebOptions> indirizzarioNebOptions)
    {
        _indirizzarioNebOptions = indirizzarioNebOptions;
    }

    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        int? nag = int.TryParse(bindingContext.ValueProvider.GetValue("nag").FirstValue, out var parsedNag) ? parsedNag : null;
        var search = bindingContext.ValueProvider.GetValue("search").FirstValue?.Trim();

        int page = int.TryParse(bindingContext.ValueProvider.GetValue("page").FirstValue, out var p) ? p : 1;
        string orderBy = bindingContext.ValueProvider.GetValue("orderBy").FirstValue!;
        bool ascending = Convert.ToBoolean(bindingContext.ValueProvider.GetValue("ascending").FirstValue);

        IndirizzarioNebOptions options = _indirizzarioNebOptions.Get("IndirizzarioNeb");
        int limit = int.TryParse(bindingContext.ValueProvider.GetValue("limit").FirstValue, out var l) ? l : options.LimitStep;

        IndirizzarioNebListInputModel inputModel = new IndirizzarioNebListInputModel(nag, search, page, orderBy, ascending, limit, options.LimitStep, options.Order);
        bindingContext.Result = ModelBindingResult.Success(inputModel);

        return Task.CompletedTask;
    }
}