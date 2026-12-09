using DocumentFormat.OpenXml.InkML;
using EbWeb.Models.Common.Services.Application;
using EbWeb.Models.ControlliUatu.Entities;
using EbWeb.Models.ControlliUatu.Enums;
using EbWeb.Models.ControlliUatu.InputModels;
using EbWeb.Models.ControlliUatu.Options;
using EbWeb.Models.ControlliUatu.Results;
using EbWeb.Models.ControlliUatu.Services.Infrastructure;
using EbWeb.Models.ControlliUatu.ViewModels;
using Hangfire;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Data;
using System.Text.Json;

namespace EbWeb.Models.ControlliUatu.Services.Application;

public class EFCoreControlloUatuService : IControlloUatuService
{
    private readonly ControlliDWHDbContext _dbContext;
    private readonly IUserService _userService;
    private readonly IOptionsMonitor<ControlliUatuOptions> _controlliOptions;

    private readonly IEmailService _emailService;

    public EFCoreControlloUatuService(
        ControlliDWHDbContext dbContext,
        IUserService userService,
        IOptionsMonitor<ControlliUatuOptions> controlliOptions,
        IEmailService emailService)
    {
        _dbContext = dbContext;
        _userService = userService;
        _controlliOptions = controlliOptions;
        _emailService = emailService;
    }

    public async Task<List<ControlloUatuViewModel>> GetControlliUatuAsync()
        {
        return await _dbContext.Sources
            .AsNoTracking()
            .Where(x => x.Abilitato && x.NumeroRecord != 0)
            .OrderBy(x => x.Priorita)
            .ThenBy(x => x.Anomalia)
            .Select(x => new ControlloUatuViewModel
            {
                IdSource = x.IdSource,
                Anomalia = x.Anomalia,
                Priorita = x.Priorita,
                NumeroRecord = x.NumeroRecord,
                NumeroNote = x.NumeroNote,
                NumeroAnomalieRisolte = x.NumeroAnomalieRisolte,
                IsAlert = x.IsAlert,
                UltimoAggiornamento = x.UltimoAggiornamento
            })
            .ToListAsync();
    }

