using EbWeb.Models.Revisioni.InputModels;
using EbWeb.Models.Revisioni.Options;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Options;

namespace EbWeb.Customizations.ModelBinders;

public class RevisioneListInputModelBinder : IModelBinder
{
    private readonly IOptionsMonitor<RevisioniOptions> revisioniOptions;
    public RevisioneListInputModelBinder(IOptionsMonitor<RevisioniOptions> revisioniOptions)
    {
        this.revisioniOptions = revisioniOptions;
    }
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        //Recupero i valori grazie ai value provider
        string search = bindingContext.ValueProvider.GetValue("Search").FirstValue!;
        int page = Convert.ToInt32(bindingContext.ValueProvider.GetValue("Page").FirstValue);
        string orderBy = bindingContext.ValueProvider.GetValue("OrderBy").FirstValue!;
        bool ascending = Convert.ToBoolean(bindingContext.ValueProvider.GetValue("Ascending").FirstValue);

        //Creo l'istanza del RevisioneListInputModel
        RevisioniOptions options = revisioniOptions.CurrentValue;
        var inputModel = new RevisioneListInputModel(search, page, orderBy, ascending, options.PerPage, options.Order);

        //Imposto il risultato per notificare che la creazione è avvenuta con successo
        bindingContext.Result = ModelBindingResult.Success(inputModel);

        //Restituisco un task completato
        return Task.CompletedTask;
    }
}