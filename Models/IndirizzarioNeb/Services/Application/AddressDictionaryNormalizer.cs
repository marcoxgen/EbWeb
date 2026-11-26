using System.Text.RegularExpressions;

namespace EbWeb.Models.IndirizzarioNeb.Services.Application;

public class AddressDictionaryNormalizer
{
    private Dictionary<string, string> _addressReplacements = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Riceve il dizionario di mapping già pronto (letto dal DB dal servizio chiamante)
    /// </summary>
    public void LoadReplacements(IDictionary<string, string> replacements)
    {
        _addressReplacements = new Dictionary<string, string>(replacements, StringComparer.OrdinalIgnoreCase);
    }

    public string Normalize(string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
            return string.Empty;

        // 1. Pulisce la punteggiatura e porta in maiuscolo
        address = address.ToUpperInvariant();
        address = Regex.Replace(address, @"[^\w\s']", " ");
        address = Regex.Replace(address, @"\s+", " ").Trim();

        // 2. Divide l'indirizzo in singole parole (token)
        var words = address.Split(' ');
        var normalizedWords = new List<string>();

        foreach (var word in words)
        {
            if (_addressReplacements.TryGetValue(word, out string? replacement))
            {
                // Se la sostituzione non è vuota (es. "VLE"), la aggiunge
                if (!string.IsNullOrEmpty(replacement))
                {
                    normalizedWords.Add(replacement);
                }
                // Se è stringa vuota (es. "VIA"), viene scartata
            }
            else
            {
                // Se non è un prefisso codificato, la mantiene inalterata (es. "ROMA", "10")
                normalizedWords.Add(word);
            }
        }

        // 3. Ricompone la stringa pulita
        return string.Join(" ", normalizedWords).Trim();
    }
}