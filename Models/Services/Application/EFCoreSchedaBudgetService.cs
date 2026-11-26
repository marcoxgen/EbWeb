using EbWeb.Models.Common.Services.Application;
using EbWeb.Models.InputModels;
using EbWeb.Models.Services.Infrastructure;
using EbWeb.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Diagnostics;

namespace EbWeb.Models.Services.Application;

public class EFCoreSchedaBudgetService : ISchedaBudgetService
{
    private readonly BudgetDbContext _dbContext;
    private readonly IUserService _userService;

    public EFCoreSchedaBudgetService(BudgetDbContext dbContext, IUserService userService)
    {
        _dbContext = dbContext;
        _userService = userService;
    }
    
    public async Task<List<string>> GetEtichetteDataAsync()
    {
        return await _dbContext.SchedeBudget
            .Where(x => x.Etichetta_Data != null)
            .Select(x => x.Etichetta_Data!)
            .Distinct()
            .OrderByDescending(x => x)
            .ToListAsync();
    }

    public async Task<ListViewModel<SchedaBudgetViewModel>> GetSchedeBudgetAsync(SchedaBudgetListInputModel model)
    {
        var utenzaTarget = _userService.GetUserName();
        //var utenzaTarget = "DX00172";
        var etichettaTarget = model.EtichettaSelezionata ?? string.Empty;

        var basequery = _dbContext.SchedeBudget
            .GroupJoin(
                _dbContext.Abilitazioni,
                sb => sb.ID_UO,
                a => a.ID_UO_Abilitata,
                (sb, joinedAbilitazioni) => new { sb, joinedAbilitazioni }
            )
            .SelectMany(
                x => x.joinedAbilitazioni.DefaultIfEmpty(),
                (x, a) => new { x.sb, a }
            )
            .Where(x => x.a!.Utenza_Dominio_BccSi == utenzaTarget 
                    && x.sb.Etichetta_Data == etichettaTarget)
            .OrderBy(x => x.sb.Ordinamento)
            .Select(x => new 
            {
                SchedaBudget = x.sb 
            });

        int totalCount = await basequery.CountAsync();

        var results = await basequery
            .AsNoTracking()
            .Select(x => new SchedaBudgetViewModel
            {
                ID_UO = x.SchedaBudget.ID_UO,
                EtichettaData = x.SchedaBudget.Etichetta_Data,
                EtichettaUO = x.SchedaBudget.Etichetta_UO,
                TipoUtenteDes = x.SchedaBudget.Tipo_Utente_Des,
                Ordinamento = x.SchedaBudget.Ordinamento,
                MetricaDes = x.SchedaBudget.Metrica_Des,
                TipologiaDes = x.SchedaBudget.Tipologia_Des,
                DataRif = x.SchedaBudget.Data_Rif,
                ValoreFineAnnoPrecedente = x.SchedaBudget.Valore_Fine_Anno_Precedente,
                Rettifiche = x.SchedaBudget.Rettifiche,
                ValoreAnnoPrecedenteRettificato = x.SchedaBudget.Valore_Anno_Precedente_Rettificato,
                ValoreStessoPeriodoAnnoPrecedenteRettificato = x.SchedaBudget.Valore_Stesso_Periodo_Anno_Precedente_Rettificato,
                ValoreAllaDataRif = x.SchedaBudget.Valore_Alla_Data_Rif,
                FlussoAllaData = x.SchedaBudget.Flusso_Alla_Data,
                ObiettivoAnnuale = x.SchedaBudget.Obiettivo_Annuale,
                ValoreDaRaggiungereAnnuale = x.SchedaBudget.Valore_Da_Raggiungere_Annuale,
                PercentualeRaggiungimentoObiettivoAnnuale = x.SchedaBudget.Percentuale_Raggiungimento_Obiettivo_Annuale,
                PercentualeRaggiungimentoObiettivoAnnualeIstogramma = x.SchedaBudget.Percentuale_Raggiungimento_Obiettivo_Annuale_Istogramma,
                ObiettivoMensile = x.SchedaBudget.Obiettivo_Mensile,
                ValoreDaRaggiungereMensile = x.SchedaBudget.Valore_Da_Raggiungere_Mensile,
                PercentualeRaggiungimentoObiettivoMensile = x.SchedaBudget.Percentuale_Raggiungimento_Obiettivo_Mensile,
                Punteggio = x.SchedaBudget.Punteggio,
                AdObiettivo = x.SchedaBudget.Ad_Obiettivo
            })
            .ToListAsync();

        return new ListViewModel<SchedaBudgetViewModel>
        {
            Results = results,
            TotalCount = totalCount
        };
    }

    public async Task<byte[]> CreatePdfAsync(SchedaBudgetListInputModel input)
    {
        var schedeBudget = await GetSchedeBudgetAsync(input);

        return GeneraTabellaBudgetPdf(schedeBudget.Results);
    }

    public static byte[] GeneraTabellaBudgetPdf(List<SchedaBudgetViewModel> schedeBudget)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var gruppiPerUO = schedeBudget
            .GroupBy(x => new { x.ID_UO, x.EtichettaUO })
            .ToList();

