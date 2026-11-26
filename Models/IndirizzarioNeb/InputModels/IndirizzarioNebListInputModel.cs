using EbWeb.Customizations.ModelBinders;
using EbWeb.Models.IndirizzarioNeb.Options;
using Microsoft.AspNetCore.Mvc;

namespace EbWeb.Models.IndirizzarioNeb.InputModels;

[ModelBinder(BinderType = typeof(IndirizzarioNebListInputModelBinder))]
public class IndirizzarioNebListInputModel
{
    public IndirizzarioNebListInputModel(
        int? nag,
        string? search,
        int page,
        string orderby,
        bool ascending,
        int limit,
        int limitStep,
        IndirizzarioNebOrderOptions orderOptions)
    {

        if (!orderOptions.Allow.Contains(orderby))
        {
            orderby = orderOptions.By;
            ascending = orderOptions.Ascending;
        }

        Nag = nag ?? 0;
        Search = search?.Trim();

        Page = Math.Max(1, page);
        Limit = Math.Max(1, limit);
        LimitStep = Math.Max(1, limitStep);
        OrderBy = orderby;
        Ascending = ascending;

        Offset = (Page - 1) * Limit;
    }

    public int Nag { get; }
    public string? Search { get; }

    public int Page { get; }
    public string OrderBy { get; }
    public bool Ascending { get; }

    public int Limit { get; }
    public int LimitStep { get; }
    public int Offset { get; }
}