using ClosedXML.Excel;
using EbWeb.Models.Common.Services.Application;
using EbWeb.Models.IndirizzarioNeb.Entities;
using EbWeb.Models.IndirizzarioNeb.Enums;
using EbWeb.Models.IndirizzarioNeb.InputModels;
using EbWeb.Models.IndirizzarioNeb.Results;
using EbWeb.Models.IndirizzarioNeb.Services.Infrastructure;
using EbWeb.Models.IndirizzarioNeb.ViewModels;
using FuzzySharp;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace EbWeb.Models.IndirizzarioNeb.Services.Application;

public class EFCoreIndirizzarioNebService : IIndirizzarioNebService
{
    private readonly IndirizzarioNebDbContext _dbContext;
    private readonly IUserService _userService;
    private readonly AddressDictionaryNormalizer _addressNormalizer;

    public EFCoreIndirizzarioNebService(
        IndirizzarioNebDbContext dbContext,
        IUserService userService,
        AddressDictionaryNormalizer addressNormalizer)
    {
        _dbContext = dbContext;
        _userService = userService;
        _addressNormalizer = addressNormalizer;
    }

    public async Task<ListViewModel<SocioSpedizioneViewModel>> GetIndirizzarioNebAsync(IndirizzarioNebListInputModel model)
    {
        IQueryable<SocioSpedizione> baseQuery = _dbContext.SociSpedizioni
            .AsNoTracking()
            .Include(s => s.Destinatari)
                .ThenInclude(d => d.Socio)
            .Where(s => s.Destinatari.Any(d => d.Flag_Attivo))
            .OrderBy(s => s.Id_Spedizione);

        if (!string.IsNullOrWhiteSpace(model.Search))
        {
            if (int.TryParse(model.Search, out int nag))
            {
                baseQuery = baseQuery.Where(s =>
                    s.Destinatari.Any(d => d.NAG_Destinatario == nag));
            }
            else
            {
                baseQuery = baseQuery.Where(s =>
                    s.Destinatari.Any(d =>
                        d.Socio.Intestazione.StartsWith(model.Search)));
            }
        }
        baseQuery = baseQuery.OrderBy(s => s.Id_Spedizione);

        int totalCount = await baseQuery.CountAsync();

        var spedizioni = await baseQuery
            .Skip(model.Offset)
            .Take(model.Limit)
            .ToListAsync();

        var nagDestinatari = spedizioni
            .SelectMany(s => s.Destinatari)
            .Where(d => d.Flag_Attivo)
            .Select(d => d.NAG_Destinatario)
            .Distinct()
            .ToList();

        var tipiForzatura = await _dbContext.TipiForzatura
            .AsNoTracking()
            .OrderBy(t => t.Id_Tipo_Forzatura)
            .ToListAsync();

        var forzatureLookup =
            await GetForzatureLookupAsync(nagDestinatari);

        var results = spedizioni
            .Select(s => new SocioSpedizioneViewModel
            {
                IdSpedizione = s.Id_Spedizione,

                Destinatari = s.Destinatari
                    .Where(d => d.Flag_Attivo)
                    .Select(d =>
                    {
                        var socio = new SocioViewModel
                        {
                            IdDestinatario = d.Id_Destinatario,
                            NAG = d.NAG_Destinatario,
                            Intestazione = d.Socio.Intestazione,
                            Data_Ammissione = d.Socio.Data_Ammissione,
                            Piazza_Cod = d.Socio.Piazza_Cod,
                            Piazza_Des = d.Socio.Piazza_Des,
                            RES_Indirizzo = d.Socio.RES_Indirizzo,
                            RES_CAP = d.Socio.RES_CAP,
                            RES_Comune = d.Socio.RES_Comune,
                            RES_Prov = d.Socio.RES_Prov,
                            Principale = d.Flag_Principale
                        };

                        socio.Forzature = BuildForzature(
                            socio.NAG,
                            tipiForzatura,
                            forzatureLookup);

                        return socio;
                    })
                    .ToList()
            })
            .ToList();

        return new ListViewModel<SocioSpedizioneViewModel>
        {
            Results = results,
            TotalCount = totalCount
        };
    }

