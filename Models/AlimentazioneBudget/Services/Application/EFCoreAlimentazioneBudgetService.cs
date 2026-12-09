using EbWeb.Models.AlimentazioneBudget.Entities;
using EbWeb.Models.AlimentazioneBudget.InputModels;
using EbWeb.Models.AlimentazioneBudget.Services.Infrastructure;
using EbWeb.Models.AlimentazioneBudget.ViewModels;
using EbWeb.Models.Common.Services.Application;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace EbWeb.Models.AlimentazioneBudget.Services.Application;

public class EFCoreAlimentazioneBudgetService : IAlimentazioneBudgetService
{
    private readonly AlimentazioneBudgetDbContext _dbContext;
    private readonly IEsecutoreComandiService _esecutoreComandiService;
    private readonly IUserService _userService;

    public EFCoreAlimentazioneBudgetService(AlimentazioneBudgetDbContext dbContext, IEsecutoreComandiService esecutoreComandiService, IUserService userService)
    {
        _dbContext = dbContext;
        _esecutoreComandiService = esecutoreComandiService;
        _userService = userService;
    }

    public async Task<ListViewModel<PubblicazioneBudgetViewModel>> GetPubblicazioniBudgetAsync(PubblicazioneBudgetListInputModel model)
    {
        var baseQuery =
            from p in _dbContext.Pubblicazioni
            join t in _dbContext.TipiPubblicazione
                on p.Tipo_Pubblicazione_Cod equals t.Tipo_Pubblicazione_Cod
            select new PubblicazioneBudgetViewModel
            {
                IdPubblicazione = p.Id_Pubblicazione,
                TipoPubblicazioneCod = p.Tipo_Pubblicazione_Cod,
                TipoPubblicazioneDes = t.Tipo_Pubblicazione_Des,
                DataRiferimento = p.Data_Riferimento,
                FlagStato = p.Flag_Stato,
                DataUltimaLavorazione = p.Data_Ultima_Lavorazione,
                Note = p.Note
            };

        if (model.Anno.HasValue)
        {
            var dataInizio = new DateOnly(model.Anno.Value, 1, 1);
            var dataFine = dataInizio.AddYears(1);

            baseQuery = baseQuery.Where(x =>
                x.DataRiferimento >= dataInizio && x.DataRiferimento < dataFine);
        }

        baseQuery = (model.OrderBy, model.Ascending) switch
        {
            ("DataRiferimento", true) => baseQuery.OrderBy(x => x.DataRiferimento),
            ("DataRiferimento", false) => baseQuery.OrderByDescending(x => x.DataRiferimento),
            ("DataUltimaLavorazione", true) => baseQuery.OrderBy(x => x.DataUltimaLavorazione),
            ("DataUltimaLavorazione", false) => baseQuery.OrderByDescending(x => x.DataUltimaLavorazione),
            _ => baseQuery.OrderByDescending(x => x.DataRiferimento)
        };

        IQueryable<PubblicazioneBudgetViewModel> queryLinq =
            baseQuery.AsNoTracking();

        List<PubblicazioneBudgetViewModel> results = await queryLinq
            .Skip(model.Offset)
            .Take(model.Limit)
            .ToListAsync();

        int totalCount = await queryLinq.CountAsync();

        return new ListViewModel<PubblicazioneBudgetViewModel>
        {
            Results = results,
            TotalCount = totalCount
        };
    }

    public async Task<List<int>> GetAnniPubblicazioniAsync()
    {
        return await _dbContext.Pubblicazioni
            .AsNoTracking()
            .Select(p => p.Data_Riferimento.Year)
            .Distinct()
            .OrderByDescending(anno => anno)
            .ToListAsync();
    }

    public async Task<AzionePubblicazioneListViewModel> GetAzioniPubblicazioneIdAsync(int idPubblicazione)
    {
        var pubblicazione = await (
            from p in _dbContext.Pubblicazioni
            join tp in _dbContext.TipiPubblicazione
                on p.Tipo_Pubblicazione_Cod equals tp.Tipo_Pubblicazione_Cod
            where p.Id_Pubblicazione == idPubblicazione
            select new { p, tp })
            .AsNoTracking()
            .FirstOrDefaultAsync();

        var azioni = await _dbContext.AzioniPubblicazione
            .AsNoTracking()
            .Where(a => a.Id_Pubblicazione == idPubblicazione)
            .OrderBy(a => a.Ordine)
            .ToListAsync();

        return new AzionePubblicazioneListViewModel
        {
            IdPubblicazione = idPubblicazione,
            TipoPubblicazioneCod = pubblicazione.p.Tipo_Pubblicazione_Cod,
            TipoPubblicazioneDes = pubblicazione.tp.Tipo_Pubblicazione_Des,
            DataRiferimento = pubblicazione.p.Data_Riferimento,

            Azioni = new ListViewModel<AzionePubblicazioneViewModel>
            {
                TotalCount = azioni.Count,
                Results = azioni
                    .Select(a => AzionePubblicazioneViewModel.FromEntity(a))
                    .ToList()
            }
        };
    }

