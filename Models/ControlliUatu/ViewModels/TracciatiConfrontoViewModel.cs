using EbWeb.Models.ControlliUatu.Results;

namespace EbWeb.Models.ControlliUatu.ViewModels;

public sealed class TracciatiConfrontoViewModel
{
    public List<FoglioConfrontoTabVm> Fogli { get; init; } = [];

    public static TracciatiConfrontoViewModel DaRisultato(TracciatiConfrontoResult model)
    {
        var defSheets = model.DefaultSheets ?? [];
        var foundSheets = model.FoundSheets ?? [];

        var chiavi = defSheets.Select(f => Chiave(f.NomeFoglio))
            .Union(foundSheets.Select(f => Chiave(f.NomeFoglio)))
            .Where(k => k.Length > 0)
            .Distinct()
            .ToList();

        var fogli = chiavi.Select(chiave =>
        {
            var defFoglio = defSheets.FirstOrDefault(f => Chiave(f.NomeFoglio) == chiave);
            var foundFoglio = foundSheets.FirstOrDefault(f => Chiave(f.NomeFoglio) == chiave);

            var defCols = defFoglio?.Colonne ?? [];
            var foundCols = foundFoglio?.Colonne ?? [];

            var ordini = defCols.Select(c => c.Ordine)
                .Union(foundCols.Select(c => c.Ordine))
                .Distinct()
                .OrderBy(o => o);

            var righe = ordini.Select(ordine =>
            {
                var dCol = defCols.FirstOrDefault(c => c.Ordine == ordine);
                var fCol = foundCols.FirstOrDefault(c => c.Ordine == ordine);
                var fHaSpazi = HaSpaziAnomali(fCol?.Nome);
                var isOk = dCol is not null && fCol is not null && !fHaSpazi && dCol.Nome == fCol.Nome;

                return new RigaConfrontoColonnaVm
                {
                    Ordine = ordine,
                    NomeDefault = dCol?.Nome,
                    NomeTrovato = fCol?.Nome,
                    HaSpaziTrovato = fHaSpazi,
                    IsOk = isOk
                };
            }).ToList();

            var stato = (defFoglio is not null, foundFoglio is not null) switch
            {
                (true, true) => "OK",
                (true, false) => "Mancante",
                _ => "Extra"
            };

            return new FoglioConfrontoTabVm
            {
                ChiaveFoglio = chiave,
                StatoFoglio = stato,
                DefaultCount = defCols.Count,
                TrovatoCount = foundCols.Count,
                CountSpaziTrovato = foundCols.Count(c => HaSpaziAnomali(c.Nome)),
                Righe = righe
            };
        }).ToList();

        return new TracciatiConfrontoViewModel { Fogli = fogli };
    }

    private static string Chiave(string? s) => (s ?? string.Empty).Trim();

    private static bool HaSpaziAnomali(string? valore) =>
        !string.IsNullOrEmpty(valore) && (valore != valore.Trim() || valore.Contains("  "));

    public static string VisualizzaSpazi(string? valore) =>
        string.IsNullOrEmpty(valore) ? string.Empty : valore.Replace(' ', '␣');
}

public sealed class FoglioConfrontoTabVm
{
    public string ChiaveFoglio { get; init; } = string.Empty;
    public string StatoFoglio { get; init; } = string.Empty;
    public int DefaultCount { get; init; }
    public int TrovatoCount { get; init; }
    public int CountSpaziTrovato { get; init; }
    public List<RigaConfrontoColonnaVm> Righe { get; init; } = [];
}

public sealed class RigaConfrontoColonnaVm
{
    public int Ordine { get; init; }
    public string? NomeDefault { get; init; }
    public string? NomeTrovato { get; init; }
    public bool HaSpaziTrovato { get; init; }
    public bool IsOk { get; init; }
}