using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Application.Interfaces.IdentityAndAccess;

namespace Web.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class RequireAssignedPartyAttribute : ActionFilterAttribute
{
    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var httpContext = context.HttpContext;
        var currentUserService = httpContext.RequestServices.GetRequiredService<ICurrentUserService>();

        var partyId = await currentUserService.GetPoliticalPartyIdAsync();
        if (!partyId.HasValue)
        {
            var controller = context.Controller as Controller;
            if (controller != null)
            {
                controller.TempData["ErrorMessage"] = "Usted no tiene un partido político asignado. Por favor, póngase en contacto con el administrador.";
            }

            context.Result = new RedirectToActionResult("Index", "Leaders", null);
            return;
        }

        await base.OnActionExecutionAsync(context, next);
    }
}