    public async Task<AzionePubblicazioneViewModel> GetAzionePubblicazioneAsync(int idAzione)
    {
        var entity = await _dbContext.AzioniPubblicazione
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id_Azione == idAzione);

        if (entity == null)
            return null;

        return AzionePubblicazioneViewModel.FromEntity(entity);
    }

    public async Task<bool> CreatePubblicazioneAsync(char tipoCod, DateOnly dataRiferimento)
    {
        if (await _dbContext.Pubblicazioni
            .AnyAsync(p => p.Tipo_Pubblicazione_Cod == tipoCod &&
                           p.Data_Riferimento == dataRiferimento))
        {
            return false;
        }

        var pubblicazione = new Pubblicazione
        {
            Tipo_Pubblicazione_Cod = tipoCod,
            Data_Riferimento = dataRiferimento,
            Flag_Stato = false,
            Data_Ultima_Lavorazione = DateTime.Now,
        };

        _dbContext.Pubblicazioni.Add(pubblicazione);

        await _dbContext.SaveChangesAsync();

        var tasksPubblicazione = await _dbContext.TasksPubblicazione
            .Join(
                _dbContext.TemplateTasks,
                tp => tp.Id_Task,
                t => t.Id_Task,
                (tp, t) => new { tp, t }
            )
            .Where(x => x.tp.Tipo_Pubblicazione_Cod == tipoCod
                        && x.t.Abilitato == true)
            .GroupJoin(
                _dbContext.DipendenzeTasks
                    .Join(
                        _dbContext.TemplateTasks.Where(t => t.Abilitato == true),
                        dt => dt.Id_Task_Predecessore,
                        t => t.Id_Task,
                        (dt, t) => dt
                    ),
                x => x.tp.Id_Task,
                dt => dt.Id_Task_Successore,
                (x, dtGroup) => new
                {
                    Id_Task = x.tp.Id_Task,
                    Id_Database = x.t.Id_Database,
                    Flag_Esecuzione = !dtGroup.Any()
                }
            )
            .ToListAsync();

        foreach (var task in tasksPubblicazione)
        {
            int? idDatabaseAnno = null;

            if (task.Id_Database.HasValue)
            {
                idDatabaseAnno = await _dbContext.DatabaseAnni
                    .Where(d =>
                        d.Id_Database == task.Id_Database.Value &&
                        d.Anno == dataRiferimento.Year)
                    .Select(d => (int?)d.Id_Database_Anno)
                    .FirstOrDefaultAsync();
            }

            var azione = new Azione
            {
                Id_Pubblicazione = pubblicazione.Id_Pubblicazione,
                Id_Task = task.Id_Task,
                Flag_Esecuzione = task.Flag_Esecuzione,
                Id_Database_Anno = idDatabaseAnno
            };

            _dbContext.Azioni.Add(azione);
        }

        await _dbContext.SaveChangesAsync();

        return true;
    }

    public async Task SalvaNotaPubblicazioneAsync(int idPubblicazione, string nota)
    {
        var pubblicazione = await _dbContext.Pubblicazioni
            .FirstOrDefaultAsync(x => x.Id_Pubblicazione == idPubblicazione);

        if (pubblicazione == null)
            throw new Exception("Pubblicazione non trovata.");

        pubblicazione.Note = nota;

        await _dbContext.SaveChangesAsync();
    }

    public async Task<bool> DeletePubblicazioneAsync(int idPubblicazione)
    {
        try
        {
            int righeCoinvolte = await _dbContext.Pubblicazioni
                .Where(p => p.Id_Pubblicazione == idPubblicazione)
                .ExecuteDeleteAsync();

            return righeCoinvolte > 0;
        }
        catch (Exception ex)
        {
            throw new Exception($"Errore durante la cancellazione della pubblicazione ID {idPubblicazione}.", ex);
        }
    }

    public async Task<SqlExecutionResult> EseguiAzioneAsync(int idAzione)
    {
        var risultato = new SqlExecutionResult();

        // Leggo i dati dell'azione dalla vista
        var datiVista = await _dbContext.AzioniPubblicazione
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id_Azione == idAzione);

        if (datiVista == null) throw new KeyNotFoundException("Azione non trovata nella vista.");

        // Preparo i dati per il salvataggio finale nella tabella
        string? messaggioFinale = null;
        string? risultatiJson = null;

        try
        {
            // Formattazione comando con i parametri estratti dalla vista
            string comandoFormattato = datiVista.Comando;
            if (!string.IsNullOrWhiteSpace(comandoFormattato))
            {
                comandoFormattato = comandoFormattato
                    .Replace("@DataRif", $"'{datiVista.DataRif:yyyy-MM-dd}'")
                    .Replace("@TipoPub", $"'{datiVista.TipoPub}'");
            }

            // Esecuzione SQL
            var sqlResult = await _esecutoreComandiService.EseguiComandoDinamicoAsync(datiVista.Nome_Database, comandoFormattato);

            messaggioFinale = sqlResult.MessagesText;
            risultato.Messaggio = sqlResult.MessagesText;

            if (sqlResult.HasResults)
            {
                // Se risultati di più query prende solo ultima
                var ultimaTabella = sqlResult.ResultSets[^1];
                var righeConvertite = ConvertiDataTableInLista(ultimaTabella);

                risultatiJson = System.Text.Json.JsonSerializer.Serialize(righeConvertite);
                risultato.Colonne = ultimaTabella.Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToList();
                risultato.Righe = righeConvertite;
            }
            else
            {
                risultato.Colonne = new List<string>();
                risultato.Righe = new List<Dictionary<string, object>>();
            }
        }
        catch (Exception ex)
        {
            messaggioFinale = $"[ERRORE SERVIZIO] {ex.Message}";

            risultato.Messaggio = messaggioFinale;
            risultato.Colonne = new List<string>();
            risultato.Righe = new List<Dictionary<string, object>>();
        }

        var dataEsecuzione = DateTime.Now;

        // Aggiorno la tabella Azioni con i risultati dell'esecuzione
        await _dbContext.Azioni
            .Where(a => a.Id_Azione == idAzione)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(a => a.Messaggio, messaggioFinale)
                .SetProperty(a => a.Data_Esecuzione, dataEsecuzione)
                .SetProperty(a => a.Risultati, risultatiJson)
                .SetProperty(a => a.Utente, _userService.GetUserName())
            );

        // Aggiorno la tabella Pubblicazioni con la data dell'ultima lavorazione
        await _dbContext.Pubblicazioni
            .Where(p => p.Id_Pubblicazione == datiVista.Id_Pubblicazione)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.Data_Ultima_Lavorazione, dataEsecuzione)
            );

        // Modifica esito nelle azioni dipendenti
        var idTaskSuccessori = await _dbContext.DipendenzeTasks
            .Where(dt => dt.Id_Task_Predecessore == datiVista.Id_Task && dt.Tipo_Pubblicazione_Cod == datiVista.TipoPub)
            .Select(dt => dt.Id_Task_Successore)
            .ToListAsync();

        if (idTaskSuccessori.Any())
        {
            await _dbContext.Azioni
                .Where(a => idTaskSuccessori.Contains(a.Id_Task) && a.Id_Pubblicazione == datiVista.Id_Pubblicazione)
                .ExecuteUpdateAsync(setters => setters.SetProperty(a => a.Esito, false));

            risultato.IdAzioniSuccessori = await _dbContext.Azioni
                .Where(a => idTaskSuccessori.Contains(a.Id_Task) && a.Id_Pubblicazione == datiVista.Id_Pubblicazione)
                .Select(a => a.Id_Azione)
                .ToListAsync();
        }

        return risultato;
    }

    public async Task SalvaStatoAzioneAsync(ActionSaveInputModel input)
    {
        var azione = await _dbContext.Azioni
            .Include(a => a.Pubblicazione)
            .FirstOrDefaultAsync(a => a.Id_Azione == input.IdAzione);

        if (azione == null)
        {
            throw new KeyNotFoundException($"Azione con ID {input.IdAzione} non trovata.");
        }

        azione.Note = input.Note;
        azione.Esito = input.Esito;
        azione.Messaggio = input.Messaggio;

        if (!string.IsNullOrWhiteSpace(input.Risultati))
        {
            azione.Risultati = input.Risultati;
        }
        if (!input.Esito || azione.Data_Esecuzione == null)
        {
            azione.Data_Esecuzione = DateTime.Now;
        }

        await _dbContext.SaveChangesAsync();

        await RicalcolaEsitiGerarchiciAsync(azione.Id_Azione);

        int idPubblicazioneCorrente = azione.Id_Pubblicazione;
        char tipoCod = azione.Pubblicazione.Tipo_Pubblicazione_Cod;

        // Cerca tutti i Task successori dell'Azione oggetto di salvataggio
        var idTaskSuccessori = await _dbContext.DipendenzeTasks
            .Where(dt => dt.Id_Task_Predecessore == azione.Id_Task && dt.Tipo_Pubblicazione_Cod == tipoCod)
            .Join(
                _dbContext.Azioni.Where(a => a.Id_Pubblicazione == idPubblicazioneCorrente),
                dt => dt.Id_Task_Successore,
                a => a.Id_Task,
                (dt, a) => dt.Id_Task_Successore
            )
            .Distinct()
            .ToListAsync();

        foreach (var idSuccessore in idTaskSuccessori)
        {
            // Verifica Esito di tutte le Azioni da cui dipendono i Task successori trovati
            bool allPredecessoriTrue = await _dbContext.DipendenzeTasks
                .Where(dt => dt.Id_Task_Successore == idSuccessore && dt.Tipo_Pubblicazione_Cod == tipoCod)
                .Join(_dbContext.Azioni.Where(a => a.Id_Pubblicazione == idPubblicazioneCorrente),
                    dt => dt.Id_Task_Predecessore,
                    a => a.Id_Task,
                    (dt, a) => a)
                .AllAsync(a => a.Esito); // Restituisce true se sono tutti true, false se anche solo uno è false

            // Aggiorna il Flag esecuzione con risulato di tuttiPredecessoriOk
            await _dbContext.Azioni
                .Where(a => a.Id_Task == idSuccessore && a.Id_Pubblicazione == idPubblicazioneCorrente)
                .ExecuteUpdateAsync(setters => setters.SetProperty(a => a.Flag_Esecuzione, allPredecessoriTrue));
        }

        bool tutteLeAzioniOk = await _dbContext.Azioni
            .Where(a => a.Id_Pubblicazione == idPubblicazioneCorrente)
            .AllAsync(a => a.Esito);

        azione.Pubblicazione.Flag_Stato = tutteLeAzioniOk;

        await _dbContext.SaveChangesAsync();
    }

    public async Task RicalcolaEsitiGerarchiciAsync(int idAzione)
    {
        var corrente = await _dbContext.AzioniPubblicazione
            .FirstOrDefaultAsync(x => x.Id_Azione == idAzione);

        while (corrente?.Id_Task_Padre != null)
        {
            var padre = await _dbContext.AzioniPubblicazione
                .FirstOrDefaultAsync(x =>
                    x.Id_Pubblicazione == corrente.Id_Pubblicazione &&
                    x.Id_Task == corrente.Id_Task_Padre);

            if (padre == null)
                break;

            var nuovoEsito = await _dbContext.AzioniPubblicazione
                .Where(x =>
                    x.Id_Pubblicazione == padre.Id_Pubblicazione &&
                    x.Id_Task_Padre == padre.Id_Task)
                .AllAsync(x => x.Esito);

            var azionePadre = await _dbContext.Azioni
                .FindAsync(padre.Id_Azione);

            if (azionePadre == null)
                break;

            if (azionePadre.Esito != nuovoEsito)
            {
                azionePadre.Esito = nuovoEsito;
                await _dbContext.SaveChangesAsync();
            }

            corrente = padre;
        }
    }

    private List<Dictionary<string, object>> ConvertiDataTableInLista(DataTable dt)
    {
        var list = new List<Dictionary<string, object>>();
        foreach (DataRow row in dt.Rows)
        {
            var dict = new Dictionary<string, object>();
            foreach (DataColumn col in dt.Columns)
            {
                dict[col.ColumnName] = row[col] == DBNull.Value ? null : row[col];
            }
            list.Add(dict);
        }
        return list;
    }

    public async Task<List<TipoPubblicazioneLookupViewModel>> GetTipiPubblicazioneLookupAsync()
    {
        return await _dbContext.TipiPubblicazione
            .AsNoTracking()
            .OrderBy(t => t.Tipo_Pubblicazione_Des)
            .Select(t => new TipoPubblicazioneLookupViewModel
            {
                Value = t.Tipo_Pubblicazione_Cod,
                Text = t.Tipo_Pubblicazione_Des
            })
            .ToListAsync();
    }

    public async Task<List<CalendarioDinamicoLookupViewModel>> GetCalendariDinamiciLookupAsync(char tipoCod)
    {
        var query = _dbContext.CalendariDinamici.AsNoTracking();

        if (tipoCod != default)
        {
            query = query.Where(c => c.Tipo_Pubblicazione_Cod == tipoCod);
        }

        query = query.Where(c => !_dbContext.Pubblicazioni
            .Any(p => p.Data_Riferimento == c.Data_Riferimento_Dati &&
                      p.Tipo_Pubblicazione_Cod == c.Tipo_Pubblicazione_Cod));

        var dati = await query
            .OrderBy(c => c.Data_Riferimento_Dati)
            .ToListAsync();

        return dati.Select(c => new CalendarioDinamicoLookupViewModel
        {
            Value = c.Data_Riferimento_Dati.ToString("yyyy-MM-dd"),
            Text = c.Data_Riferimento_Dati.ToString("dd/MM/yyyy"),
            TipoCod = c.Tipo_Pubblicazione_Cod
        })
        .ToList();
    }
}