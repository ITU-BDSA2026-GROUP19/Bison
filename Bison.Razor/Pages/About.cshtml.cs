using Microsoft.AspNetCore.Mvc.RazorPages;
using Bison.Infrastructure;
using Bison.Core;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Bison.Razor.Pages;

/// Page model for the "About Me" page. Shows the logged-in user's own
/// observations, comments and proposals, and handles the Forget Me function.

[Authorize]
public class AboutModel : PageModel
{
    private readonly IObservationService _service;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;

    // The DbContext is injected directly so Forget Me can run in a single transaction.
    private readonly BisonDBContext _context;
    public List<ObservationViewModel> Observations { get; set; } = new();
    public List<ObservationViewModel> Comments { get; set; } = new();
    public List<ProposalViewModel> Proposals { get; set; } = new();
    public int CurrentPage {get; set; }
    
    [BindProperty]
    public IFormFile? ImageFile { get; set; }

    [BindProperty]
    public string? PictureLicense { get; set; }

    public AboutModel(IObservationService service, 
        UserManager<IdentityUser> userManager, 
        SignInManager<IdentityUser> signInManager,
        BisonDBContext context)
    {
        _service = service;
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
    }

    public async Task<IActionResult> OnGet([FromQuery] int page)
    {
        if (page < 1)
        {
            page = 1;
        }

        CurrentPage = page;

        var authorEmail = User.FindFirstValue(ClaimTypes.Email);
        var author = User.FindFirstValue(ClaimTypes.Name);

        if (!string.IsNullOrEmpty(authorEmail) && !string.IsNullOrEmpty(author))
        {
            // Observations are looked up by author name, while comments and proposals use the email.
            Observations = await _service.GetObservationsFromAuthor(author, page);
            Comments = await _service.GetCommentsFromAuthor(authorEmail, page);
            Proposals = await _service.GetProposalsFromAuthor(authorEmail, page);
        }
        else
        {
            return Forbid();
        }

        return Page();
    }
        public async Task<IActionResult> OnPostUploadPictureAsync(int id)
    {
        if (ImageFile == null || string.IsNullOrEmpty(PictureLicense))
        {
            return RedirectToPage("/About");
        }

        var authorEmail = User.FindFirstValue(ClaimTypes.Email);

        if (string.IsNullOrEmpty(authorEmail))
        {
            return Forbid();
        }

        bool success = await _service.AddPictureToObservationAsync(id, authorEmail, ImageFile, PictureLicense);

        if (!success)
        {
            return BadRequest("Could not upload picture.");
        }

        return RedirectToPage("/About");
    }
    /// Deletes the user's account. If keepObservations is true, observations are
    /// kept and moved to an anonymous "Deleted user" author. Otherwise all of the
    /// user's posts are deleted. Comments and proposals are deleted in both cases.
    public async Task<IActionResult> OnPostForgetMeAsync(bool keepObservations)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
        {
            return Forbid();
        }

        if (string.IsNullOrEmpty(user.Email))
        {
            return Forbid();
        }

        // The domain data and the Identity user are deleted in one transaction,
        // so either both are removed or nothing is.
        await using var transaction = await _context.Database.BeginTransactionAsync();
        
        await _service.ForgetAuthorAsync(user.Email, keepObservations);

        var result = await _userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            await transaction.RollbackAsync();
            return Forbid();
        }
        await transaction.CommitAsync();

        await _signInManager.SignOutAsync();

        return RedirectToPage("/Public");
    }
}