using Microsoft.AspNetCore.Mvc;
using EbWeb.Customizations.ModelBinders;
using EbWeb.Models.AlimentazioneBudget.Options;

namespace EbWeb.Models.AlimentazioneBudget.InputModels;

[ModelBinder(BinderType = typeof(PubblicazioneBudgetListInputModelBinder))]
public class PubblicazioneBudgetListInputModel
{
    public PubblicazioneBudgetListInputModel(int? anno, int page, string orderby, bool ascending, int limit, OrderOptions orderOptions)
    {
        if (!orderOptions.Allow.Contains(orderby))
        {
            orderby = orderOptions.By;
            ascending = orderOptions.Ascending;
        }
        Anno = anno > 0 ? anno : null;
        Page = Math.Max(1, page);
        Limit = Math.Max(1, limit);
        OrderBy = orderby;
        Ascending = ascending;

        Offset = (Page - 1) * Limit;
    }
    public int? Anno { get; }
    public int Page { get; }
    public string OrderBy { get; }
    public bool Ascending { get; }

    public int Limit { get; }
    public int Offset { get; }
}