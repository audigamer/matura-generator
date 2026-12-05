using MaturaGenerator.Data;
using MaturaGenerator.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaturaGenerator.Controllers;

public class HomeController(IProblemTemplateService templateService) : Controller
{
    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return View("Hub");
        }

        const int showcasedProblemId = 1;
        
        var sampleTemplateId = await templateService.GetSampleTemplateIdAsync(showcasedProblemId);

        return View(sampleTemplateId);
    }

    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public IActionResult Help()
    {
        return View();
    }
}
