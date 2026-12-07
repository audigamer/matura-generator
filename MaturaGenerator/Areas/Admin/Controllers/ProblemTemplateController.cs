using MaturaGenerator.Data;
using MaturaGenerator.Evaluation;
using MaturaGenerator.Models.ViewModels;
using MaturaGenerator.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MaturaGenerator.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = IdentitySeeder.AdminRole)]
public class ProblemTemplateController(
    IProblemTemplateService templateService,
    IProblemGroupService groupService,
    IRuleEvaluator ruleEvaluator) : Controller
{
    public async Task<IActionResult> Index([FromQuery] ListFilterQuery filter) =>
        View(await templateService.GetPagedTemplatesAsync(filter));

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new ProblemTemplateViewModel
        {
            AvailableGroups = await groupService.GetGroupSelectListAsync()
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProblemTemplateViewModel model)
    {
        ValidateStatements(model);
        ValidateRules(model);

        if (!ModelState.IsValid)
        {
            model.AvailableGroups = await groupService.GetGroupSelectListAsync();
            return View(model);
        }

        await templateService.CreateTemplateAsync(model);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await templateService.GetTemplateForEditAsync(id);
        if (model == null)
        {
            return NotFound();
        }

        model.AvailableGroups = await groupService.GetGroupSelectListAsync();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProblemTemplateViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        ValidateStatements(model);
        ValidateRules(model);

        if (!ModelState.IsValid)
        {
            model.AvailableGroups = await groupService.GetGroupSelectListAsync();
            return View(model);
        }

        var updated = await templateService.UpdateTemplateAsync(id, model);
        if (!updated)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await templateService.DeleteTemplateAsync(id);
        return RedirectToAction(nameof(Index));
    }

    private void ValidateStatements(ProblemTemplateViewModel model)
    {
        if (!model.Statements.Any(s => !string.IsNullOrWhiteSpace(s)))
        {
            ModelState.AddModelError(nameof(model.Statements), "Въведете поне едно условие.");
        }
    }

    private void ValidateRules(ProblemTemplateViewModel model)
    {
        for (int i = 0; i < model.Rules.Count; i++)
        {
            var error = ruleEvaluator.ValidateRule(model.Rules[i]);
            if (error != null)
            {
                ModelState.AddModelError($"Rules[{i}]", $"Невалиден синтаксис на правило: {error}");
            }
        }
    }
}