    private async Task<ILookup<int, int>> GetForzatureLookupAsync(IEnumerable<int> nagSoci)
    {
        var forzature = await _dbContext.SociForzature
            .AsNoTracking()
            .Where(f => nagSoci.Contains(f.NAG))
            .Select(f => new
            {
                f.NAG,
                f.Id_Tipo_Forzatura
            })
            .ToListAsync();

        return forzature.ToLookup(
            f => f.NAG,
            f => f.Id_Tipo_Forzatura);
    }

    private List<ForzaturaViewModel> BuildForzature(
        int nag,
        IEnumerable<TipoForzatura> tipiForzatura,
        ILookup<int, int> forzatureLookup)
    {
        return tipiForzatura
            .Select(tipo => new ForzaturaViewModel
            {
                IdTipoForzatura = (TipoForzaturaEnum)tipo.Id_Tipo_Forzatura,
                DesTipoForzatura = tipo.Des_Tipo_Forzatura,
                Attiva = forzatureLookup[nag]
                    .Contains(tipo.Id_Tipo_Forzatura)
            })
            .OrderBy(f => f.IdTipoForzatura)
            .ToList();
    }

    public async Task<List<GruppoSociViewModel>> TrovaGruppiEsattiAsync()
    {
        var soci = await GetSociDaCollegareAsync();

        var gruppi = soci
            .Where(x => !string.IsNullOrWhiteSpace(x.ChiaveNormalizzata))
            .GroupBy(x => x.ChiaveNormalizzata)
            .Where(g => g.Count() > 1)
            .Select(g => new GruppoSociViewModel
            {
                ChiaveGruppo = g.Key,
                Soci = g.ToList()
            })
            .ToList();

        await AggiungiLegamiAsync(gruppi);

        foreach (var gruppo in gruppi)
        {
            var nagConLegame = gruppo.Legami
                .SelectMany(l => new[] { l.NagPrincipale, l.NagCollegato })
                .Distinct()
                .ToHashSet();

            gruppo.Soci = gruppo.Soci
                .Where(s => nagConLegame.Contains(s.NAG))
                .ToList();
        }

        return gruppi
            .Where(g => g.Soci.Count > 1)
            .ToList();
    }

    private async Task AggiungiLegamiAsync(List<GruppoSociViewModel> gruppi)
    {
        var tuttiNag = gruppi
            .SelectMany(g => g.Soci)
            .Select(s => s.NAG)
            .Distinct()
            .ToList();

        var legami = await _dbContext.LegamiAnagrafici
            .Include(l => l.Legame)
            .AsNoTracking()
            .Where(l =>
                l.Stato_cod == 0 &&
                l.Collegamento_Cod != "HZZ" &&
                (tuttiNag.Contains(l.Nag_Principale) || tuttiNag.Contains(l.Nag_Collegato)))
            .ToListAsync();

        var primo = legami.FirstOrDefault();

        foreach (var gruppo in gruppi)
        {
            var nagGruppo = gruppo.Soci
                .Select(s => s.NAG)
                .ToHashSet();

            gruppo.Legami = legami
                .Where(l =>
                    nagGruppo.Contains(l.Nag_Principale) &&
                    nagGruppo.Contains(l.Nag_Collegato))
                .GroupBy(l => new
                {
                    Nag1 = Math.Min(l.Nag_Principale, l.Nag_Collegato),
                    Nag2 = Math.Max(l.Nag_Principale, l.Nag_Collegato),
                    l.Collegamento_Cod
                })
                .Select(g =>
                {
                    var primo = g.First();

                    return new LegameViewModel
                    {
                        NagPrincipale = primo.Nag_Principale,
                        NagCollegato = primo.Nag_Collegato,
                        CollegamentoCod = primo.Collegamento_Cod,
                        CollegamentoDes = primo.Legame?.Collegamento_Des ?? string.Empty,
                        Bidirezionale = g.Count() > 1
                    };
                })
                .ToList();
        }
    }

