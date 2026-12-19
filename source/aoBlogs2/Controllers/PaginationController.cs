
using System;
using System.Text;
using Contensive.BaseClasses;

namespace Contensive.Blog.Controllers {
    // 
    public class PaginationController {
        // 
        // ====================================================================================
        /// <summary>
        /// return the html required for pagination
        /// </summary>
        /// <param name="cp"></param>
        /// <param name="pageId">The page where the blog widget is rendered. If 0, returns empty.</param>
        /// <param name="recordsPerPage"></param>
        /// <param name="pageNumberCurrent"></param>
        /// <param name="recordsOnThisPage"></param>
        /// <param name="recordCount"></param>
        /// <returns></returns>
        public static string getRecordPagination(CPBaseClass cp, int pageId, int recordsPerPage, int pageNumberCurrent, int recordsOnThisPage, int recordCount) {
            try {
                if (pageId <= 0) { return ""; }
                var result = new StringBuilder();
                string basePageUrl = cp.Content.GetLinkAliasByPageID(pageId, "", "");
                int recordTop = (pageNumberCurrent - 1) * recordsPerPage;
                int pageCount = (int)Math.Round(Math.Truncate(recordCount / (double)recordsPerPage + 0.999d));
                int pageFirst = pageNumberCurrent - 3;
                if (pageFirst < 1)
                    pageFirst = 1;
                int pageLast = pageFirst + 6;
                if (pageLast > pageCount)
                    pageLast = pageCount;
                //
                // -- "First" link when page 1 is not in the visible range
                if (pageFirst > 1) {
                    result.Append($"<li class=\"page-item\"><a class=\"page-link\" href=\"{getPageUrl(cp, pageId, basePageUrl, 1, pageCount)}\">First</a></li>");
                }
                //
                // -- "Previous" link
                if (pageNumberCurrent > 1) {
                    result.Append($"<li class=\"page-item\"><a class=\"page-link\" href=\"{getPageUrl(cp, pageId, basePageUrl, pageNumberCurrent - 1, pageCount)}\">Previous</a></li>");
                }
                //
                // -- page number links
                if (pageCount > 1) {
                    for (int pageNumber = pageFirst, loopTo = pageLast; pageNumber <= loopTo; pageNumber++) {
                        var pageUrl = getPageUrl(cp, pageId, basePageUrl, pageNumber, pageCount);
                        var htmlClass = (pageUrl == cp.Request.PathPage) ? "page-item active" : "page-item";
                        result.Append($"<li class=\"{htmlClass}\"><a class=\"page-link\" href=\"{pageUrl}\">{pageNumber}</a></li>");
                    }
                }
                //
                // -- "Next" link
                if (pageCount > pageNumberCurrent) {
                    result.Append($"<li class=\"page-item\"><a class=\"page-link\" href=\"{getPageUrl(cp, pageId, basePageUrl, pageNumberCurrent + 1, pageCount)}\">Next</a></li>");
                }
                //
                // -- "Last" link when the last page is not in the visible range
                if (pageLast < pageCount) {
                    result.Append($"<li class=\"page-item\"><a class=\"page-link\" href=\"{getPageUrl(cp, pageId, basePageUrl, pageCount, pageCount)}\">Last</a></li>");
                }
                // 
                return $"<nav><ul class=\"pagination\">{result}</ul></nav>";
            } catch (Exception ex) {
                cp.Site.ErrorReport(ex);
                throw;
            }
        }
        //
        /// <summary>
        /// Get the URL for a specific page number and optionally create a link alias.
        /// </summary>
        /// <param name="cp"></param>
        /// <param name="pageId"></param>
        /// <param name="basePageUrl"></param>
        /// <param name="pageNumber"></param>
        /// <param name="pageCount">Total number of valid pages. If provided, only creates aliases for valid page numbers.</param>
        /// <returns></returns>
        public static string getPageUrl(CPBaseClass cp, int pageId, string basePageUrl, int pageNumber, int pageCount = 0) {
            if (pageNumber < 2) {
                return basePageUrl;
            }
            // -- only create link alias if page number is valid (within page count)
            if (pageCount > 0 && pageNumber > pageCount) {
                // -- invalid page number, don't create alias
                return basePageUrl;
            }
            string alias = $"{basePageUrl}/page/{pageNumber}";
            string qs = $"page={pageNumber}";
            cp.Site.AddLinkAlias(alias, pageId, qs);
            return cp.Content.GetLinkAliasByPageID(pageId, qs, alias);
        }
    }
}