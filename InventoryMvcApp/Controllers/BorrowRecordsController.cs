using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using InventoryMvcApp.Data;
using InventoryMvcApp.Models;

namespace InventoryMvcApp.Controllers;

public class BorrowRecordsController : Controller
{
    private readonly AppDbContext _context;
    public BorrowRecordsController(AppDbContext context) => _context = context;

    private async Task LoadLists(int? borrowerId = null, int? equipmentId = null)
    {
        ViewBag.Borrowers = new SelectList(
            await _context.Borrowers.ToListAsync(), "Id", "FullName", borrowerId);

        var equipment = await _context.Equipments
            .OrderBy(e => e.ItemName)
            .Select(e => new
            {
                e.Id,
                Label = e.AssetTag + " - " + e.ItemName +
                        " (Available: " + e.AvailableStock + (e.IsOperational ? "" : ", UNDER REPAIR") + ")"
            })
            .ToListAsync();
        ViewBag.Equipment = new SelectList(equipment, "Id", "Label", equipmentId);
    }

    public async Task<IActionResult> Index()
        => View(await _context.BorrowRecords
            .Include(r => r.Borrower)
            .Include(r => r.Equipment)
            .OrderByDescending(r => r.BorrowDate)
            .ToListAsync());

    public async Task<IActionResult> Create()
    {
        await LoadLists();
        return View(new BorrowRecord { Quantity = 1 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("BorrowerId,EquipmentId,Quantity")] BorrowRecord record)
    {
        var equipment = await _context.Equipments.FindAsync(record.EquipmentId);
        var borrower = await _context.Borrowers.FindAsync(record.BorrowerId);

        if (equipment == null || borrower == null)
        {
            ModelState.AddModelError(string.Empty, "Please select a valid borrower and equipment.");
        }
        else if (record.Quantity < 1)
        {
            ModelState.AddModelError(string.Empty, "Quantity must be at least 1.");
        }
        else if (!equipment.IsOperational)
        {
            ModelState.AddModelError(string.Empty, $"{equipment.ItemName} is under repair and cannot be borrowed.");
        }
        else if (equipment.AvailableStock < record.Quantity)
        {
            ModelState.AddModelError(string.Empty,
                $"Not enough stock. Only {equipment.AvailableStock} unit(s) of {equipment.ItemName} available.");
        }

        if (!ModelState.IsValid)
        {
            await LoadLists(record.BorrowerId, record.EquipmentId);
            return View(record);
        }

        equipment!.AvailableStock -= record.Quantity;
        record.BorrowDate = DateTime.Now;
        record.IsReturned = false;
        _context.BorrowRecords.Add(record);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        var record = await _context.BorrowRecords
            .Include(r => r.Equipment)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (record == null) return NotFound();

        if (!record.IsReturned && record.Equipment != null)
        {
            record.IsReturned = true;
            record.Equipment.AvailableStock =
                Math.Min(record.Equipment.AvailableStock + record.Quantity, record.Equipment.TotalQuantity);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }
}