    public async Task<List<GruppoSociViewModel>> TrovaGruppiFuzzyAsync()
    {
        var soci = await GetSociDaCollegareAsync();

        return RaffinaConFuzzy(soci);
    }

    private async Task<List<SocioCollegamentoViewModel>> GetSociDaCollegareAsync()
    {
        return await _dbContext.SociDaCollegare
            .AsNoTracking()
            .Select(x => new SocioCollegamentoViewModel
            {
                NAG = x.NAG,
                Intestazione = x.Intestazione,
                Data_Ammissione = x.Data_Ammissione,
                RES_Comune = x.RES_Comune,
                RES_CAP = x.RES_CAP,
                ChiaveNormalizzata = x.Chiave_Normalizzata,
                IdSpedizione = x.Id_Spedizione
            })
            .ToListAsync();
    }

    public async Task<List<SocioViewModel>> SearchAsync(string search, bool includeFuoriPiazza = false)
    {
        search = search.Trim();

        var tipiForzatura = await _dbContext.TipiForzatura
            .AsNoTracking()
            .OrderBy(t => t.Id_Tipo_Forzatura)
            .ToListAsync();

        var query = _dbContext.SociNonAssegnati
            .AsNoTracking()
            .Where(x =>
                (x.Intestazione != null &&
                 EF.Functions.Like(x.Intestazione, $"%{search}%"))
                ||
                x.NAG.ToString().StartsWith(search));

        if (!includeFuoriPiazza)
        {
            query = query.Where(x => x.Piazza_Cod == 0);
        }

        var soci = await query
            .OrderBy(x => x.Intestazione)
            .Take(20)
            .ToListAsync();

        var forzatureLookup = await GetForzatureLookupAsync(
            soci.Select(s => s.NAG));

        return soci
            .Select(s => new SocioViewModel
            {
                NAG = s.NAG,
                Intestazione = s.Intestazione,
                Data_Ammissione = s.Data_Ammissione,
                Principale = false,
                MostraPrincipale = false,
                Piazza_Cod = s.Piazza_Cod,
                Piazza_Des = s.Piazza_Des,

                Forzature = BuildForzature(
                    s.NAG,
                    tipiForzatura,
                    forzatureLookup)
            })
            .ToList();
    }