    [DisableConcurrentExecution(3600)]
    public async Task RefreshView()
    {
        var sources = await _dbContext.Sources
            .Where(x => x.Abilitato)
            .ToListAsync();

        var azioniStats = await _dbContext.Azioni
            .Where(a => a.Attiva)
            .GroupBy(a => a.IdSource)
            .Select(g => new
            {
                IdSource = g.Key,
                NumeroNote = g.Count(x => !string.IsNullOrWhiteSpace(x.Nota)),
                NumeroAnomalieRisolte = g.Count(x => x.Risolta)
            })
            .ToDictionaryAsync(x => x.IdSource);

        foreach (var source in sources)
        {
            if (azioniStats.TryGetValue(source.IdSource, out var stat))
            {
                source.NumeroNote = stat.NumeroNote;
                source.NumeroAnomalieRisolte = stat.NumeroAnomalieRisolte;
            }
            else
            {
                source.NumeroNote = 0;
                source.NumeroAnomalieRisolte = 0;
            }

            try
            {
                var anomalie = await CaricaAnomalieAsync(source);

                source.NumeroRecord = anomalie.Count;

                if (source.Priorita <= _controlliOptions.CurrentValue.PrioritaAlert)
                {
                    var chiaviEsistenti = await _dbContext.Azioni
                        .Where(a => a.IdSource == source.IdSource && a.Attiva)
                        .Select(a => a.ChiaveHash)
                        .ToHashSetAsync();

                    var nuoveAnomalie = anomalie
                        .Where(a => !chiaviEsistenti.Contains(a.ChiaveHash))
                        .ToList();

                    foreach (var anomalia in nuoveAnomalie)
                    {
                        _dbContext.Azioni.Add(new Azione
                        {
                            IdSource = source.IdSource,
                            Descrizione = anomalia.Descrizione,
                            ChiaveHash = anomalia.ChiaveHash,
                            Attiva = true
                        });
                    }

                    if (!source.IsAlert && nuoveAnomalie.Count >= _controlliOptions.CurrentValue.SogliaAlert)
                    {
                        source.IsAlert = true;

                        var oggetto = nuoveAnomalie.Count == 1
                            ? $"Alert UATU - {source.Anomalia} (1 nuova anomalia)"
                            : $"Alert UATU - {source.Anomalia} ({nuoveAnomalie.Count} nuove anomalie)";

                        var elencoAnomalie = string.Join(
                            "",
                            nuoveAnomalie
                                .Select(a => a.Descrizione)
                                .Distinct()
                                .Select(d => $"<li>{System.Net.WebUtility.HtmlEncode(d)}</li>")
                        );

                        var messaggio = $"""
                            <html>
                                <body style="font-family:Segoe UI,Arial,sans-serif;font-size:14px">
                                    <p style="margin-top:20px;">
                                        È stata raggiunta la soglia di alert configurata per il controllo.
                                    </p>
                                    <p>Dettaglio anomalie rilevate:</p>
                                    <ul>
                                        {elencoAnomalie}
                                    </ul>
                                    <p>
                                        Per l'analisi e la presa in carico delle anomalie accedere a
                                        <a href="https://intranet-apps.emilbanca.it/EbWeb/ControlliUatu">UATU</a>
                                    </p>
                                </body>
                            </html>
                            """;

                        await _emailService.SendAsync(
                            _controlliOptions.CurrentValue.DestinatariAlert,
                            oggetto,
                            messaggio,
                            true);
                    }
                }
            }
            catch (SqlException ex) when (ex.Number == -2)
            {
                source.NumeroRecord = 0;
            }
            catch
            {
                source.NumeroRecord = 0;
            }

            source.UltimoAggiornamento = DateTime.Now;
        }

        await _dbContext.SaveChangesAsync();
    }

    public async Task<DateTime?> GetLastRefreshAsync()
    {
        return await _dbContext.Sources
            .Where(x => x.Abilitato)
            .MaxAsync(x => x.UltimoAggiornamento);
    }

    public async Task<AnomaliaListViewModel> GetAnomalieAsync(AnomaliaListInputModel model)
    {
        int? idSource = model.IdSource;

        if (!idSource.HasValue)
        {
            return new AnomaliaListViewModel();
        }

        var source = await _dbContext.Sources
            .SingleOrDefaultAsync(s => s.IdSource == idSource.Value);

        if (source == null)
        {
            return new AnomaliaListViewModel();
        }

        List<AnomaliaViewModel> anomalie;
        int totalCount;

        if (source.Priorita <= _controlliOptions.CurrentValue.PrioritaAlert)
        {
            totalCount = await _dbContext.Azioni
                .CountAsync(a =>
                    a.IdSource == idSource.Value &&
                    a.Attiva);

            anomalie = await _dbContext.Azioni
                .Where(a =>
                    a.IdSource == idSource.Value &&
                    a.Attiva)
                .OrderBy(a => a.Descrizione)
                .Skip(model.Offset)
                .Take(model.Limit)
                .Select(a => new AnomaliaViewModel
                {
                    IdAzione = a.IdAzione,
                    IdSource = a.IdSource,
                    Descrizione = a.Descrizione,
                    ChiaveHash = a.ChiaveHash,
                    Nota = a.Nota,
                    Risolta = a.Risolta,
                    Attiva = a.Attiva,
                    UltimaModifica = a.UltimaModifica,
                    DataDisattivazione = a.DataDisattivazione,
                    Utente = a.Utente
                })
                .ToListAsync();
        }
        else
        {
            var anomalieQuery = await CaricaAnomalieAsync(source);

            var azioni = await _dbContext.Azioni
                .Where(a =>
                    a.IdSource == idSource.Value &&
                    a.Attiva == true)
                .ToDictionaryAsync(a => a.ChiaveHash!);

            totalCount = anomalieQuery.Count;

            anomalie = anomalieQuery
                .Select(a =>
                {
                    var vm = new AnomaliaViewModel
                    {
                        IdSource = a.IdSource,
                        Descrizione = a.Descrizione,
                        ChiaveHash = a.ChiaveHash
                    };

                    if (!string.IsNullOrEmpty(a.ChiaveHash) &&
                        azioni.TryGetValue(a.ChiaveHash, out var azione))
                    {
                        vm.IdAzione = azione.IdAzione;
                        vm.Nota = azione.Nota;
                        vm.Risolta = azione.Risolta;
                        vm.Attiva = azione.Attiva;
                        vm.UltimaModifica = azione.UltimaModifica;
                        vm.DataDisattivazione = azione.DataDisattivazione;
                        vm.Utente = azione.Utente;
                    }

                    return vm;
                })
                .OrderBy(a => a.Descrizione)
                .Skip(model.Offset)
                .Take(model.Limit)
                .ToList();
        }

        return new AnomaliaListViewModel
        {
            Anomalia = source.Anomalia,
            FlagEccezioni = !string.IsNullOrWhiteSpace(source.Eccezioni),
            Input = model,
            Anomalie = new ListViewModel<AnomaliaViewModel>
            {
                TotalCount = totalCount,
                Results = anomalie
            }
        };
    }

