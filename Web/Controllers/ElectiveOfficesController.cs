using Application.Dtos.ElectiveOffice;
using Application.Interfaces;
using Application.ViewModels.ElectiveOffice;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers;

[Authorize(Roles = "Admin")]
public class ElectiveOfficesController : Controller
{
    private readonly IElectiveOfficeService _electiveOfficeService;

    public ElectiveOfficesController(IElectiveOfficeService electiveOfficeService)
    {
        _electiveOfficeService = electiveOfficeService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var dtos = await _electiveOfficeService.GetAllOfficesAsync();
        var viewModels = dtos.Select(d => new ElectiveOfficeViewModel
        {
            Id = d.Id,
            Name = d.Name,
            Description = d.Description,
            IsActive = d.IsActive,
            CreatedAt = d.CreatedAt,
            UpdatedAt = d.UpdatedAt
        }).ToList();

        return View(viewModels);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreateElectiveOfficeViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateElectiveOfficeViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var dto = new CreateElectiveOfficeDto
        {
            Name = model.Name,
            Description = model.Description
        };

        var result = await _electiveOfficeService.CreateOfficeAsync(dto);
        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error);
            return View(model);
        }

        TempData["SuccessMessage"] = "Puesto electivo creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _electiveOfficeService.GetOfficeByIdAsync(id);
        if (result.IsFailure)
        {
            return NotFound(result.Error);
        }

        var dto = result.Value;
        var model = new EditElectiveOfficeViewModel
        {
            Id = dto.Id,
            Name = dto.Name,
            Description = dto.Description,
            IsActive = dto.IsActive
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditElectiveOfficeViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var dto = new UpdateElectiveOfficeDto
        {
            Id = model.Id,
            Name = model.Name,
            Description = model.Description,
            IsActive = model.IsActive
        };

        var result = await _electiveOfficeService.UpdateOfficeAsync(id, dto);
        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error);
            return View(model);
        }

        TempData["SuccessMessage"] = "Puesto electivo actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _electiveOfficeService.DeleteLogicalAsync(id);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["SuccessMessage"] = "Puesto electivo desactivado correctamente.";
        }

        return RedirectToAction(nameof(Index));
    }
}