    public async Task<int> PopolaIndirizziNormalizzatiAsync()
    {
        // Carica le regole per la normalizzazione degli indirizzi
        var regoleNormalizzazione = await _dbContext.RegoleNormalizzazione
            .AsNoTracking()
            .ToListAsync();

        // Crea un dizionario per la sostituzione degli alias con i valori corrispondenti
        var dizionarioNormalizzazione = regoleNormalizzazione.ToDictionary(
            r => r.Alias,
            r => r.Valore ?? string.Empty,
            StringComparer.OrdinalIgnoreCase);
        _addressNormalizer.LoadReplacements(dizionarioNormalizzazione);

        int totaleSoci = await _dbContext.SociEffettivi.CountAsync();
        if (totaleSoci == 0)
            return 0;

        DateTime dataElaborazione = DateTime.UtcNow;

        const int pageSize = 2000;
        int recordElaborati = 0;

        for (int skip = 0; skip < totaleSoci; skip += pageSize)
        {
            var batchSoci = await _dbContext.SociEffettivi
                .AsNoTracking()
                .OrderBy(x => x.NAG)
                .Skip(skip)
                .Take(pageSize)
                .Select(x => new
                {
                    x.NAG,
                    x.RES_CAP,
                    x.RES_Comune,
                    x.RES_Indirizzo
                })
                .ToListAsync();

            var nagSoci = batchSoci
                .Select(x => x.NAG)
                .ToList();

            var esistenti = await _dbContext.IndirizziNormalizzati
                .Where(x => nagSoci.Contains(x.NAG))
                .ToDictionaryAsync(x => x.NAG);

            var toAdd = new List<IndirizzoNormalizzato>();

            foreach (var socio in batchSoci)
            {
                string indirizzoNormalizzato =
                    _addressNormalizer.Normalize(socio.RES_Indirizzo);

                string comunePulito =
                    socio.RES_Comune?.Trim().ToUpperInvariant() ?? string.Empty;

                string capPulito =
                    socio.RES_CAP?.Trim() ?? string.Empty;

                string chiaveNormalizzata =
                    $"{comunePulito}|{capPulito}|{indirizzoNormalizzato}";

                if (esistenti.TryGetValue(socio.NAG, out var record))
                {
                    record.Chiave_Normalizzata = chiaveNormalizzata;
                    record.Socio_Attivo = true;
                    record.Ultimo_Aggiornamento = dataElaborazione;
                }
                else
                {
                    toAdd.Add(
                        new IndirizzoNormalizzato
                        {
                            NAG = socio.NAG,
                            Chiave_Normalizzata = chiaveNormalizzata,
                            Socio_Attivo = true,
                            Ultimo_Aggiornamento = dataElaborazione
                        });
                }

                recordElaborati++;
            }

            if (toAdd.Count > 0)
            {
                await _dbContext.IndirizziNormalizzati.AddRangeAsync(toAdd);
            }

            await _dbContext.SaveChangesAsync();
            _dbContext.ChangeTracker.Clear();
        }

        // Raccolgo i NAG dei soci non più presenti
        var nagInattivi = await _dbContext.IndirizziNormalizzati
            .Where(x => x.Ultimo_Aggiornamento < dataElaborazione && x.Socio_Attivo)
            .Select(x => x.NAG)
            .ToListAsync();

        if (nagInattivi.Count > 0)
        {
            // Imposto Socio_Attivo = false sugli indirizzi normalizzati
            await _dbContext.IndirizziNormalizzati
                .Where(x => nagInattivi.Contains(x.NAG))
                .ExecuteUpdateAsync(x => x.SetProperty(i => i.Socio_Attivo, false));

            // Imposto Flag_Attivo = false nei soci destinatari per gli stessi NAG
            await _dbContext.SociDestinatari
                .Where(d => nagInattivi.Contains(d.NAG_Destinatario) && d.Flag_Attivo)
                .ExecuteUpdateAsync(x => x.SetProperty(d => d.Flag_Attivo, false));

            // Trovo le spedizioni in cui il destinatario principale era tra quelli disattivati
            var spedizioni = await _dbContext.SociDestinatari
                .Where(d => nagInattivi.Contains(d.NAG_Destinatario) && d.Flag_Principale)
                .Select(d => d.Id_Spedizione)
                .Distinct()
                .ToListAsync();

            if (spedizioni.Count > 0)
            {
                foreach (var idSpedizione in spedizioni)
                {
                    var destinatariSpedizione = await _dbContext.SociDestinatari
                        .Where(d => d.Id_Spedizione == idSpedizione)
                        .Include(d => d.Socio)
                        .ToListAsync();

                    if (!destinatariSpedizione.Any(d => d.Flag_Attivo && d.Flag_Principale))
                    {
                        var nuovoPrincipale = destinatariSpedizione
                            .Where(d => d.Flag_Attivo)
                            .OrderBy(d => d.Socio.Data_Ammissione)
                            .FirstOrDefault();

                        if (nuovoPrincipale != null)
                        {
                            nuovoPrincipale.Flag_Principale = true;
                        }
                    }
                }

                await _dbContext.SaveChangesAsync();
            }
        }

        return recordElaborati;
    }

