using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;
using RestaurantERP.Services;

namespace RestaurantERP.Controllers;

[Authorize]
public class EodController : Controller
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".xls", ".xlsx", ".csv", ".doc", ".docx", ".png", ".jpg", ".jpeg", ".txt", ".zip"
    };

    private const long MaxFileBytes = 32 * 1024 * 1024;

    private readonly EodRepository _eod;
    private readonly StoreRepository _stores;
    private readonly AuditLogRepository _audit;
    private readonly OneDriveUploader _oneDrive;

    public EodController(EodRepository eod, StoreRepository stores, AuditLogRepository audit, OneDriveUploader oneDrive)
    {
        _eod = eod;
        _stores = stores;
        _audit = audit;
        _oneDrive = oneDrive;
    }

    public IActionResult Invoice()
    {
        ViewData["Title"] = "Invoice";
        return View();
    }

    public async Task<IActionResult> Preparation(int? storeId, DateTime? eodDate)
    {
        var store = await ResolveStoreAsync(storeId);
        if (store.Error is not null)
        {
            TempData["Error"] = store.Error;
            return View(EmptyPage(eodDate));
        }

        var page = await LoadPageAsync(store.StoreId, eodDate ?? DateTime.Today, store.StoreLocked);
        return View(page);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleCodes.Operations)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxFileBytes)]
    [RequestSizeLimit(MaxFileBytes)]
    public async Task<IActionResult> Attach(EodAttachInput input, IFormFile? file)
    {
        if (!OwnsStore(input.StoreId))
        {
            return Forbid();
        }

        var page = await LoadPageAsync(input.StoreId, input.EodDate, StoreIsLocked());
        if (!page.CanEdit)
        {
            TempData["Error"] = "This EOD is locked and cannot be changed.";
            return RedirectToPreparation(input.StoreId, input.EodDate);
        }

        if (!EodReportCatalog.Contains(input.ReportType))
        {
            TempData["Error"] = "Choose a report from the list.";
            return RedirectToPreparation(input.StoreId, input.EodDate);
        }

        if (file is null || file.Length == 0)
        {
            TempData["Error"] = "Choose a file to attach.";
            return RedirectToPreparation(input.StoreId, input.EodDate);
        }

        if (file.Length > MaxFileBytes)
        {
            TempData["Error"] = "The file is larger than 32 MB.";
            return RedirectToPreparation(input.StoreId, input.EodDate);
        }

        var extension = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(extension))
        {
            TempData["Error"] = "Attach a PDF, Excel, Word, CSV, text, image, or zip file.";
            return RedirectToPreparation(input.StoreId, input.EodDate);
        }

        try
        {
            var existing = await _eod.CountFilesAsync(input.StoreId, input.EodDate, input.ReportType);
            var generatedName = _oneDrive.BuildFileName(input.StoreId, input.EodDate, input.ReportType, file.FileName, existing);
            await using var stream = file.OpenReadStream();
            var webUrl = await _oneDrive.UploadAsync(stream, file.ContentType, generatedName);
            var saleLink = "FileUpload/" + generatedName;
            var fileId = await _eod.InsertFileAsync(new EodFileItem
            {
                StoreId = input.StoreId,
                EodDate = input.EodDate.Date,
                ReportType = EodReportCatalog.All.First(r => r.Equals(input.ReportType, StringComparison.OrdinalIgnoreCase)),
                SaleLink = saleLink,
                PhysicalName = Path.GetFileName(file.FileName),
                Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim(),
                WebUrl = webUrl,
                CreatedBy = User.GetUserId()
            });

            await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
                "EOD_ATTACH", "EodFile", fileId, input.StoreId, input.ReportType, Ip());
            TempData["Success"] = "Report attached and uploaded to OneDrive.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToPreparation(input.StoreId, input.EodDate);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleCodes.Operations)]
    public async Task<IActionResult> DeleteFile(int id, int storeId, DateTime eodDate)
    {
        if (!OwnsStore(storeId))
        {
            return Forbid();
        }

        var page = await LoadPageAsync(storeId, eodDate, StoreIsLocked());
        if (!page.CanEdit)
        {
            TempData["Error"] = "This EOD is locked and cannot be changed.";
            return RedirectToPreparation(storeId, eodDate);
        }

        var file = await _eod.GetFileAsync(id);
        if (file is null || file.StoreId != storeId || file.EodDate.Date != eodDate.Date)
        {
            TempData["Error"] = "That file was not found for this date.";
            return RedirectToPreparation(storeId, eodDate);
        }

        await _eod.DeleteFileAsync(id, storeId);
        await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
            "EOD_DELETE_FILE", "EodFile", id, storeId, file.ReportType, Ip());
        TempData["Success"] = "File removed.";
        return RedirectToPreparation(storeId, eodDate);
    }

    public async Task<IActionResult> Download(int id)
    {
        var file = await _eod.GetFileAsync(id);
        if (file is null)
        {
            return NotFound();
        }

        if (!OwnsStore(file.StoreId))
        {
            return Forbid();
        }

        try
        {
            var downloaded = await _oneDrive.DownloadAsync(file.SaleLink);
            Response.Headers.ContentDisposition = new ContentDispositionHeaderValue("inline")
            {
                FileNameStar = file.PhysicalName
            }.ToString();
            return File(downloaded.Content, downloaded.ContentType);
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToPreparation(file.StoreId, file.EodDate);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleCodes.Operations)]
    public async Task<IActionResult> Save(EodSaveInput input)
    {
        if (!OwnsStore(input.StoreId))
        {
            return Forbid();
        }

        var page = await LoadPageAsync(input.StoreId, input.EodDate, StoreIsLocked());
        page.TotalSale = input.TotalSale;
        page.NoSale = input.NoSale;
        page.GeneralComment = input.GeneralComment;
        page.DocumentsDeclared = input.DocumentsDeclared;
        page.IsFailure = input.IsFailure;

        if (!page.CanEdit)
        {
            ModelState.AddModelError(string.Empty, "This EOD is locked and cannot be changed.");
            return View("Preparation", page);
        }

        if (!input.DocumentsDeclared)
        {
            ModelState.AddModelError(nameof(input.DocumentsDeclared),
                "You did not declare that all relevant documents have been scanned and placed on cloud for data entry.");
        }

        if (!input.NoSale && input.TotalSale <= 0)
        {
            ModelState.AddModelError(nameof(input.TotalSale), "Enter the total sale amount.");
        }

        if (!input.NoSale && page.Files.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "Attach at least one report, or mark the day as no sale.");
        }

        if (!ModelState.IsValid)
        {
            return View("Preparation", page);
        }

        var result = await _eod.SaveAsync(input, User.GetUserId());
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View("Preparation", page);
        }

        await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
            "EOD_SAVE", "EodPreparation", result.EodId, input.StoreId, result.Message, Ip());
        TempData["Success"] = result.Message;
        return RedirectToPreparation(input.StoreId, input.EodDate);
    }

    private async Task<EodPreparationPage> LoadPageAsync(int storeId, DateTime eodDate, bool storeLocked)
    {
        var (page, _) = await _eod.GetAsync(storeId, eodDate);
        page.StoreLocked = storeLocked;
        page.CanEdit = CanEdit(page.IsLocked);
        var store = await _stores.GetByIdAsync(storeId);
        page.StoreName = store?.StoreName;
        await PopulateStoresAsync(storeId);
        return page;
    }

    private async Task<(int StoreId, bool StoreLocked, string? Error)> ResolveStoreAsync(int? requested)
    {
        if (User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo))
        {
            var own = User.GetStoreId();
            return own is null
                ? (0, true, "Your account is not assigned to a store.")
                : (own.Value, true, null);
        }

        if (requested is > 0)
        {
            return (requested.Value, false, null);
        }

        var stores = await _stores.GetAllAsync();
        return stores.Count == 0
            ? (0, false, "Add a store before preparing an EOD.")
            : (stores[0].StoreId, false, null);
    }

    private EodPreparationPage EmptyPage(DateTime? eodDate) => new()
    {
        EodDate = (eodDate ?? DateTime.Today).Date,
        CanEdit = false,
        StoreLocked = true
    };

    private bool StoreIsLocked() => User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo);

    private bool OwnsStore(int storeId)
    {
        if (!User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo))
        {
            return storeId > 0;
        }

        return User.GetStoreId() == storeId;
    }

    private bool CanEdit(bool isLocked)
    {
        if (User.IsInRole(RoleCodes.SuperAdmin))
        {
            return true;
        }

        if (isLocked || User.IsInRole(RoleCodes.Auditor))
        {
            return false;
        }

        return User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo, RoleCodes.Admin);
    }

    private async Task PopulateStoresAsync(int selected)
    {
        var stores = User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo)
            ? (await _stores.GetAllAsync()).Where(s => s.StoreId == User.GetStoreId()).ToList()
            : (await _stores.GetAllAsync()).ToList();
        ViewBag.Stores = new SelectList(stores, "StoreId", "StoreName", selected);
    }

    private IActionResult RedirectToPreparation(int storeId, DateTime eodDate)
        => RedirectToAction(nameof(Preparation), new { storeId, eodDate = eodDate.ToString("yyyy-MM-dd") });

    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
