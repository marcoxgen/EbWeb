namespace EbWeb.Models.AlimentazioneBudget.Entities;

public class DatabaseAnno
{
    public int Id_Database_Anno { get; set; }
    public int Id_Database { get; set; }
    public short Anno { get; set; }
    public string Nome_Database { get; set; } = null!;
}