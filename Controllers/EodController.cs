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
    private readonly InvoiceRepository _invoices;
    private readonly VendorRepository _vendors;
    private readonly UserRepository _users;
    private readonly EntryGate _gate;
    private readonly EntryDateSession _entryDate;

    public EodController(
        EodRepository eod,
        StoreRepository stores,
        AuditLogRepository audit,
        OneDriveUploader oneDrive,
        InvoiceRepository invoices,
        VendorRepository vendors,
        UserRepository users,
        EntryGate gate,
        EntryDateSession entryDate)
    {
        _eod = eod;
        _stores = stores;
        _audit = audit;
        _oneDrive = oneDrive;
        _invoices = invoices;
        _vendors = vendors;
        _users = users;
        _gate = gate;
        _entryDate = entryDate;
    }

    public async Task<IActionResult> Invoice(int? storeId, int? invoiceId, bool newInvoice = false, int? eodFileId = null)
    {
        if (_entryDate.Date is not DateTime eodDate)
        {
            return MissingEntryDate();
        }

        var store = await ResolveStoreAsync(storeId ?? _entryDate.StoreId);
        if (store.Error is not null)
        {
            TempData["Error"] = store.Error;
            return View(EmptyInvoicePage(eodDate));
        }

        _entryDate.Set(eodDate, store.StoreId);

        if (eodFileId is > 0 && invoiceId is null or 0)
        {
            var savedForFile = await _invoices.ListAsync(store.StoreId, eodDate);
            var match = savedForFile.FirstOrDefault(item => item.EodFileId == eodFileId);
            if (match is not null)
            {
                return RedirectToAction(nameof(Invoice), new { storeId = store.StoreId, invoiceId = match.EodInvoiceId });
            }

            newInvoice = true;
        }

        if (!newInvoice && invoiceId is null or 0)
        {
            var saved = await _invoices.ListAsync(store.StoreId, eodDate);
            if (saved.Count > 0)
            {
                return RedirectToAction(nameof(Invoice), new { storeId = store.StoreId, invoiceId = saved[^1].EodInvoiceId });
            }
        }

        var page = await LoadInvoicePageAsync(store.StoreId, eodDate, store.StoreLocked, newInvoice ? null : invoiceId, eodFileId);
        return View(page);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleCodes.DeoTasks)]
    public async Task<IActionResult> SaveInvoice(int storeId, EodInvoiceEntry entry)
    {
        if (_entryDate.Date is not DateTime eodDate)
        {
            return MissingEntryDate();
        }

        if (!OwnsStore(storeId))
        {
            return Forbid();
        }

        var access = await _gate.TransactionAsync(User, storeId, eodDate, EntryForms.Invoice);
        if (!access.CanEdit)
        {
            var blocked = await LoadInvoicePageAsync(storeId, eodDate, StoreIsLocked(), entry.EodInvoiceId);
            ModelState.AddModelError(string.Empty, access.Note ?? "This invoice cannot be changed.");
            return View("Invoice", blocked);
        }

        entry.ReceiptDate = eodDate;
        entry.ReceiptNo = entry.ReceiptNo?.Trim() ?? string.Empty;
        entry.InvoiceNo = entry.InvoiceNo?.Trim();
        entry.DeliveryDocumentNo = entry.DeliveryDocumentNo?.Trim();
        entry.Address = entry.Address?.Trim();
        if (entry.VendorId is <= 0)
        {
            entry.VendorId = null;
        }

        if (entry.CheckedByUserId is <= 0)
        {
            entry.CheckedByUserId = null;
        }

        if (entry.VerifiedByUserId is <= 0)
        {
            entry.VerifiedByUserId = null;
        }

        if (entry.EodFileId is <= 0)
        {
            entry.EodFileId = null;
        }

        if (string.IsNullOrWhiteSpace(entry.ReceiptNo))
        {
            if (entry.EodInvoiceId == 0)
            {
                entry.ReceiptNo = await _invoices.NextReceiptNoAsync(storeId);
            }

            if (string.IsNullOrWhiteSpace(entry.ReceiptNo))
            {
                ModelState.AddModelError(nameof(entry.ReceiptNo), "Receipt number is required.");
            }
        }

        if (entry.ReceiptDate.Year is < 2000 or > 2100)
        {
            ModelState.AddModelError(nameof(entry.ReceiptDate), "Receipt date is required.");
        }

        if (string.IsNullOrWhiteSpace(entry.InvoiceNo))
        {
            ModelState.AddModelError(nameof(entry.InvoiceNo), "Enter the invoice number.");
        }

        if (entry.InvoiceDate is null)
        {
            ModelState.AddModelError(nameof(entry.InvoiceDate), "Enter the invoice date.");
        }

        if (string.IsNullOrWhiteSpace(entry.DeliveryDocumentNo))
        {
            ModelState.AddModelError(nameof(entry.DeliveryDocumentNo), "Enter the delivery document number.");
        }

        if (entry.DeliveryDate is null)
        {
            ModelState.AddModelError(nameof(entry.DeliveryDate), "Enter the delivery date.");
        }

        if (entry.VendorId is null)
        {
            ModelState.AddModelError(nameof(entry.VendorId), "Choose a vendor.");
        }

        if (entry.InvoiceAmount is null)
        {
            ModelState.AddModelError(nameof(entry.InvoiceAmount), "Enter the invoice amount.");
        }

        if (entry.InvoiceGstAmount is null)
        {
            ModelState.AddModelError(nameof(entry.InvoiceGstAmount), "Enter the invoice GST amount.");
        }

        if (entry.CheckedByUserId is null)
        {
            ModelState.AddModelError(nameof(entry.CheckedByUserId), "Choose who checked the invoice.");
        }

        if (entry.VerifiedByUserId is null)
        {
            ModelState.AddModelError(nameof(entry.VerifiedByUserId), "Choose who verified the invoice.");
        }

        var purchaseFiles = (await _eod.GetInvoiceAttachmentsAsync(storeId, eodDate))
            .SelectMany(group => group.Files)
            .ToList();
        if (entry.EodFileId is null)
        {
            ModelState.AddModelError(nameof(entry.EodFileId), "Select the purchase invoice file.");
        }
        else if (purchaseFiles.All(file => file.EodFileId != entry.EodFileId))
        {
            ModelState.AddModelError(nameof(entry.EodFileId), "That purchase invoice file was not found for this date.");
        }

        if (!ModelState.IsValid)
        {
            var invalid = await LoadInvoicePageAsync(storeId, eodDate, StoreIsLocked(), entry.EodInvoiceId);
            entry.ReceiptNo = invalid.Entry.ReceiptNo;
            invalid.Entry = entry;
            return View("Invoice", invalid);
        }

        entry.InvoiceAmount = Money(entry.InvoiceAmount);
        entry.InvoiceGstAmount = Money(entry.InvoiceGstAmount);

        var result = await _invoices.SaveAsync(storeId, entry, User.GetUserId());
        if (!result.Success)
        {
            var failed = await LoadInvoicePageAsync(storeId, eodDate, StoreIsLocked(), entry.EodInvoiceId);
            entry.ReceiptNo = failed.Entry.ReceiptNo;
            failed.Entry = entry;
            ModelState.AddModelError(string.Empty, result.Message);
            return View("Invoice", failed);
        }

        await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
            "EOD_INVOICE_SAVE", "EodInvoice", result.InvoiceId, storeId, entry.InvoiceNo, Ip());
        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Invoice), new { storeId, invoiceId = result.InvoiceId });
    }

    public async Task<IActionResult> Preparation(int? storeId)
    {
        if (_entryDate.Date is not DateTime eodDate)
        {
            return MissingEntryDate();
        }

        var store = await ResolveStoreAsync(storeId ?? _entryDate.StoreId);
        if (store.Error is not null)
        {
            TempData["Error"] = store.Error;
            return View(EmptyPage(eodDate));
        }

        var page = await LoadPageAsync(store.StoreId, eodDate, store.StoreLocked);
        return View(page);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleCodes.SsvrTasks)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxFileBytes)]
    [RequestSizeLimit(MaxFileBytes)]
    public async Task<IActionResult> Attach(EodAttachInput input, IFormFile? file)
    {
        if (_entryDate.Date is not DateTime eodDate)
        {
            return MissingEntryDate();
        }

        input.EodDate = eodDate;
        if (!OwnsStore(input.StoreId))
        {
            return Forbid();
        }

        var page = await LoadPageAsync(input.StoreId, eodDate, StoreIsLocked());
        if (!page.CanEdit)
        {
            TempData["Error"] = ViewBag.EditNote as string ?? "This EOD cannot be changed.";
            return RedirectToPreparation(input.StoreId);
        }

        var reportTypes = await _eod.GetReportTypesAsync();
        var reportName = reportTypes.FirstOrDefault(name => name.Equals(input.ReportType, StringComparison.OrdinalIgnoreCase));
        if (reportName is null)
        {
            TempData["Error"] = "Choose a report from the list.";
            return RedirectToPreparation(input.StoreId);
        }

        input.ReportType = reportName;

        if (file is null || file.Length == 0)
        {
            TempData["Error"] = "Choose a file to attach.";
            return RedirectToPreparation(input.StoreId);
        }

        if (file.Length > MaxFileBytes)
        {
            TempData["Error"] = "The file is larger than 32 MB.";
            return RedirectToPreparation(input.StoreId);
        }

        var extension = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(extension))
        {
            TempData["Error"] = "Attach a PDF, Excel, Word, CSV, text, image, or zip file.";
            return RedirectToPreparation(input.StoreId);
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
                ReportType = reportName,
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

        return RedirectToPreparation(input.StoreId);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleCodes.SsvrTasks)]
    public async Task<IActionResult> DeleteFile(int id, int storeId)
    {
        if (_entryDate.Date is not DateTime eodDate)
        {
            return MissingEntryDate();
        }

        if (!OwnsStore(storeId))
        {
            return Forbid();
        }

        var page = await LoadPageAsync(storeId, eodDate, StoreIsLocked());
        if (!page.CanEdit)
        {
            TempData["Error"] = ViewBag.EditNote as string ?? "This EOD cannot be changed.";
            return RedirectToPreparation(storeId);
        }

        var file = await _eod.GetFileAsync(id);
        if (file is null || file.StoreId != storeId || file.EodDate.Date != eodDate.Date)
        {
            TempData["Error"] = "That file was not found for this date.";
            return RedirectToPreparation(storeId);
        }

        await _eod.DeleteFileAsync(id, storeId);
        await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
            "EOD_DELETE_FILE", "EodFile", id, storeId, file.ReportType, Ip());
        TempData["Success"] = "File removed.";
        return RedirectToPreparation(storeId);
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
            return RedirectToPreparation(file.StoreId);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleCodes.SsvrTasks)]
    public async Task<IActionResult> Save(EodSaveInput input)
    {
        if (_entryDate.Date is not DateTime eodDate)
        {
            return MissingEntryDate();
        }

        input.EodDate = eodDate;
        if (!OwnsStore(input.StoreId))
        {
            return Forbid();
        }

        var page = await LoadPageAsync(input.StoreId, eodDate, StoreIsLocked());
        var sales = EodSaleTypes.Normalize(input.Sales);
        page.Sales = sales;
        input.Sales = sales;
        input.TotalSale = sales.Sum(line => line.LineTotal);
        page.TotalSale = input.TotalSale;
        page.NoSale = input.NoSale;
        page.GeneralComment = input.GeneralComment;
        page.DocumentsDeclared = input.DocumentsDeclared;
        page.IsFailure = input.IsFailure;

        if (!page.CanEdit)
        {
            ModelState.AddModelError(string.Empty, ViewBag.EditNote as string ?? "This EOD cannot be changed.");
            return View("Preparation", page);
        }

        foreach (var error in EodPreparationRules.Validate(page, requireMandatoryReports: User.IsInRole(RoleCodes.Ssvr)))
        {
            ModelState.AddModelError(error.Field ?? string.Empty, error.Message);
        }

        if (!ModelState.IsValid)
        {
            return View("Preparation", page);
        }

        try
        {
            var result = await _eod.SaveAsync(input, User.GetUserId());
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View("Preparation", page);
            }

            await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
                "EOD_SAVE", "EodPreparation", result.EodId, input.StoreId, result.Message, Ip());
            TempData["Success"] = result.Message;
            return RedirectToPreparation(input.StoreId);
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, "EOD could not be saved. " + ex.Message);
            return View("Preparation", page);
        }
    }

    private async Task<EodInvoicePage> LoadInvoicePageAsync(int storeId, DateTime receiptDate, bool storeLocked, int? invoiceId, int? eodFileId = null)
    {
        var store = await _stores.GetByIdAsync(storeId);
        await PopulateStoresAsync(storeId);

        EodInvoiceEntry entry = new() { ReceiptDate = receiptDate.Date };
        if (invoiceId is > 0)
        {
            var found = await _invoices.GetAsync(invoiceId.Value);
            if (found is { } invoice
                && invoice.StoreId == storeId
                && invoice.Entry.ReceiptDate.Date == receiptDate.Date)
            {
                entry = invoice.Entry;
            }
        }

        if (entry.EodInvoiceId == 0)
        {
            entry.ReceiptNo = await _invoices.NextReceiptNoAsync(storeId);
            entry.ReceiptDate = receiptDate.Date;
            if (eodFileId is > 0)
            {
                entry.EodFileId = eodFileId;
            }
        }

        var vendors = (await _vendors.GetAllAsync()).ToList();
        if (entry.VendorId is > 0 && vendors.All(vendor => vendor.VendorId != entry.VendorId))
        {
            var current = await _vendors.GetByIdAsync(entry.VendorId.Value);
            if (current is not null)
            {
                vendors.Add(current);
            }
        }

        var access = await _gate.TransactionAsync(User, storeId, receiptDate, EntryForms.Invoice);
        ViewBag.EditNote = access.Note;
        var attachments = await _eod.GetInvoiceAttachmentsAsync(storeId, receiptDate);
        return new EodInvoicePage
        {
            StoreId = storeId,
            StoreName = store?.StoreName,
            StoreLocked = storeLocked,
            CanEdit = access.CanEdit,
            ReceiptDate = receiptDate.Date,
            Entry = entry,
            Invoices = await _invoices.ListAsync(storeId, receiptDate),
            PurchaseFiles = attachments.SelectMany(group => group.Files).ToList(),
            Vendors = vendors.OrderBy(vendor => vendor.VendorName).ToList(),
            Staff = (await _users.GetAllAsync())
                .Where(user => (user.IsActive && user.StoreId == storeId)
                    || user.UserId == entry.CheckedByUserId
                    || user.UserId == entry.VerifiedByUserId)
                .OrderBy(user => user.FullName)
                .ToList(),
            Attachments = attachments
        };
    }

    private static EodInvoicePage EmptyInvoicePage(DateTime receiptDate) => new()
    {
        ReceiptDate = receiptDate.Date,
        CanEdit = false,
        StoreLocked = true,
        Entry = new EodInvoiceEntry { ReceiptDate = receiptDate.Date }
    };

    private static decimal? Money(decimal? amount)
        => amount.HasValue ? decimal.Round(amount.Value, 2, MidpointRounding.AwayFromZero) : null;

    private async Task<EodPreparationPage> LoadPageAsync(int storeId, DateTime eodDate, bool storeLocked)
    {
        var (page, _) = await _eod.GetAsync(storeId, eodDate);
        page.StoreLocked = storeLocked;
        var access = await _gate.SsvrTask(User, storeId, eodDate, page.IsLocked, EntryForms.EodPreparation);
        page.CanEdit = access.CanEdit;
        ViewBag.EditNote = access.Note;
        var store = await _stores.GetByIdAsync(storeId);
        page.StoreName = store?.StoreName;
        page.ReportTypes = await _eod.GetReportTypesAsync();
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

    private EodPreparationPage EmptyPage(DateTime eodDate) => new()
    {
        EodDate = eodDate.Date,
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

    private async Task PopulateStoresAsync(int selected)
    {
        var stores = User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo)
            ? (await _stores.GetAllAsync()).Where(s => s.StoreId == User.GetStoreId()).ToList()
            : (await _stores.GetAllAsync()).ToList();
        ViewBag.Stores = new SelectList(stores, "StoreId", "StoreName", selected);
    }

    private IActionResult RedirectToPreparation(int storeId)
        => RedirectToAction(nameof(Preparation), new { storeId });

    private IActionResult MissingEntryDate()
    {
        TempData["Error"] = "Choose the data entry date on the dashboard first.";
        return RedirectToAction("Index", "Dashboard");
    }

    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
