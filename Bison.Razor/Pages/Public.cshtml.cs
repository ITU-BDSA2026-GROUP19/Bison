using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Bison.Core;
using Bison.Infrastructure;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace Bison.Razor.Pages;

// Page model for the public timeline at "/". Anyone can view it, but only 
// logged-in users can create observations or upload pictures.
public class PublicModel : PageModel
{
    private readonly IObservationService _service;
    public List<ObservationViewModel> Observations { get; set; } = new();
    public List<Taxon> Taxons { get; set; } = new();
    public int CurrentPage {get; set; }
    public int? SelectedTaxonId { get; set; }

// Values from the create-observation form. They are bound automatically on POST.

    [BindProperty]
    public string ObservationText { get; set; } = "";

    [BindProperty]
    public int NewObservationTaxonId { get; set; }

    [BindProperty]
    public IFormFile? ImageFile { get; set; }

    [BindProperty]
    public string? PictureLicense { get; set; }

    public PublicModel(IObservationService service)
    {
        _service = service;
    }

    /// Loads one page of observations. If a taxonId is given, only observations
    /// within that taxon (including its sub-taxa) are shown.
    public async Task<IActionResult> OnGet([FromQuery] int page, int? taxonId)
    {
        // Invalid page numbers fall back to the first page.
        if (page < 1)
        {
            page = 1;
        }
        
        Taxons = await _service.GetTaxons();

        CurrentPage = page;

        // Filtering goes through the Dafny-verified filter in TaxonFilterService.
        if (taxonId != null)
        {
            SelectedTaxonId = taxonId;
            Observations = await _service.GetObservationsByTaxon(taxonId.Value, page);
        }
        else
        {
            Observations = await _service.GetObservations(page);
        }
        return Page();
    }

    /// Creates a new observation for the logged-in user. Challenge() sends
    /// anonymous users to the login page, while Forbid() is used when the user
    /// is logged in but has no email claim.
    public async Task<IActionResult> OnPostCreateObservationAsync()
    {
        if (!User.Identity?.IsAuthenticated ?? true)
            return Challenge();

        var authorEmail = User.FindFirstValue(ClaimTypes.Email);

        if (string.IsNullOrEmpty(authorEmail))
            return Forbid();

        bool success = await _service.CreateObservation(
            authorEmail,
            ObservationText,
            NewObservationTaxonId,
            ImageFile,
            PictureLicense
        );
        // On failure the page is rendered again, so the data it needs has to be reloaded here.
        if (!success)
        {
            Taxons = await _service.GetTaxons();
            Observations = await _service.GetObservations(1);
            CurrentPage = 1;
            return Page();
        }
        // Redirect after a successful post so refreshing the page does not submit the form twice.
        return RedirectToPage("/Public");
    }

    /// Handles picture uploads from the _Observation partial. The service checks
    /// that the user owns the observation. Page and taxonId are passed back so
    /// the user returns to the same place in the timeline.
    public async Task<IActionResult> OnPostUploadPictureAsync(int id, int page, int? taxonId)
    {
        if (!User.Identity?.IsAuthenticated ?? true)
            return Challenge();

        if (ImageFile == null)
            return RedirectToPage("/Public", new { page, taxonId });

        if (string.IsNullOrEmpty(PictureLicense))
            return BadRequest("Picture license is required.");

        var authorEmail = User.FindFirstValue(ClaimTypes.Email);

        if (string.IsNullOrEmpty(authorEmail))
            return Forbid();

        bool success = await _service.AddPictureToObservationAsync(id, authorEmail, ImageFile, PictureLicense);

        if (!success)
            return BadRequest("Could not upload picture.");

        return RedirectToPage("/Public",new { page, taxonId });
    }
}
