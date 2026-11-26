using EbWeb.Customizations.ModelBinders;
using EbWeb.Models.ControlliUatu.Enums;
using EbWeb.Models.ControlliUatu.Options;
using Microsoft.AspNetCore.Mvc;

namespace EbWeb.Models.ControlliUatu.InputModels;

[ModelBinder(BinderType = typeof(LogMfsListInputModelBinder))]
public class LogMfsListInputModel
{
    public LogMfsListInputModel(
        int? idPacchetto,
        string? cartella,
        string? nomeFile,
        StatoLavorazione statoLavorazione,
        int page,
        string orderBy,
        bool ascending,
        int limit,
        LogMfsOrderOptions orderOptions)
    {
        if (!orderOptions.Allow.Contains(orderBy))
        {
            orderBy = orderOptions.By;
            ascending = orderOptions.Ascending;
        }

        IdPacchetto = idPacchetto;
        Cartella = cartella;
        NomeFile = nomeFile;
        StatoLavorazione = statoLavorazione;

        Page = Math.Max(1, page);
        Limit = Math.Max(1, limit);
        OrderBy = orderBy;
        Ascending = ascending;

        Offset = (Page - 1) * Limit;
    }

    public int? IdPacchetto { get; }
    public string? Cartella { get; set; }
    public string? NomeFile { get; set; }
    public StatoLavorazione StatoLavorazione { get; set; }
 

    public int Page { get; }
    public string OrderBy { get; }
    public bool Ascending { get; }

    public int Limit { get; }
    public int Offset { get; }
}