    private List<GruppoSociViewModel> RaffinaConFuzzy(List<SocioCollegamentoViewModel> soci)
    {
        var risultato = new List<GruppoSociViewModel>();

        var gruppiPerZona = soci.GroupBy(s => new
        {
            s.RES_CAP,
            Comune = s.RES_Comune?.ToUpper()
        });

        foreach (var gruppoZona in gruppiPerZona)
        {
            var gruppiFuzzy = new List<GruppoSociViewModel>();

            foreach (var socio in gruppoZona)
            {
                if (string.IsNullOrWhiteSpace(socio.ChiaveNormalizzata))
                    continue;

                var parti = socio.ChiaveNormalizzata.Split('|');

                if (parti.Length < 3)
                    continue;

                var indirizzoPuro = parti[2];

                var gruppoEsistente = gruppiFuzzy.FirstOrDefault(g =>
                    Fuzz.TokenSetRatio(g.ChiaveGruppo, indirizzoPuro) >= 90);

                if (gruppoEsistente != null)
                {
                    gruppoEsistente.Soci.Add(socio);
                }
                else
                {
                    gruppiFuzzy.Add(new GruppoSociViewModel
                    {
                        ChiaveGruppo = indirizzoPuro,
                        Soci = new List<SocioCollegamentoViewModel>
                    {
                        socio
                    }
                    });
                }
            }

            risultato.AddRange(
                gruppiFuzzy.Where(g => g.Soci.Count > 1));
        }

        return risultato;
    }

    public async Task<List<ForzaturaViewModel>> GetForzatureAsync(int nag)
    {
        var tipi = await _dbContext.TipiForzatura
            .AsNoTracking()
            .OrderBy(t => t.Id_Tipo_Forzatura)
            .ToListAsync();

        var attive = await _dbContext.SociForzature
            .AsNoTracking()
            .Where(f => f.NAG == nag)
            .ToListAsync();

        var attiveByTipo = attive.ToDictionary(
            f => f.Id_Tipo_Forzatura);

        return tipi
            .Select(tipo =>
            {
                if (attiveByTipo.TryGetValue(
                    tipo.Id_Tipo_Forzatura,
                    out var forzatura))
                {
                    return new ForzaturaViewModel
                    {
                        IdTipoForzatura = (TipoForzaturaEnum)tipo.Id_Tipo_Forzatura,
                        DesTipoForzatura = tipo.Des_Tipo_Forzatura,
                        Attiva = true,
                        Note = forzatura.Note,
                        Indirizzo = forzatura.Indirizzo,
                        CAP = forzatura.CAP,
                        Comune = forzatura.Comune,
                        Prov = forzatura.Prov
                    };
                }

                return new ForzaturaViewModel
                {
                    IdTipoForzatura = (TipoForzaturaEnum)tipo.Id_Tipo_Forzatura,
                    DesTipoForzatura = tipo.Des_Tipo_Forzatura,
                    Attiva = false
                };
            })
            .ToList();
    }

    public async Task<DropValidationResult> SaveDestinatarioAsync(int nag, int? idSpedizione, bool force = false)
    {
        var validation = await ValidateSocioAsync(
            nag,
            idSpedizione);

        if (!validation.Success)
            return validation;

        if (validation.RequireConfirmation && !force)
            return validation;

        await using var tx = await _dbContext.Database.BeginTransactionAsync();

        try
        {
            var now = DateTime.Now;
            var utente = _userService.GetUserName();

            var destinatario = new SocioDestinatario
            {
                NAG_Destinatario = nag,
                Flag_Attivo = true,
                Data_Modifica = now,
                Utente = utente
            };

            if (!idSpedizione.HasValue)
            {
                var nuovaSpedizione = new SocioSpedizione
                {
                    Data_Modifica = now,
                    Utente = utente
                };

                _dbContext.SociSpedizioni.Add(nuovaSpedizione);

                destinatario.Flag_Principale = true;
                destinatario.Spedizione = nuovaSpedizione;
            }
            else
            {
                var giaPresente = await _dbContext.SociDestinatari
                    .AnyAsync(x =>
                        x.Id_Spedizione == idSpedizione.Value &&
                        x.NAG_Destinatario == nag &&
                        x.Flag_Attivo);

                if (giaPresente)
                {
                    return new DropValidationResult
                    {
                        Success = false,
                        Message = "Il destinatario è già presente nella spedizione."
                    };
                }

                destinatario.Id_Spedizione = idSpedizione.Value;
            }

            _dbContext.SociDestinatari.Add(destinatario);

            await _dbContext.SaveChangesAsync();
            await tx.CommitAsync();

            return new DropValidationResult
            {
                Success = true
            };
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();

            return new DropValidationResult
            {
                Success = false,
                Message = ex.Message
            };
        }
    }

