using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using System.IO;
using System.Threading.Tasks;

namespace NCTPortal.Controllers
{
    /// <summary>
    /// Shared controller helper extensions.
    /// </summary>
    public static class ControllerExtensions
    {
        // --------------------------------------------------------------
        // 1. Renders a Razor View to a string (used for certificate HTML)
        // --------------------------------------------------------------
        public static async Task<string> RenderViewAsync(
            this Controller controller,
            string viewName,
            object model,
            bool partial = false)
        {
            controller.ViewData.Model = model;

            using var writer = new StringWriter();
            var serviceProvider = controller.HttpContext.RequestServices;

            var engine = serviceProvider.GetService(typeof(ICompositeViewEngine)) as ICompositeViewEngine;
            var viewResult = engine.FindView(controller.ControllerContext, viewName, !partial);

            if (!viewResult.Success)
                throw new FileNotFoundException($"View '{viewName}' not found.");

            var viewContext = new ViewContext(
                controller.ControllerContext,
                viewResult.View,
                controller.ViewData,
                controller.TempData,
                writer,
                new HtmlHelperOptions()
            );

            await viewResult.View.RenderAsync(viewContext);
            return writer.GetStringBuilder().ToString();
        }

        // --------------------------------------------------------------
        // 2. Converts rank numbers to ordinal text (1st, 2nd, 3rd...)
        // --------------------------------------------------------------
        public static string ToOrdinal(this int rank)
        {
            if (rank <= 0) return string.Empty;

            var rem100 = rank % 100;
            if (rem100 is 11 or 12 or 13)
                return $"{rank}th";

            return (rank % 10) switch
            {
                1 => $"{rank}st",
                2 => $"{rank}nd",
                3 => $"{rank}rd",
                _ => $"{rank}th"
            };
        }

        // --------------------------------------------------------------
        // 3. Redirect based on logged-in user role
        // --------------------------------------------------------------
        public static IActionResult RedirectToDashboard(this Controller controller)
        {
            var user = controller.User;

            if (user.IsInRole("Coordinator"))
                return controller.RedirectToAction("Coordinator", "Dashboard");

            if (user.IsInRole("Judge"))
                return controller.RedirectToAction("Judge", "Dashboard");

            if (user.IsInRole("Mentor"))
                return controller.RedirectToAction("Mentor", "Dashboard");

            if (user.IsInRole("Student"))
                return controller.RedirectToAction("Student", "Dashboard");

            return controller.RedirectToAction("Index", "Home");
        }
    }
}
