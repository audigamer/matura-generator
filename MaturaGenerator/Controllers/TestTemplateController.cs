using MaturaGenerator.Data;
using MaturaGenerator.Models.ViewModels;
using MaturaGenerator.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaturaGenerator.Controllers;

public class TestTemplateController(
    ITestTemplateService testTemplateService,
    IProblemGroupService groupService) : Controller
{
    public async Task<IActionResult> Index([FromQuery] ListFilterQuery filter) =>
        View(await testTemplateService.GetPagedAsync(filter));

    [HttpGet]
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public async Task<IActionResult> Create() =>
        View(await testTemplateService.CreateEmptyViewModelAsync());

    [HttpPost]
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TestTemplateViewModel model)
    {
        if (!model.SelectedGroupIds.Any(id => id > 0))
        {
            ModelState.AddModelError(nameof(model.SelectedGroupIds), "Добавете поне една група задачи в теста.");
        }

        if (!ModelState.IsValid)
        {
            model.AvailableGroups = await groupService.GetGroupSelectListAsync();
            return View(model);
        }

        await testTemplateService.CreateAsync(model);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await testTemplateService.GetForEditAsync(id);
        if (model == null) return NotFound();

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TestTemplateViewModel model)
    {
        if (id != model.Id) return NotFound();

        if (!model.SelectedGroupIds.Any(gId => gId > 0))
        {
            ModelState.AddModelError(nameof(model.SelectedGroupIds), "Добавете поне една група задачи в теста.");
        }

        if (!ModelState.IsValid)
        {
            model.AvailableGroups = await groupService.GetGroupSelectListAsync();
            return View(model);
        }

        var updated = await testTemplateService.UpdateAsync(id, model);
        if (!updated) return NotFound();

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await testTemplateService.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
    }
}
