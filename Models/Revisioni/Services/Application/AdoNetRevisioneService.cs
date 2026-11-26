using EbWeb.Models.Exceptions.Application;
using EbWeb.Models.Revisioni.InputModels;
using EbWeb.Models.Revisioni.Options;
using EbWeb.Models.Revisioni.Results;
using EbWeb.Models.Revisioni.ViewModels;
using EbWeb.Models.Common.Services.Application;
using EbWeb.Models.Services.Infrastructure;
using EbWeb.Models.ValueObjects;
using Microsoft.Extensions.Options;
using System.Data;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace EbWeb.Models.Revisioni.Services.Application;

public class AdoNetRevisioneService : IRevisioneService
{
    private readonly IDatabaseAccessor db;
    private readonly IOptionsMonitor<RevisioniOptions> revisioniOptions;
    private readonly IWebHostEnvironment environment;

    public AdoNetRevisioneService(IDatabaseAccessor db, IOptionsMonitor<RevisioniOptions> revisioniOptions, IWebHostEnvironment environment)
    {
        this.db = db;
        this.revisioniOptions = revisioniOptions;
        this.environment = environment;
    }

    public async Task<ListViewModel<RevisioneViewModel>> GetRevisioniAsync(RevisioneListInputModel model)
    {
        string orderby = model.OrderBy;
        string direction = model.Ascending ? "ASC" : "DESC";

        FormattableString query = $@"SELECT DISTINCT Nag_Affidato, Intestazione, Info, Filtro FROM REV.Revisioni_Semplificate_BI WHERE NomeColonna LIKE '[0-9][0-9].[0-9][0-9] - Revisione semplificata' AND Filtro LIKE {"%" + model.Search + "%"} ORDER BY {(Sql)orderby} {(Sql)direction} OFFSET {model.Offset} ROWS FETCH NEXT {model.Limit} ROWS ONLY;
            SELECT COUNT(DISTINCT Nag_Affidato) FROM REV.Revisioni_Semplificate_BI WHERE Filtro LIKE {"%" + model.Search + "%"}";

        DataSet dataSet = await db.QueryAsync("Processo_Credito", query);
        var dataTable = dataSet.Tables[0];
        var revisioneList = new List<RevisioneViewModel>();
        foreach (DataRow revisioneRow in dataTable.Rows)
        {
            RevisioneViewModel revisioneViewModel = RevisioneViewModel.FromDataRowSearch(revisioneRow);
            revisioneList.Add(revisioneViewModel);
        }

        ListViewModel<RevisioneViewModel> result = new ListViewModel<RevisioneViewModel>
        {
            Results = revisioneList,
            TotalCount = Convert.ToInt32(dataSet.Tables[1].Rows[0][0])
        };

        return result;
    }

    public async Task<List<RevisioneViewModel>> GetRevisioneAsync(int nag)
    {
        FormattableString query =
            $"SELECT * FROM REV.Revisioni_Semplificate_BI WHERE Nag_Affidato={nag} ORDER BY NomeColonna";

        DataSet dataSet = await db.QueryAsync("Processo_Credito", query);

        var dataTable = dataSet.Tables[0];
        var revisioneList = new List<RevisioneViewModel>();

        var valoriRossi = revisioniOptions.CurrentValue.ValoriRossi;
        var valoriRossiGenerici = revisioniOptions.CurrentValue.ValoriRossiGenerici;

        foreach (DataRow revisioneRow in dataTable.Rows)
        {
            var revisioneViewModel = RevisioneViewModel.FromDataRow(revisioneRow);

            bool haRegolaSpecifica =
                valoriRossi.Keys.Any(x =>
                    revisioneViewModel.NomeColonna.StartsWith(
                        x,
                        StringComparison.OrdinalIgnoreCase));

            bool matchRegolaSpecifica =
                valoriRossi.Any(x =>
                    revisioneViewModel.NomeColonna.StartsWith(
                        x.Key,
                        StringComparison.OrdinalIgnoreCase)
                    &&
                    string.Equals(
                        revisioneViewModel.Info,
                        x.Value,
                        StringComparison.OrdinalIgnoreCase));

            bool matchRegolaGenerica =
                !haRegolaSpecifica &&
                valoriRossiGenerici.Contains(
                    revisioneViewModel.Info ?? string.Empty,
                    StringComparer.OrdinalIgnoreCase);

            revisioneViewModel.EvidenziaRosso =
                matchRegolaSpecifica || matchRegolaGenerica;

            revisioneList.Add(revisioneViewModel);
        }

        return revisioneList;
    }

