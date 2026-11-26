using EbWeb.Models.Common.Options;

namespace EbWeb.Models.IndirizzarioNeb.Options;

public class IndirizzarioNebOptions : SecurityOptions
{
    public int LimitStep { get; set; }
    public bool Escluso { get; set; }
    public IndirizzarioNebOrderOptions Order { get; set; } = default!;
}

public class IndirizzarioNebOrderOptions
{
    public string By { get; set; } = default!;
    public bool Ascending { get; set; }
    public string[] Allow { get; set; } = [];
}