        var document = Document.Create(container =>
        {
            foreach (var gruppo in gruppiPerUO)
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(0.5f, Unit.Centimetre);
                    page.DefaultTextStyle(x => x.FontSize(7f));

                    page.Header().PaddingBottom(5)
                        .Text(schedeBudget.FirstOrDefault()?.EtichettaData ?? "")
                        .FontSize(14).SemiBold();

                    page.Content().Column(col =>
                    {
                        col.Item().Background(Colors.Grey.Lighten2).Padding(3)
                            .Text(gruppo.Key.EtichettaUO).SemiBold().FontSize(9);

                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(1.5f);
                                for (int i = 0; i < 13; i++) columns.RelativeColumn(1f);
                            });

                            void RenderHeaderRows(string? tipologia)
                            {
                                table.Cell().Element(BlueHeaderStyle).Text($"Metrica - {tipologia}");
                                table.Cell().Element(BlueHeaderStyle).Text("Dicembre AP");
                                table.Cell().Element(BlueHeaderStyle).Text("Rettifiche");
                                table.Cell().Element(BlueHeaderStyle).Text("Dicembre AP Rettificato");
                                table.Cell().Element(BlueHeaderStyle).Text("Stesso Periodo AP");
                                table.Cell().Element(BlueHeaderStyle).Text("Valore Alla Data");
                                table.Cell().Element(BlueHeaderStyle).Text("Flusso Alla Data");
                                table.Cell().Element(BlueHeaderStyle).Text("Obiettivo Annuale");
                                table.Cell().Element(BlueHeaderStyle).Text("Valore da Raggiungere Annuale");
                                table.Cell().Element(BlueHeaderStyle).Text("% Ragg.to Annuale");
                                table.Cell().Element(BlueHeaderStyle).Text("Obiettivo Mensile");
                                table.Cell().Element(BlueHeaderStyle).Text("Valore da Raggiungere Mensile");
                                table.Cell().Element(BlueHeaderStyle).Text("% Ragg.to Mensile");
                                table.Cell().Element(BlueHeaderStyle).Text("Punti");
                            }

                            table.Header(header =>
                            {
                                var primaTipologia = gruppo.FirstOrDefault()?.TipologiaDes ?? "";
                                RenderHeaderRows(primaTipologia);
                            });

                            string? ultimaTipologia = null;

                            foreach (var item in gruppo)
                            {
                                if (ultimaTipologia != null && ultimaTipologia != item.TipologiaDes)
                                {
                                    RenderHeaderRows(item.TipologiaDes);
                                }
                                table.Cell().Element(con => BudgetCellStyle(con, Colors.White)).Text(item.MetricaDes);
                                table.Cell().Element(con => BudgetCellStyle(con, Colors.White)).AlignRight()
                                    .Text(item.ValoreFineAnnoPrecedente != 0 ? item.ValoreFineAnnoPrecedente?.ToString("N0") : "");
                                table.Cell().Element(con => BudgetCellStyle(con, Colors.White)).AlignRight()
                                    .Text(txt =>
                                    {
                                        if (item.Rettifiche != 0 && item.Rettifiche != null)
                                        {
                                            txt.Span(item.Rettifiche?.ToString("N0"))
                                            .FontColor(item.Rettifiche < 0 ? Colors.Red.Medium : Colors.Black);
                                        }
                                        else
                                        {
                                            txt.Span("");
                                        }
                                    });
                                table.Cell().Element(con => BudgetCellStyle(con, Colors.White)).AlignRight()
                                    .Text(item.ValoreAnnoPrecedenteRettificato != 0 ? item.ValoreAnnoPrecedenteRettificato?.ToString("N0") : "");
                                table.Cell().Element(con => BudgetCellStyle(con, Colors.White)).AlignRight()
                                    .Text(item.ValoreStessoPeriodoAnnoPrecedenteRettificato != 0 ? item.ValoreStessoPeriodoAnnoPrecedenteRettificato?.ToString("N0") : "");
                                table.Cell().Element(con => BudgetCellStyle(con, Colors.White)).AlignRight()
                                    .Text(item.ValoreAllaDataRif != 0 ? item.ValoreAllaDataRif?.ToString("N0") : "");
                                table.Cell().Element(con => BudgetCellStyle(con, Colors.White)).AlignRight()
                                    .Text(txt =>
                                    {
                                        if (item.FlussoAllaData != 0 && item.FlussoAllaData != null)
                                        {
                                            txt.Span(item.FlussoAllaData?.ToString("N0"))
                                            .FontColor(item.FlussoAllaData < 0 ? Colors.Red.Medium : Colors.Black);
                                        }
                                        else
                                        {
                                            txt.Span("");
                                        }
                                    });
                                table.Cell().Element(con => BudgetCellStyle(con, Colors.Teal.Lighten3)).AlignRight()
                                    .Text(item.ObiettivoAnnuale != 0 ? item.ObiettivoAnnuale?.ToString("N0") : "");
                                table.Cell().Element(con => BudgetCellStyle(con, Colors.White)).AlignRight()
                                    .Text(item.ValoreDaRaggiungereAnnuale != 0 ? item.ValoreDaRaggiungereAnnuale?.ToString("N0") : "");
                                table.Cell().Element(con => BudgetCellStyle(con, Colors.White))
                                    .PaddingVertical(2)
                                    .Column(c =>
                                    {
                                        c.Item().AlignCenter().Text(item.PercentualeRaggiungimentoObiettivoAnnuale ?? "0%")
                                            .FontSize(6)
                                            .SemiBold()
                                            .FontColor(Colors.Black);

                                        c.Item().PaddingTop(2).AlignCenter().Element(conBar =>
                                            DrawDivergingBar(conBar, item.PercentualeRaggiungimentoObiettivoAnnualeIstogramma ?? 0));
                                    });
                                table.Cell().Element(con => BudgetCellStyle(con, Colors.Cyan.Lighten3)).AlignRight()
                                    .Text(item.ObiettivoMensile != 0 ? item.ObiettivoMensile?.ToString("N0") : "");
                                table.Cell().Element(con => BudgetCellStyle(con, Colors.White)).AlignRight()
                                    .Text(item.ValoreDaRaggiungereMensile != 0 ? item.ValoreDaRaggiungereMensile?.ToString("N0") : "");
                                table.Cell().Element(con => BudgetCellStyle(con, Colors.White)).AlignCenter()
                                    .Text(item.PercentualeRaggiungimentoObiettivoMensile);
                                table.Cell().Element(con => BudgetCellStyle(con, Colors.White)).AlignRight()
                                    .Text(item.Punteggio != 0 ? item.Punteggio?.ToString("N0") : "");
                                ultimaTipologia = item.TipologiaDes;
                            }
                        });