    private async Task<DropValidationResult> ValidateSocioAsync(int nag, int? idSpedizione)
    {
        var socio = await _dbContext.SociEffettivi
            .Where(x => x.NAG == nag)
            .Select(x => new
            {
                x.Piazza_Cod
            })
            .FirstOrDefaultAsync();

        if (socio == null)
        {
            return new DropValidationResult
            {
                Success = false,
                RequireConfirmation = false,
                Message = "Socio non trovato."
            };
        }

        var forzatureLookup = await GetForzatureLookupAsync(new[] { nag });
        var forzature = forzatureLookup[nag].ToHashSet();

        if (forzature.Contains((int)TipoForzaturaEnum.ForzaEsclusione) ||
            forzature.Contains((int)TipoForzaturaEnum.ForzaAppXte))
        {
            return new DropValidationResult
            {
                Success = false,
                RequireConfirmation = false,
                Message = "Il socio non può essere inserito in spedizione."
            };
        }

        if (socio.Piazza_Cod != 0 &&
            !forzature.Contains((int)TipoForzaturaEnum.IncludiInvio))
        {
            return new DropValidationResult
            {
                Success = false,
                RequireConfirmation = true,
                Message = "Il socio è fuori piazza. Confermare l'inclusione nella spedizione?"
            };
        }

        // TODO: verifica futura

        return new DropValidationResult
        {
            Success = true,
            RequireConfirmation = false
        };
    }