    public async Task<int> EditNoteAsync(int id, string note)
    {
        FormattableString cmd = $"UPDATE REV.Revisioni_Semplificate_BI SET [Note_Istruttore]={note} WHERE Id={id}";
        int affectedRows = await db.CommandAsync("Processo_Credito", cmd);
        if (affectedRows == 0)
        {
            FormattableString query = $"SELECT COUNT(*) FROM REV.Revisioni_Semplificate_BI WHERE Id={id}";
            bool lessonExists = await db.QueryScalarAsync<bool>("Processo_Credito", query);
            if (lessonExists)
            {
                throw new OptimisticConcurrencyException();
            }
            else
            {
                throw new RevisioneNotFoundException(id);
            }
        }
        return affectedRows;
    }

    public async Task<CreatePdfResult> CreatePdfAsync(int nag)
    {
        List<RevisioneViewModel> revisione = await GetRevisioneAsync(nag);

        var obbligatorie = revisioniOptions.CurrentValue.ColonneObbligatorie;

        var campiMancanti = revisione
            .Where(r =>
                obbligatorie.Any(c =>
                    r.NomeColonna.StartsWith(c, StringComparison.OrdinalIgnoreCase))
                && string.IsNullOrWhiteSpace(r.NoteIstruttore))
            .Select(r => r.NomeColonna)
            .ToList();

        if (campiMancanti.Any())
        {
            return new CreatePdfResult
            {
                Success = false,
                CampiMancanti = campiMancanti
            };
        }

        var pdfLegenda = CreaLegendaPdf(revisione, revisioniOptions.CurrentValue.ValoriRossi);

        var path = Path.Combine(
            environment.WebRootPath,
            "pdf",
            "Legenda report.pdf");

        var pdfEsistente = await File.ReadAllBytesAsync(path);

        var pdfFinale = PdfUtils.UnisciPdf(
            pdfLegenda,
            pdfEsistente);

        return new CreatePdfResult
        {
            Success = true,
            Pdf = pdfFinale
        };
    }

    public static byte[] CreaLegendaPdf(List<RevisioneViewModel> revisioni, Dictionary<string, string> valoriRossi)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(6));

                page.Header()
                    .ShowOnce()
                    .Element(container => container
                        .PaddingBottom(10)
                        .Text(revisioni.First().Filtro)
                        .FontSize(14)
                    );

                page.Content().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(3);
                        columns.RelativeColumn(1);
                        columns.RelativeColumn(1);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Element(HeaderStyle).Text("Indicatori").FontColor(Colors.White).SemiBold();
                        header.Cell().Element(HeaderStyle).Text("Info").FontColor(Colors.White).SemiBold();
                        header.Cell().Element(HeaderStyle).Text("Note Istruttore").FontColor(Colors.White).SemiBold();
                    });

                    bool isEven = false;

                    foreach (var rev in revisioni)
                    {
                        var bgColor = rev.Tipo_Colonna == 2
                            ? Colors.Yellow.Medium
                            : isEven ? Colors.Blue.Lighten5 : Colors.White;

                        isEven = !isEven;

                        table.Cell()
                            .Element(container => CellStyle(container, bgColor))
                            .Text(rev.NomeColonna);

                        table.Cell()
                            .Element(container => CellStyle(container, bgColor))
                            .Text(text =>
                            {
                                if (rev.EvidenziaRosso)
                                {
                                    text.DefaultTextStyle(x => x
                                        .FontColor(Colors.Red.Medium)
                                        .SemiBold());
                                }

                                text.Span(rev.Info);
                            });

                        table.Cell()
                            .Element(container => CellStyle(container, bgColor))
                            .Text(rev.NoteIstruttore);
                    }
                });

                page.Footer()
                    .AlignCenter()
                    .Text(text =>
                    {
                        text.Span("Pagina ");
                        text.CurrentPageNumber();
                        text.Span(" di ");
                        text.TotalPages();
                    });
            });
        });

        return document.GeneratePdf();
    }
    static IContainer HeaderStyle(IContainer container)
    {
        return container
            .Background("#54B5CC")
            .Border(0.5f)
            .BorderColor(Colors.Cyan.Medium)
            .AlignCenter()
            .AlignMiddle();
    }

    static IContainer CellStyle(IContainer container, string bgColor)
    {
        return container
            .Background(bgColor)
            .Border(0.5f)
            .BorderColor(Colors.Cyan.Medium)
            .AlignLeft()
            .AlignMiddle()
            .Padding(2);
    }
}