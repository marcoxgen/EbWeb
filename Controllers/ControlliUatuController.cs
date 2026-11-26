using EbWeb.Models.ControlliUatu.InputModels;
using EbWeb.Models.ControlliUatu.ViewModels;
using EbWeb.Models.ControlliUatu.Services.Application;
using Microsoft.AspNetCore.Mvc;

namespace EbWeb.Controllers;

public class ControlliUatuController : Controller
{
    private readonly IControlloUatuService _controlloUatuService;
    public ControlliUatuController(IControlloUatuService controlloUatuService)
    {
        _controlloUatuService = controlloUatuService;
    }

    public async Task<IActionResult> Index()
    {
        var ambiente = HttpContext.Session.GetString("Ambiente") ?? "Svil";

        ViewData["Title"] = "UATU";

        var controlli = await _controlloUatuService.GetControlliUatuAsync();

        var viewModel = new ControlloUatuListViewModel
        {
            IsProd = HttpContext.Session.GetString("Ambiente") == "Prod",
            Controlli = controlli
        };

        return View(viewModel);
    }

    [HttpPost]
    public IActionResult CambiaAmbiente(bool isProd)
    {
        HttpContext.Session.SetString(
            "Ambiente",
            isProd ? "Prod" : "Svil");

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> GetLastRefresh()
    {
        var lastRefresh = await _controlloUatuService.GetLastRefreshAsync();
        return Json(lastRefresh);
    }

    public async Task<IActionResult> Detail(AnomaliaListInputModel input)
    {
        AnomaliaListViewModel viewModel = await _controlloUatuService.GetAnomalieAsync(input);

        if (viewModel == null) return NotFound();

        return View(viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> SaveActionState(AggiornaAzioneInputModel azione)
    {
        try
        {
            var risultato = await _controlloUatuService.AggiornaAzioneAsync(azione);

            return Json(new
            {
                success = true,
                idAzione = risultato.IdAzione,
                dataModifica = risultato.DataModificaFormatted
            });
        }
        catch (Exception ex)
        {
            return Json(new
            {
                success = false,
                message = "Errore durante il salvataggio: " + ex.Message
            });
        }
    }

    [HttpGet]
    public async Task<IActionResult> StoricoAzioni(int idSource, string? chiaveHash)
    {
        ViewBag.DaIndex = string.IsNullOrEmpty(chiaveHash);

        var model = await _controlloUatuService
            .GetStoricoAzioniAsync(idSource, chiaveHash);

        return PartialView("_StoricoAzioni", model);
    }

    [HttpGet]
    public async Task<IActionResult> Eccezione(int idSource, string chiaveHash)
    {
        var viewModel = await _controlloUatuService.GetEccezioneAsync(idSource, chiaveHash);

        if (viewModel == null)
            return NotFound();

        return PartialView("_EccezioneModal", viewModel);
    }

    [HttpPost]
    public async Task<IActionResult> SalvaEccezione(IFormCollection form)
    {
        try
        {
            await _controlloUatuService.SalvaEccezioneAsync(form);

            return Ok();
        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.ToString());
        }
    }

    [HttpPost]
    public async Task<IActionResult> RefreshView()
    {
        await _controlloUatuService.RefreshView();

        TempData["Success"] = "Aggiornamento completato.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> DisableAlert(int idSource)
    {
        await _controlloUatuService.DisableAlertAsync(idSource);

        return Json(new { success = true });
    }

    public async Task<IActionResult> LogMfs(LogMfsListInputModel model)
    {
        var result = await _controlloUatuService.GetLogMfsAsync(model);

        ViewData["Title"] = "Log Mirror FileSpot";

        var viewModel = new LogMfsListViewModel
        {
            LogMfs = result,
            Input = model
        };

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> GetPacchetti()
    {
        return Json(await _controlloUatuService.GetPacchettiLookupAsync());
    }

    [HttpPost]
    public async Task<IActionResult> DeleteLogMassivo(List<int> idLog)
    {
        await _controlloUatuService.DeleteLogMassivoAsync(idLog);

        return Ok();
    }

    [HttpPost]
    public async Task<IActionResult> SetLavorato(int idLog)
    {
        await _controlloUatuService.SetLavoratoAsync(idLog);

        return Ok();
    }

    [HttpPost]
    public async Task<IActionResult> DeleteLog(int idLog)
    {
        await _controlloUatuService.DeleteLogAsync(idLog);

        return Ok();
    }

    [HttpGet]
    public async Task<IActionResult> ConfrontaTracciati(int idLog)
    {
        var vm = await _controlloUatuService.CaricaConfrontoTracciatiAsync(idLog);

        return PartialView("_ConfrontoTracciati", vm);
    }

    [HttpPost]
    public async Task<IActionResult> AggiornaTracciato(int idLog)
    {
        var modifiche = await _controlloUatuService.AggiornaTracciatoAsync(idLog);

        return Ok(modifiche);
    }
}