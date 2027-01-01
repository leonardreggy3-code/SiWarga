using Microsoft.AspNetCore.Mvc;
using SiWarga.Services;

namespace SiWarga.ViewComponents;

public sealed class AccountMenuViewComponent(AccountExperienceService experience) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var header = await experience.Header(HttpContext.User, HttpContext.RequestAborted);
        return header is null ? Content("") : View(header);
    }
}
