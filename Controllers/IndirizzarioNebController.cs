using EbWeb.Models.IndirizzarioNeb.InputModels;
using EbWeb.Models.IndirizzarioNeb.Services.Application;
using EbWeb.Models.IndirizzarioNeb.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EbWeb.Controllers;

[Authorize(Policy = "NebAccess")]
public class IndirizzarioNebController : Controller
{
    private readonly IIndirizzarioNebService _indirizzarioNebService;

    public IndirizzarioNebController(IIndirizzarioNebService indirizzarioNebService)
    {
        _indirizzarioNebService = indirizzarioNebService;
    }

    public async Task<IActionResult> Index(IndirizzarioNebListInputModel input)
    {
        ViewData["Title"] = "Indirizzario Neb";

        ListViewModel<SocioSpedizioneViewModel> sociSpedizioni = await _indirizzarioNebService.GetIndirizzarioNebAsync(input);

        var viewModel = new IndirizzarioNebListViewModel
        {
            SocioSpedizione = sociSpedizioni,
            Input = input
        };

        return View(viewModel);
    }

    public async Task<IActionResult> SociDaCollegare(bool fuzzy = false)
    {
        ViewData["Title"] = "Soci da Collegare";

        var gruppi = fuzzy
            ? await _indirizzarioNebService.TrovaGruppiFuzzyAsync()
            : await _indirizzarioNebService.TrovaGruppiEsattiAsync();

        return View(gruppi);
    }

    [HttpGet]
    public async Task<IActionResult> Search(string term, bool includeFuoriPiazza = false)
    {
        if (string.IsNullOrWhiteSpace(term) || term.Length < 3)
            return Content("");

        var result = await _indirizzarioNebService.SearchAsync(term, includeFuoriPiazza);

        return PartialView("_SociSearchResults", result);
    }

    [HttpGet]
    public async Task<IActionResult> PopolaIndirizziNormalizzati()
        {
        try
        {
            int elaborati = await _indirizzarioNebService.PopolaIndirizziNormalizzatiAsync();
            TempData["SuccessMessage"] = $"Indirizzi aggiornati con successo! Elaborati {elaborati} record.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Errore durante l'aggiornamento degli indirizzi: {ex.Message}";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> GetForzature(int nag)
    {
        var forzature = await _indirizzarioNebService.GetForzatureAsync(nag);

        var viewModel = new ForzatureListInputModel
        {
            Nag = nag,
            Forzature = forzature
        };

        return PartialView("_Forzature", viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> SaveDestinatario(int nag, int? idSpedizione, bool force = false)
    {
        var result = await _indirizzarioNebService.SaveDestinatarioAsync(nag, idSpedizione, force);

        return Json(result);
    }

    [HttpPost]
    public async Task<IActionResult> RemoveDestinatario(int idDestinatario)
    {
        await _indirizzarioNebService.RemoveDestinatarioAsync(idDestinatario);

        return Json(new { success = true });
    }

    [HttpPost]
    public async Task<IActionResult> SaveForzature(ForzatureListInputModel input)
    {
        if (input == null || input.Nag <= 0)
        {
            return Json(new { success = false, message = "Dati non validi." });
        }

        bool saved = await _indirizzarioNebService.SaveForzatureAsync(input);

        if (saved)
        {
            return Json(new { success = true, nag = input.Nag });
        }

        return Json(new { success = false, message = "Errore durante il salvataggio." });
    }

    [HttpGet]
    public async Task<IActionResult> ExportExcel()
    {
        var fileBytes = await _indirizzarioNebService.ExportIndirizzarioNebAsync();

        return File(
            fileBytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "Indirizzario_NEB.xlsx");
    }
}