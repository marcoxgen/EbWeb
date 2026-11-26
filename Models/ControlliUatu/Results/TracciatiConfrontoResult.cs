namespace EbWeb.Models.ControlliUatu.Results;

public record TracciatiConfrontoResult(
    List<FoglioTracciatoResult> DefaultSheets,
    List<FoglioTracciatoResult> FoundSheets)
{
    public TracciatiConfrontoResult() : this([], []) { }
}

public record FoglioTracciatoResult(
    string NomeFoglio,
    List<ColonnaTracciatoResult> Colonne)
{
    public FoglioTracciatoResult() : this(string.Empty, []) { }
}

public record ColonnaTracciatoResult(string Nome, int Ordine);