                        var nMetrichePrincipali = gruppo.Count(x =>
                            string.Equals(x.TipologiaDes, "Principali", StringComparison.OrdinalIgnoreCase) &&
                            x.AdObiettivo == 1
                        );

                        var totalePunti = gruppo.Sum(x => x.Punteggio ?? 0);

                        col.Item().PaddingTop(10).Row(row =>
                        {
                            row.RelativeItem();
                            row.Spacing(15);

                            row.AutoItem().Element(CardStyle).Column(c =>
                            {
                                c.Item().Text(nMetrichePrincipali.ToString())
                                    .FontSize(12).SemiBold().FontColor(Colors.Black);

                                c.Item().Text("N.RO METRICHE PRINCIPALI (NO BONUS) CON % RAGG >=75%")
                                    .FontSize(6).FontColor(Colors.Grey.Darken2).SemiBold();
                            });

                            row.AutoItem().Element(CardStyle).Column(c =>
                            {
                                c.Item().Text(totalePunti.ToString("N0"))
                                    .FontSize(12).SemiBold().FontColor(Colors.Black);

                                c.Item().Text("TOTALE PUNTI")
                                    .FontSize(6).FontColor(Colors.Grey.Darken2).SemiBold();
                            });
                        });
                    });

                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Pagina ");
                        x.CurrentPageNumber();
                        x.Span(" di ");
                        x.TotalPages();
                    });
                });
            }
        });

        return document.GeneratePdf();
    }

    static IContainer BlueHeaderStyle(IContainer container)
    {
        return container
            .Background(Colors.Blue.Darken4)
            .Border(0.5f)
            .BorderColor(Colors.White)
            .AlignCenter()
            .AlignMiddle()
            .DefaultTextStyle(x => x.SemiBold().FontColor(Colors.White).FontSize(7));
    }

    static IContainer BudgetCellStyle(IContainer container, string bgColor)
    {
        return container
            .Background(bgColor)
            .Border(0.5f)
            .BorderColor(Colors.Cyan.Medium)
            .AlignMiddle()
            .Padding(2);
    }

    static IContainer CardStyle(IContainer container)
    {
        return container
            .Background(Colors.Grey.Lighten4)
            .BorderLeft(2)
            .BorderColor(Colors.Grey.Lighten2)
            .PaddingVertical(4)
            .PaddingHorizontal(8);
    }

    static void DrawDivergingBar(IContainer container, double valoreDouble)
    {
        float valore = (float)valoreDouble;
        if (valore > 100) valore = 100;
        if (valore < -100) valore = -100;

        container.Height(6).Row(row =>
        {
            row.RelativeItem(1).Row(leftRow =>
            {
                if (valore < 0)
                {
                    leftRow.RelativeItem(Math.Max(0.0001f, 100 + valore));
                    leftRow.RelativeItem(Math.Abs(valore)).Background(Colors.Red.Medium);
                }
                else
                {
                    leftRow.RelativeItem(1);
                }
            });

            row.ConstantItem(0.5f).Background(Colors.Black);

            row.RelativeItem(1).Row(rightRow =>
            {
                if (valore > 0)
                {
                    rightRow.RelativeItem(valore).Background(Colors.Green.Medium);
                    rightRow.RelativeItem(Math.Max(0.0001f, 100 - valore));
                }
                else
                {
                    rightRow.RelativeItem(1);
                }
            });
        });
    }
}