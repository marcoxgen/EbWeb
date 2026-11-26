namespace EbWeb.Models.ControlliUatu.Options;

public class ControlliUatuOptions
{
    public int PerPage { get; set; }
    public int PrioritaAlert { get; set; }
    public int SogliaAlert { get; set; }
    public List<string> DestinatariAlert { get; set; } = [];

    public LogMfsOptions LogMfs { get; set; } = new();
}

public class LogMfsOptions
{
    public int PerPage { get; set; }

    public LogMfsOrderOptions Order { get; set; } = new();
}

public class LogMfsOrderOptions
{
    public string By { get; set; } = default!;
    public bool Ascending { get; set; }
    public string[] Allow { get; set; } = [];
}