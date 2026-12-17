using Microsoft.AspNetCore.Mvc;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.ViewComponents;

public class AuditorDecisionViewComponent : ViewComponent
{
    private readonly FormReviewRepository _reviews;

    public AuditorDecisionViewComponent(FormReviewRepository reviews)
    {
        _reviews = reviews;
    }

    public async Task<IViewComponentResult> InvokeAsync(int storeId, DateTime entryDate, string formKey)
    {
        if (storeId <= 0
            || !EntryForms.IsAudited(formKey)
            || !UserClaimsPrincipal.IsInAnyRole(RoleCodes.Auditor, RoleCodes.SuperAdmin))
        {
            return Content(string.Empty);
        }

        var review = await _reviews.FindAsync(storeId, entryDate, formKey);
        if (review is null)
        {
            return Content(string.Empty);
        }

        return View(review);
    }
}
