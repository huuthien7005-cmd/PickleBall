using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Text;

namespace WebApplication1.Helpers
{
    public static class PaginationHelper
    {
        public static IHtmlContent Pagination(this IHtmlHelper html, string action, string controller, int page, int total)
        {
            if (total <= 1) return HtmlString.Empty;

            var sb = new StringBuilder("<nav aria-label=\"Page navigation\"><ul class=\"pagination pagination-danger\">");

            // Previous button
            var prevDisabled = page == 1 ? "disabled" : string.Empty;
            sb.Append($"<li class=\"page-item {prevDisabled}\">");
            if (page == 1)
            {
                sb.Append("<span class=\"page-link\" tabindex=\"-1\"><i class=\"fas fa-chevron-left\"></i></span>");
            }
            else
            {
                sb.Append($"<a href=\"?page={page - 1}\" class=\"page-link\" tabindex=\"-1\"><i class=\"fas fa-chevron-left\"></i></a>");
            }
            sb.Append("</li>");

            // Page numbers with ellipsis
            int startPage = Math.Max(1, page - 2);
            int endPage = Math.Min(total, page + 2);

            // First page
            if (startPage > 1)
            {
                sb.Append("<li class=\"page-item\">");
                sb.Append($"<a href=\"?page=1\" class=\"page-link\">1</a>");
                sb.Append("</li>");

                if (startPage > 2)
                {
                    sb.Append("<li class=\"page-item disabled\"><span class=\"page-link\">...</span></li>");
                }
            }

            // Page numbers
            for (int i = startPage; i <= endPage; i++)
            {
                var activeClass = i == page ? "active" : string.Empty;
                sb.Append($"<li class=\"page-item {activeClass}\">");

                if (i == page)
                {
                    sb.Append($"<span class=\"page-link\">{i}</span>");
                }
                else
                {
                    sb.Append($"<a href=\"?page={i}\" class=\"page-link\">{i}</a>");
                }
                sb.Append("</li>");
            }

            // Last page
            if (endPage < total)
            {
                if (endPage < total - 1)
                {
                    sb.Append("<li class=\"page-item disabled\"><span class=\"page-link\">...</span></li>");
                }
                sb.Append("<li class=\"page-item\">");
                sb.Append($"<a href=\"?page={total}\" class=\"page-link\">{total}</a>");
                sb.Append("</li>");
            }

            // Next button
            var nextDisabled = page == total ? "disabled" : string.Empty;
            sb.Append($"<li class=\"page-item {nextDisabled}\">");
            if (page == total)
            {
                sb.Append("<span class=\"page-link\"><i class=\"fas fa-chevron-right\"></i></span>");
            }
            else
            {
                sb.Append($"<a href=\"?page={page + 1}\" class=\"page-link\"><i class=\"fas fa-chevron-right\"></i></a>");
            }
            sb.Append("</li>");

            sb.Append("</ul></nav>");
            return new HtmlString(sb.ToString());
        }
    }
}