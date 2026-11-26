namespace EbWeb.Models.Common.Services.Application;

public interface IEmailService
{
    public Task SendAsync(IEnumerable<string> destinatari, string oggetto, string corpo, bool isHtml = false);
}