    public async Task RemoveDestinatarioAsync(int idDestinatario)
    {
        await using var tx =
            await _dbContext.Database.BeginTransactionAsync();

        var destinatario = await _dbContext.SociDestinatari
            .Include(x => x.Socio)
            .FirstOrDefaultAsync(x =>
                x.Id_Destinatario == idDestinatario);

        if (destinatario == null)
            return;

        var destinatariSpedizione = await _dbContext.SociDestinatari
            .Include(x => x.Socio)
            .Where(x =>
                x.Id_Spedizione == destinatario.Id_Spedizione &&
                x.Flag_Attivo)
            .ToListAsync();

        if (destinatariSpedizione.Count == 1)
        {
            var spedizione = await _dbContext.SociSpedizioni
                .FirstOrDefaultAsync(x =>
                    x.Id_Spedizione == destinatario.Id_Spedizione);

            _dbContext.SociDestinatari.Remove(destinatario);

            if (spedizione != null)
                _dbContext.SociSpedizioni.Remove(spedizione);

            await _dbContext.SaveChangesAsync();
            await tx.CommitAsync();

            return;
        }

        bool eraPrincipale = destinatario.Flag_Principale;

        _dbContext.SociDestinatari.Remove(destinatario);

        if (eraPrincipale)
        {
            var nuovoPrincipale = destinatariSpedizione
                .Where(x => x.Id_Destinatario != idDestinatario)
                .OrderBy(x => x.Socio.Data_Ammissione ?? DateOnly.MaxValue)
                .FirstOrDefault();

            if (nuovoPrincipale != null)
            {
                nuovoPrincipale.Flag_Principale = true;
            }
        }

        await _dbContext.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task<bool> SaveForzatureAsync(ForzatureListInputModel input)
    {
        try
        {
            var existingForzature = await _dbContext.SociForzature
                .Where(f => f.NAG == input.Nag)
                .ToListAsync();

            foreach (var item in input.Forzature)
            {
                var dbItem = existingForzature.FirstOrDefault(x => x.Id_Tipo_Forzatura == (int)item.IdTipoForzatura);

                if (item.Attiva)
                {
                    if (dbItem == null)
                    {
                        _dbContext.SociForzature.Add(new SocioForzatura
                        {
                            NAG = input.Nag,
                            Id_Tipo_Forzatura = (int)item.IdTipoForzatura,
                            Note = item.Note,
                            Indirizzo = item.IdTipoForzatura == TipoForzaturaEnum.ForzaIndirizzo ? item.Indirizzo : null,
                            CAP = item.IdTipoForzatura == TipoForzaturaEnum.ForzaIndirizzo ? item.CAP : null,
                            Comune = item.IdTipoForzatura == TipoForzaturaEnum.ForzaIndirizzo ? item.Comune : null,
                            Prov = item.IdTipoForzatura == TipoForzaturaEnum.ForzaIndirizzo ? item.Prov : null
                        });
                    }
                    else
                    {
                        dbItem.Note = item.Note;
                        dbItem.Indirizzo = item.IdTipoForzatura == TipoForzaturaEnum.ForzaIndirizzo ? item.Indirizzo : null;
                        dbItem.CAP = item.IdTipoForzatura == TipoForzaturaEnum.ForzaIndirizzo ? item.CAP : null;
                        dbItem.Comune = item.IdTipoForzatura == TipoForzaturaEnum.ForzaIndirizzo ? item.Comune : null;
                        dbItem.Prov = item.IdTipoForzatura == TipoForzaturaEnum.ForzaIndirizzo ? item.Prov : null;
                    }
                }
                else
                {
                    if (dbItem != null)
                    {
                        _dbContext.SociForzature.Remove(dbItem);
                    }
                }
            }

            await _dbContext.SaveChangesAsync();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
    public async Task<List<SocioSpedizioneViewModel>> GetAllIndirizzarioNebAsync()
    {
        var spedizioni = await _dbContext.SociSpedizioni
            .AsNoTracking()
            .Include(s => s.Destinatari)
                .ThenInclude(d => d.Socio)
            .Where(s => s.Destinatari.Any(d => d.Flag_Attivo))
            .ToListAsync();

        var forzatureIndirizzoDict = await _dbContext.SociForzature
            .AsNoTracking()
            .Where(f => f.Id_Tipo_Forzatura == (int)TipoForzaturaEnum.ForzaIndirizzo)
            .ToDictionaryAsync(f => f.NAG);

        var results = spedizioni
            .Select(s => new SocioSpedizioneViewModel
            {
                IdSpedizione = s.Id_Spedizione,

                Destinatari = s.Destinatari
                    .Where(d => d.Flag_Attivo)
                    .Select(d =>
                    {
                        forzatureIndirizzoDict.TryGetValue(
                            d.NAG_Destinatario,
                            out var forzatura);

                        var forzature = new List<ForzaturaViewModel>();

                        if (forzatura != null)
                        {
                            forzature.Add(new ForzaturaViewModel
                            {
                                IdTipoForzatura = TipoForzaturaEnum.ForzaIndirizzo,
                                Indirizzo = forzatura.Indirizzo,
                                CAP = forzatura.CAP,
                                Comune = forzatura.Comune,
                                Prov = forzatura.Prov
                            });
                        }

                        return new SocioViewModel
                        {
                            IdDestinatario = d.Id_Destinatario,
                            NAG = d.NAG_Destinatario,
                            Intestazione = d.Socio.Intestazione,
                            Data_Ammissione = d.Socio.Data_Ammissione,
                            Piazza_Cod = d.Socio.Piazza_Cod,
                            Piazza_Des = d.Socio.Piazza_Des,
                            RES_Indirizzo = (forzatura?.Indirizzo ?? d.Socio.RES_Indirizzo)?.TrimEnd(),
                            RES_CAP = (forzatura?.CAP ?? d.Socio.RES_CAP),
                            RES_Comune = (forzatura?.Comune ?? d.Socio.RES_Comune)?.TrimEnd(),
                            RES_Prov = forzatura?.Prov ?? d.Socio.RES_Prov,
                            Principale = d.Flag_Principale,
                            Forzature = forzature
                        };
                    })
                    .ToList()
            })
            .ToList();

        var test = results
            .SingleOrDefault(x => x.IdSpedizione == 6435);

        return results;
    }

    public async Task<byte[]> ExportIndirizzarioNebAsync()
    {
        var spedizioni = await GetAllIndirizzarioNebAsync();

        return ExportIndirizzarioNeb(spedizioni);
    }

    private static byte[] ExportIndirizzarioNeb(List<SocioSpedizioneViewModel> spedizioni)
    {
        using var workbook = new XLWorkbook();

        var worksheet = workbook.Worksheets.Add("Indirizzario NEB");

        string[] headers =
        [
            "Data Ammis", "CAG", "NOMIN_1", "CAG_N2", "NOMIN_2", "CAG_N3", "NOMIN_3", "CAG_N4", "NOMIN_4",
            "RES_Indirizzo", "RES_Città", "Res_CAP", "RES_Prov", "tipo socio nomin 1", "tipo socio nomin 2",
            "tipo socio nomin 3", "tipo socio nomin 4", "s/rapp", "S/Rapp con delega"
        ];

        for (int col = 0; col < headers.Length; col++)
        {
            var cell = worksheet.Cell(1, col + 1);
            cell.Value = headers[col];

            if (col == 0 || col >= 13)
            {
                cell.Style.Font.Bold = true;
                cell.Style.Font.Underline = XLFontUnderlineValues.Single;
            }
        }

        int row = 2;
        foreach (var spedizione in spedizioni)
        {
            var principale = spedizione.Destinatari.SingleOrDefault(x => x.Principale);

            if (principale == null)
                continue;

            var altri = spedizione.Destinatari
                .Where(x => !x.Principale)
                .ToList();

            var numeroRighe = Math.Max(1, (altri.Count + 2) / 3);

            for (int i = 0; i < numeroRighe; i++)
            {
                var d2 = altri.ElementAtOrDefault(i * 3);
                var d3 = altri.ElementAtOrDefault(i * 3 + 1);
                var d4 = altri.ElementAtOrDefault(i * 3 + 2);

                worksheet.Cell(row, 1).Value = principale.Data_Ammissione?.ToDateTime(TimeOnly.MinValue);
                worksheet.Cell(row, 2).Value = principale.NAG;
                worksheet.Cell(row, 3).Value = principale.Intestazione;
                worksheet.Cell(row, 4).Value = d2?.NAG;
                worksheet.Cell(row, 5).Value = d2?.Intestazione;
                worksheet.Cell(row, 6).Value = d3?.NAG;
                worksheet.Cell(row, 7).Value = d3?.Intestazione;
                worksheet.Cell(row, 8).Value = d4?.NAG;
                worksheet.Cell(row, 9).Value = d4?.Intestazione;
                worksheet.Cell(row, 10).Value = principale.RES_Indirizzo;
                worksheet.Cell(row, 11).Value = principale.RES_Comune;
                worksheet.Cell(row, 12).Value = principale.RES_CAP;
                worksheet.Cell(row, 13).Value = principale.RES_Prov;

                row++;
            }
        }

        using var stream = new MemoryStream();
        worksheet.Columns().AdjustToContents();
        workbook.SaveAs(stream);

        return stream.ToArray();
    }
}