    private async Task<List<AnomaliaQueryResult>> CaricaAnomalieAsync(Source source)
    {
        var sql = $@"
            SELECT DISTINCT
                {source.IdSource} AS IdSource,
                {source.Descrizione} AS Descrizione,
                CONVERT(varchar(64), HASHBYTES('SHA2_256', {source.Descrizione}), 2) AS ChiaveHash
            FROM [{source.NomeSchema}].[{source.NomeOggetto}]";

        if (!string.IsNullOrWhiteSpace(source.Filtro))
        {
            sql += $" WHERE ({source.Filtro})";
        }

        var anomalie = await _dbContext.Database
            .SqlQueryRaw<AnomaliaQueryResult>(sql)
            .ToListAsync();

        var chiaviTrovate = anomalie
            .Select(x => x.ChiaveHash)
            .ToList();

        await _dbContext.Azioni
            .Where(a =>
                a.IdSource == source.IdSource &&
                a.Attiva &&
                !chiaviTrovate.Contains(a.ChiaveHash))
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.Attiva, false)
                .SetProperty(a => a.DataDisattivazione, DateTime.Now));

        return anomalie;
    }

    public async Task<EsitoAzioneViewModel> AggiornaAzioneAsync(AggiornaAzioneInputModel aggiornaAzione)
    {
        Azione? azione = null;

        // Recupera la nota se l'Id è valido
        if (aggiornaAzione.IdAzione.HasValue && aggiornaAzione.IdAzione.Value > 0)
        {
            azione = await _dbContext.Azioni
                .FindAsync(aggiornaAzione.IdAzione.Value);
        }

        // Se non esiste, ne crea una nuova
        if (azione == null)
        {
            azione = new Azione
            {
                IdSource = aggiornaAzione.IdSource,
                Descrizione = aggiornaAzione.Descrizione ?? string.Empty,
                Nota = aggiornaAzione.Nota ?? string.Empty,
                ChiaveHash = aggiornaAzione.ChiaveHash,
                Attiva = true
            };
            _dbContext.Azioni.Add(azione);
        }

        azione.Nota = aggiornaAzione.Nota ?? string.Empty;

        if (aggiornaAzione.Risolto.HasValue)
        {
            azione.Risolta = aggiornaAzione.Risolto.Value;
        }

        azione.UltimaModifica = DateTime.Now;
        azione.Utente = _userService.GetUserName();

        await _dbContext.SaveChangesAsync();

        return new EsitoAzioneViewModel
        {
            IdAzione = azione.IdAzione,
            DataModificaFormatted = azione.UltimaModifica?.ToString("dd/MM/yyyy hh:mm") ?? string.Empty
        };
    }

    public async Task<List<AnomaliaViewModel>> GetStoricoAzioniAsync(int idSource, string? chiaveHash = null)
    {
        IQueryable<Azione> query = _dbContext.Azioni
            .Where(x => x.IdSource == idSource);

        if (!string.IsNullOrEmpty(chiaveHash))
        {
            query = query.Where(x => x.ChiaveHash == chiaveHash);
        }

        return await query
            .OrderBy(x => x.Descrizione)
            .ThenByDescending(x => x.UltimaModifica)
            .Select(x => new AnomaliaViewModel
            {
                IdAzione = x.IdAzione,
                IdSource = x.IdSource,
                Descrizione = x.Descrizione,
                ChiaveHash = x.ChiaveHash,
                Nota = x.Nota,
                Risolta = x.Risolta,
                Attiva = x.Attiva,
                UltimaModifica = x.UltimaModifica,
                DataDisattivazione = x.DataDisattivazione,
                Utente = x.Utente
            })
            .ToListAsync();
    }

    public async Task<EccezioneViewModel> GetEccezioneAsync(int idSource, string chiaveHash)
    {
        var valori = new Dictionary<string, object?>();

        var colonne = await _dbContext.ColonneEccezioni
            .Where(x => x.IdSource == idSource)
            .OrderBy(x => x.Posizione)
            .ToListAsync();

        if (!colonne.Any())
        {
            throw new InvalidOperationException(
                $"Nessuna configurazione ColonneEccezioni trovata per IdSource {idSource}.");
        }

        var source = await _dbContext.Sources
            .SingleOrDefaultAsync(x => x.IdSource == idSource)
            ?? throw new InvalidOperationException(
                $"Source {idSource} non trovata.");

        if (string.IsNullOrWhiteSpace(source.Descrizione))
        {
            throw new InvalidOperationException(
                $"La descrizione della Source {idSource} è vuota.");
        }

        var sql = $@"
        SELECT TOP 1 *
        FROM [{source.NomeDatabase}].[{source.NomeSchema}].[{source.NomeOggetto}]
        WHERE CONVERT(VARCHAR(64),
            HASHBYTES(
                'SHA2_256',
                {source.Descrizione}
            ),
            2
        ) = @ChiaveHash";

        using var connection = _dbContext.Database.GetDbConnection();

        if (connection.State != ConnectionState.Open)
        {
            await connection.OpenAsync();
        }

        using var command = connection.CreateCommand();

        command.CommandText = sql;

        var parameter = command.CreateParameter();
        parameter.ParameterName = "@ChiaveHash";
        parameter.Value = chiaveHash;

        command.Parameters.Add(parameter);

        try
        {
            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                var colonneReader = Enumerable
                    .Range(0, reader.FieldCount)
                    .Select(reader.GetName)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                foreach (var colonna in colonne)
                {
                    if (string.IsNullOrWhiteSpace(colonna.ColonnaOrigine))
                        continue;

                    if (colonneReader.Contains(colonna.ColonnaOrigine))
                    {
                        valori[colonna.NomeColonna] = reader[colonna.ColonnaOrigine];
                    }
                    else
                    {
                        valori[colonna.NomeColonna] = null;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Errore durante il recupero dell'eccezione. {ex.Message}", ex);
        }

        return new EccezioneViewModel
        {
            IdSource = idSource,
            Eccezioni = source.Eccezioni ?? string.Empty,
            Colonne = colonne.Select(x => new ColonnaEccezioneViewModel
            {
                Posizione = x.Posizione,
                NomeColonna = x.NomeColonna,
                TipoDato = x.TipoDato,
                ColonnaOrigine = x.ColonnaOrigine,
                Valore = valori.TryGetValue(
                    x.NomeColonna,
                    out var valore)
                        ? valore
                        : null
            }).ToList()
        };
    }

    public async Task SalvaEccezioneAsync(IFormCollection form)
    {
        if (!int.TryParse(form["IdSource"], out int idSource))
        {
            throw new InvalidOperationException("IdSource non valido");
        }

        var source = await _dbContext.Sources
            .SingleAsync(x => x.IdSource == idSource);

        if (string.IsNullOrWhiteSpace(source.Eccezioni))
        {
            throw new InvalidOperationException(
                $"Tabella Eccezioni non configurata per Source {idSource}.");
        }

        var colonne = await _dbContext.ColonneEccezioni
            .Where(x => x.IdSource == idSource)
            .OrderBy(x => x.Posizione)
            .ToListAsync();

        var colonneInsert = new List<string>();
        var parametriInsert = new List<string>();

        using var connection = _dbContext.Database.GetDbConnection();

        if (connection.State != ConnectionState.Open)
        {
            await connection.OpenAsync();
        }

        using var command = connection.CreateCommand();

        foreach (var colonna in colonne)
        {
            colonneInsert.Add($"[{colonna.NomeColonna}]");
            parametriInsert.Add($"@p{colonna.Posizione}");

            var parametro = command.CreateParameter();
            parametro.ParameterName = $"@p{colonna.Posizione}";
            parametro.Value = form[colonna.NomeColonna].ToString() ?? DBNull.Value.ToString();

            command.Parameters.Add(parametro);
        }

        command.CommandText = $@"
        INSERT INTO [{source.NomeSchema}].[{source.Eccezioni}]
        (
            {string.Join(", ", colonneInsert)}
        )
        VALUES
        (
            {string.Join(", ", parametriInsert)}
        )";

        await command.ExecuteNonQueryAsync();
    }

    public async Task DisableAlertAsync(int idSource)
    {
        Source? source = await _dbContext.Sources
            .FirstOrDefaultAsync(x => x.IdSource == idSource);

        if (source == null)
        {
            return;
        }

        source.IsAlert = false;

        await _dbContext.SaveChangesAsync();
    }

    public async Task<ListViewModel<LogMfsViewModel>> GetLogMfsAsync(LogMfsListInputModel model)
    {
        IQueryable<LogMfsJob> baseQuery = _dbContext.LogMfsJobs;

        if (model.IdPacchetto.HasValue)
        {
            baseQuery = baseQuery.Where(x =>
                x.IdPacchetto == model.IdPacchetto);
        }

        switch (model.StatoLavorazione)
        {
            case StatoLavorazione.Lavorati:
                baseQuery = baseQuery.Where(x => x.DataLavorazione != null);
                break;

            case StatoLavorazione.NonLavorati:
                baseQuery = baseQuery.Where(x => x.DataLavorazione == null);
                break;

            case StatoLavorazione.Tutti:
                break;
        }

        if (!string.IsNullOrWhiteSpace(model.NomeFile))
        {
            baseQuery = baseQuery.Where(x =>
                x.NomeFile != null &&
                x.NomeFile.Contains(model.NomeFile));
        }

        switch (model.OrderBy)
        {
            case "IdLog":
                baseQuery = model.Ascending
                    ? baseQuery.OrderBy(x => x.IdLog)
                    : baseQuery.OrderByDescending(x => x.IdLog);
                break;

            case "DataLog":
                baseQuery = model.Ascending
                    ? baseQuery.OrderBy(x => x.DataLog)
                    : baseQuery.OrderByDescending(x => x.DataLog);
                break;

            case "Pacchetto":
                baseQuery = model.Ascending
                    ? baseQuery.OrderBy(x => x.Pacchetto)
                    : baseQuery.OrderByDescending(x => x.Pacchetto);
                break;

            case "NomeFile":
                baseQuery = model.Ascending
                    ? baseQuery.OrderBy(x => x.NomeFile)
                    : baseQuery.OrderByDescending(x => x.NomeFile);
                break;

            case "DataCreazione":
                baseQuery = model.Ascending
                    ? baseQuery.OrderBy(x => x.DataCreazione)
                    : baseQuery.OrderByDescending(x => x.DataCreazione);
                break;

            case "DataLavorazione":
                baseQuery = model.Ascending
                    ? baseQuery.OrderBy(x => x.DataLavorazione)
                    : baseQuery.OrderByDescending(x => x.DataLavorazione);
                break;

            default:
                baseQuery = baseQuery.OrderByDescending(x => x.IdLog);
                break;
        }

        int totalCount = await baseQuery.CountAsync();

        List<LogMfsViewModel> results = await baseQuery
            .AsNoTracking()
            .Skip(model.Offset)
            .Take(model.Limit)
            .Select(x => new LogMfsViewModel
            {
                IdLog = x.IdLog,
                DataLog = x.DataLog,
                IdPacchetto = x.IdPacchetto,
                Pacchetto = x.Pacchetto,
                Cartella = x.Cartella.Trim(),
                TipoFile = x.TipoFile,
                NomeFile = x.NomeFile,
                DataCreazione = x.DataCreazione,
                DataLavorazione = x.DataLavorazione,
                NomeSchedulazione = x.NomeSchedulazione,
                UltimaEsecuzione = x.UltimaEsecuzione,
                TipoFileValido = x.TipoFileValido,
                TracciatoValido = x.TracciatoValido,
                MessaggioErrore = x.MessaggioErrore
            })
            .ToListAsync();

        return new ListViewModel<LogMfsViewModel>
        {
            Results = results,
            TotalCount = totalCount
        };
    }

    public async Task<IEnumerable<SelectOptionsViewModel>> GetPacchettiLookupAsync()
    {
        return await _dbContext.PacchettiMfs
            .AsNoTracking()
            .OrderBy(x => x.Pacchetto)
            .ThenBy(x => x.Cartella)
            .Select(x => new SelectOptionsViewModel
            {
                Value = x.IdPacchetto.ToString(),
                Text = $"{x.Pacchetto} ({x.Cartella})"
            })
            .ToListAsync();
    }
    public async Task DeleteLogMassivoAsync(List<int> idLog)
    {
        var logs = await _dbContext.LogMfs
            .Where(x => idLog.Contains(x.IdLog))
            .ToListAsync();

        _dbContext.LogMfs.RemoveRange(logs);

        await _dbContext.SaveChangesAsync();
    }

    public async Task SetLavoratoAsync(int idLog)
    {
        var log = await _dbContext.LogMfs
            .FirstOrDefaultAsync(x => x.IdLog == idLog);

        if (log == null)
            return;

        log.DataLavorazione = DateTime.Now;

        await _dbContext.SaveChangesAsync();
    }

    public async Task DeleteLogAsync(int idLog)
    {
        var log = await _dbContext.LogMfs
            .FirstOrDefaultAsync(x => x.IdLog == idLog);

        if (log == null)
            return;

        _dbContext.LogMfs.Remove(log);

        await _dbContext.SaveChangesAsync();
    }

    public async Task<TracciatiConfrontoViewModel> CaricaConfrontoTracciatiAsync(int idLog)
    {
        var log = await _dbContext.LogMfs
            .AsNoTracking()
            .Where(x => x.IdLog == idLog)
            .Select(x => new
            {
                x.IdPacchetto,
                x.TracciatoJson
            })
            .FirstOrDefaultAsync();

        if (log is null)
            return new TracciatiConfrontoViewModel();

        var defaultSheets = await CaricaTracciatoDefaultAsync(log.IdPacchetto);
        var foundSheets = MappaTracciatoTrovato(log.TracciatoJson);

        var risultato = new TracciatiConfrontoResult(defaultSheets, foundSheets);
        return TracciatiConfrontoViewModel.DaRisultato(risultato);
    }

    public async Task<List<FoglioTracciatoResult>> CaricaTracciatoDefaultAsync(int idPacchetto)
    {
        var pacchetto = await _dbContext.PacchettiMfs
            .AsNoTracking()
            .Include(p => p.Fogli)
                .ThenInclude(f => f.Colonne)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.IdPacchetto == idPacchetto);

        var defaultSheets = (pacchetto?.Fogli ?? [])
            .Select(f => new FoglioTracciatoResult(
                f.NomeFoglio,
                (f.Colonne ?? [])
                    .OrderBy(c => c.Ordine)
                    .Select(c => new ColonnaTracciatoResult(c.Source, c.Ordine))
                    .ToList()
            ))
            .ToList();

        return defaultSheets;
    }

    private static List<FoglioTracciatoResult> MappaTracciatoTrovato(string? tracciatoJson)
    {
        if (string.IsNullOrWhiteSpace(tracciatoJson))
            return [];

        var dict = JsonSerializer.Deserialize<Dictionary<string, FoglioRaw>>(
            tracciatoJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (dict is null)
            return [];

        return dict
            .Select(kvp => new FoglioTracciatoResult(
                kvp.Key,
                (kvp.Value?.Colonne ?? [])
                    .Select((nomeCol, idxCol) => new ColonnaTracciatoResult(nomeCol, idxCol + 1))
                    .ToList()
            ))
            .ToList();
    }

    private sealed record FoglioRaw(List<string>? Colonne);

    public async Task<int> AggiornaTracciatoAsync(int idLog)
    {
        var log = await _dbContext.LogMfs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.IdLog == idLog);

        if (log is null)
            throw new InvalidOperationException($"Log {idLog} non trovato.");

        var fogliTrovati = MappaTracciatoTrovato(log.TracciatoJson);

        if (!fogliTrovati.Any())
            throw new InvalidOperationException("Tracciato non presente nel log.");

        var fogliDb = await _dbContext.FogliPacchettiMfs
            .Include(f => f.Colonne)
            .Where(f => f.IdPacchetto == log.IdPacchetto)
            .ToListAsync();

        foreach (var foglioTrovato in fogliTrovati)
        {
            var foglioDb = fogliDb.FirstOrDefault(f =>
                string.Equals(
                    f.NomeFoglio,
                    foglioTrovato.NomeFoglio,
                    StringComparison.OrdinalIgnoreCase));

            if (foglioDb == null)
            {
                foglioDb = new FoglioPacchettoMfs
                {
                    IdPacchetto = log.IdPacchetto,
                    NomeFoglio = foglioTrovato.NomeFoglio,
                    RigaHeader = 1,
                    IsChanged = false
                };

                _dbContext.FogliPacchettiMfs.Add(foglioDb);
                fogliDb.Add(foglioDb);
            }

            foreach (var colonnaTrovata in foglioTrovato.Colonne)
            {
                var colonnaDb = foglioDb.Colonne
                    .FirstOrDefault(c => c.Ordine == colonnaTrovata.Ordine);

                if (colonnaDb == null)
                {
                    foglioDb.Colonne.Add(new ColonnaPacchettoMfs
                    {
                        Ordine = colonnaTrovata.Ordine,
                        Source = colonnaTrovata.Nome,
                        IsChanged = false
                    });

                    continue;
                }

                if (!string.Equals(
                        colonnaDb.Source,
                        colonnaTrovata.Nome,
                        StringComparison.Ordinal))
                {
                    colonnaDb.IsChanged = true;
                    colonnaDb.SourceChange = colonnaTrovata.Nome;
                }
            }
        }

        return await _dbContext.SaveChangesAsync();
    }
}