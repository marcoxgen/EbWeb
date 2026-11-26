using EbWeb.Models.Common.Options;

namespace EbWeb.Models.Revisioni.Options;

public class RevisioniOptions : SecurityOptions
{
    public int PerPage { get; set; }
    public string[] ColonneObbligatorie { get; set; } = [];
    public Dictionary<string, string> ValoriRossi { get; set; } = [];
    public string[] ValoriRossiGenerici { get; set; } = [];
    public RevisioniOrderOptions Order { get; set; } = default!;
    }

public class RevisioniOrderOptions
{
    public string By { get; set; } = default!;
    public bool Ascending { get; set; }
    public string[] Allow { get; set; } = [];
}