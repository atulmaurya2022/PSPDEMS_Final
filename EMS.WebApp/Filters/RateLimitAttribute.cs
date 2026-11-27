using EMS.WebApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace EMS.WebApp.Filters
{
    public enum RateLimitResponseType
    {
        PartialView,
        Json
    }

    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
    public class RateLimitAttribute : ActionFilterAttribute
    {
        public string ActionKey { get; set; } = "";
        public string EntityName { get; set; } = "";
        public string AuditAction { get; set; } = "";
        public string ResourceDisplayName { get; set; } = "records";
        public string ActionVerb { get; set; } = "create";
        public int MaxRequests { get; set; } = 5;
        public int WindowMinutes { get; set; } = 5;
        public string ViewName { get; set; } = "_CreateEdit";
        public RateLimitResponseType ResponseType { get; set; } = RateLimitResponseType.PartialView;
        public string? CustomErrorMessage { get; set; }

        public RateLimitAttribute(
            string actionKey,
            string entityName,
            string auditAction = "CREATE_RATE_LIMITED",
            string resourceDisplayName = "records",
            string actionVerb = "create",
            int maxRequests = 5,
            int windowMinutes = 5)
        {
            ActionKey = actionKey;
            EntityName = entityName;
            AuditAction = auditAction;
            ResourceDisplayName = resourceDisplayName;
            ActionVerb = actionVerb;
            MaxRequests = maxRequests;
            WindowMinutes = windowMinutes;
        }

        public RateLimitAttribute() { }

        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var cache = context.HttpContext.RequestServices.GetService<IMemoryCache>();
            if (cache == null)
            {
                await next();
                return;
            }

            var userId = context.HttpContext.User.FindFirst("user_id")?.Value ?? "anonymous";
            var actionKey = !string.IsNullOrEmpty(ActionKey)
                ? ActionKey
                : $"{context.ActionDescriptor.RouteValues["action"]}_{context.ActionDescriptor.RouteValues["controller"]}".ToLower();

            var cacheKey = $"rate_limit_{actionKey}_{userId}";

            var timestamps = cache.GetOrCreate(cacheKey, entry =>
            {
                entry.SlidingExpiration = TimeSpan.FromMinutes(WindowMinutes);
                return new List<DateTime>();
            }) ?? new List<DateTime>();

            var cutoff = DateTime.UtcNow.AddMinutes(-WindowMinutes);
            timestamps.RemoveAll(t => t < cutoff);

            if (timestamps.Count >= MaxRequests)
            {
                var errorMessage = CustomErrorMessage ??
                    $"⚠ You can only {ActionVerb} {MaxRequests} {ResourceDisplayName} every {WindowMinutes} minutes. Please wait and try again.";

                // Log audit violation if IAuditService is available
                var auditService = context.HttpContext.RequestServices.GetService<IAuditService>();
                if (auditService != null)
                {
                    var entityName = !string.IsNullOrEmpty(EntityName)
                        ? EntityName
                        : (context.ActionDescriptor.RouteValues["controller"]?.ToLower() ?? "unknown");
                    var auditAction = !string.IsNullOrEmpty(AuditAction) ? AuditAction : "RATE_LIMITED";
                    var model = context.ActionArguments.Values.FirstOrDefault();

                    try
                    {
                        await auditService.LogAsync(
                            entityName,
                            auditAction,
                            "N/A",
                            null,
                            model,
                            $"Rate limit exceeded: {timestamps.Count} attempts in {WindowMinutes} minutes");
                    }
                    catch
                    {
                        // Avoid failing request if audit logging fails
                    }
                }

                if (ResponseType == RateLimitResponseType.Json ||
                    (context.HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest" && ResponseType == RateLimitResponseType.Json))
                {
                    context.Result = new JsonResult(new { success = false, message = errorMessage });
                    return;
                }

                if (context.Controller is Controller controller)
                {
                    controller.ViewBag.Error = errorMessage;
                    var model = context.ActionArguments.Values.FirstOrDefault();
                    var viewData = new ViewDataDictionary(controller.ViewData)
                    {
                        Model = model
                    };
                    context.Result = new PartialViewResult
                    {
                        ViewName = ViewName,
                        ViewData = viewData
                    };
                    return;
                }

                context.Result = new ContentResult { Content = errorMessage, StatusCode = 429 };
                return;
            }

            timestamps.Add(DateTime.UtcNow);
            cache.Set(cacheKey, timestamps, TimeSpan.FromMinutes(WindowMinutes));

            await next();
        }
    }
}
