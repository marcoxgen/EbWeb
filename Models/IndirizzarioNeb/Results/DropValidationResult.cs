
namespace EbWeb.Models.IndirizzarioNeb.Results;

public class DropValidationResult
{
    public bool Success { get; set; }
    public bool RequireConfirmation { get; set; }
    public string? Message { get; set; }
}