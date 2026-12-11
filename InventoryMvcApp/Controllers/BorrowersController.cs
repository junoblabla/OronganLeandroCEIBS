using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryMvcApp.Data;
using InventoryMvcApp.Models;

namespace InventoryMvcApp.Controllers;

public class BorrowersController : Controller
{
    private readonly AppDbContext _context;
    public BorrowersController(AppDbContext context) => _context = context;

    public async Task<IActionResult> Index()
        => View(await _context.Borrowers.Include(b => b.BorrowRecords).ToListAsync());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string fullName, string idNumber)
    {
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(idNumber))
        {
            TempData["Error"] = "Full name and ID number are required.";
        }
        else
        {
            _context.Borrowers.Add(new Borrower { FullName = fullName.Trim(), IdNumber = idNumber.Trim() });
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var borrower = await _context.Borrowers.FindAsync(id);
        return borrower == null ? NotFound() : View(borrower);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,FullName,IdNumber")] Borrower borrower)
    {
        if (id != borrower.Id) return NotFound();
        if (!ModelState.IsValid) return View(borrower);
        _context.Update(borrower);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var borrower = await _context.Borrowers
            .Include(b => b.BorrowRecords)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (borrower == null) return NotFound();

        if (borrower.BorrowRecords.Any())
        {
            TempData["Error"] = "Cannot delete a borrower who has borrow records.";
            return RedirectToAction(nameof(Index));
        }

        _context.Borrowers.Remove(borrower);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}