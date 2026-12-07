using MaturaGenerator.Data;
using MaturaGenerator.Models.ViewModels;
using MaturaGenerator.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaturaGenerator.Controllers;

public class ProblemGroupController(IProblemGroupService groupService) : Controller
{
    public async Task<IActionResult> Index([FromQuery] ListFilterQuery filter) =>
        View(await groupService.GetPagedGroupsAsync(filter));

    [HttpGet]
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public async Task<IActionResult> Create() =>
        View(await groupService.CreateEmptyViewModelAsync());

    [HttpPost]
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProblemGroupViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var fresh = await groupService.CreateEmptyViewModelAsync();
            model.AvailableTemplates = fresh.AvailableTemplates;
            return View(model);
        }

        await groupService.CreateGroupAsync(model);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await groupService.GetGroupForEditAsync(id);
        if (model == null) return NotFound();

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProblemGroupViewModel model)
    {
        if (id != model.Id) return NotFound();

        if (!ModelState.IsValid)
        {
            var fresh = await groupService.CreateEmptyViewModelAsync();
            model.AvailableTemplates = fresh.AvailableTemplates;
            return View(model);
        }

        var updated = await groupService.UpdateGroupAsync(id, model);
        if (!updated) return NotFound();

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await groupService.DeleteGroupAsync(id);
        return RedirectToAction(nameof(Index));
    }
}
