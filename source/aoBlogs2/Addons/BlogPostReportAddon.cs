
using Contensive.BaseClasses;
using Contensive.BaseClasses.LayoutBuilder;
using System;
using System.Collections.Generic;
using System.Data;

namespace Contensive.Blog {
    public class BlogPostReportAddon : AddonBaseClass {
        //
        public const string guidPortalFeature = constants.guidPortalFeatureBlogPostReport;
        public const string guidAddon = constants.guidAddonBlogPostReport;
        //
        private const string filterViewName = "BlogPostReport";
        //
        public override object Execute(CPBaseClass cp) {
            try {
                if (!cp.User.IsAdmin) { return "<p>You are not authorized to access this feature.</p>"; }
                if (!cp.AdminUI.EndpointContainsPortal()) {
                    cp.Log.Warn($"BlogPostReportAddon, endpoint does not contain portal, redirecting to BlogPostReport");
                    return cp.AdminUI.RedirectToPortalFeature(constants.guidPortalShare, constants.guidPortalFeatureBlogPostReport, "");
                }
                return getForm(cp);
            } catch (Exception ex) {
                cp.Site.ErrorReport(ex);
                throw;
            }
        }
        //
        internal static string getForm(CPBaseClass cp) {
            try {
                if (!cp.Response.isOpen) { return ""; }
                //
                var layoutBuilder = cp.AdminUI.CreateLayoutBuilderList(constants.guidAddonBlogPostReport);
                //
                // -- get filter values
                int blogFilterId = layoutBuilder.getFilterInteger(constants.rnReportBlogFilter, filterViewName);
                int periodFilter = layoutBuilder.getFilterInteger(constants.rnReportPeriodFilter, filterViewName);
                if (periodFilter < 1 || periodFilter > 3) { periodFilter = 1; }
                //
                // -- blog filter (select from content)
                layoutBuilder.addFilterGroup("Blog");
                layoutBuilder.addFilterSelectContent("Blog", constants.rnReportBlogFilter, blogFilterId, constants.cnBlogs, "", "All Blogs");
                //
                // -- period filter (select from list)
                layoutBuilder.addFilterGroup("Period");
                var periodOptions = new List<NameValueSelected> {
                    new NameValueSelected("All Time", "1", periodFilter == 1),
                    new NameValueSelected("Last 30 Days", "2", periodFilter == 2),
                    new NameValueSelected("Last 7 Days", "3", periodFilter == 3)
                };
                layoutBuilder.addFilterSelect("Period", constants.rnReportPeriodFilter, periodOptions, defaultValue: "1");
                //
                // -- date filter clause for the viewing log
                string dateFilterClause = "";
                switch (periodFilter) {
                    case 2:
                        dateFilterClause = " and v.dateAdded > dateadd(day, -30, getdate())";
                        break;
                    case 3:
                        dateFilterClause = " and v.dateAdded > dateadd(day, -7, getdate())";
                        break;
                }
                //
                // -- columns: Row, Blog, Post Name, Views, UTM Views, Active
                layoutBuilder.addColumn(new ReportListColumnBaseClass {
                    name = "",
                    caption = "Row",
                    captionClass = "afwWidth20px afwTextAlignCenter",
                    cellClass = "afwTextAlignCenter",
                    downloadable = false,
                    sortable = false
                });
                layoutBuilder.addColumn(new ReportListColumnBaseClass {
                    name = "b.name",
                    caption = "Blog",
                    captionClass = "afwWidth200px afwTextAlignLeft",
                    cellClass = "afwTextAlignLeft",
                    downloadable = true,
                    sortable = true
                });
                layoutBuilder.addColumn(new ReportListColumnBaseClass {
                    name = "p.name",
                    caption = "Post Name",
                    captionClass = "afwTextAlignLeft",
                    cellClass = "afwTextAlignLeft",
                    downloadable = true,
                    sortable = true
                });
                layoutBuilder.addColumn(new ReportListColumnBaseClass {
                    name = "viewCount",
                    caption = "Views",
                    captionClass = "afwWidth100px afwTextAlignCenter",
                    cellClass = "afwTextAlignCenter",
                    downloadable = true,
                    sortable = true
                });
                layoutBuilder.addColumn(new ReportListColumnBaseClass {
                    name = "utmViewCount",
                    caption = "UTM Views",
                    captionClass = "afwWidth100px afwTextAlignCenter",
                    cellClass = "afwTextAlignCenter",
                    downloadable = true,
                    sortable = true
                });
                layoutBuilder.addColumn(new ReportListColumnBaseClass {
                    name = "p.active",
                    caption = "Active",
                    captionClass = "afwWidth100px afwTextAlignCenter",
                    cellClass = "afwTextAlignCenter",
                    downloadable = true,
                    sortable = true
                });
                //
                // -- sql where clause
                string sqlWhere = "(1=1)";
                if (blogFilterId > 0) {
                    sqlWhere += $" and (p.blogId={blogFilterId})";
                }
                if (!string.IsNullOrEmpty(layoutBuilder.sqlSearchTerm)) {
                    string likeTerm = cp.Db.EncodeSQLTextLike(layoutBuilder.sqlSearchTerm);
                    sqlWhere += $" and (p.name like {likeTerm} or b.name like {likeTerm})";
                }
                //
                // -- count
                string sqlCount = $"select count(*) from ccBlogCopy p left join ccBlogs b on b.id = p.blogId where {sqlWhere}";
                using (DataTable dt = cp.Db.ExecuteQuery(sqlCount)) {
                    if (dt?.Rows != null && dt.Rows.Count == 1) {
                        layoutBuilder.recordCount = cp.Utils.EncodeInteger(dt.Rows[0][0]);
                    }
                }
                //
                // -- sort-field whitelist
                string orderBy = !string.IsNullOrEmpty(layoutBuilder.sortField)
                    ? (layoutBuilder.sortField switch {
                        "b.name" => "b.name",
                        "p.name" => "p.name",
                        "viewCount" => "isnull(vc.viewCount, 0)",
                        "utmViewCount" => "isnull(uc.utmViewCount, 0)",
                        "p.active" => "p.active",
                        _ => "isnull(vc.viewCount, 0)"
                    }) + (layoutBuilder.sortDirection == "desc" ? " desc" : "")
                    : "isnull(vc.viewCount, 0) desc";
                //
                // -- data query with view counts from BlogViewingLog
                string sql = $@"
                    select
                        p.id as postId,
                        p.name as postName,
                        p.active as postActive,
                        p.blogId,
                        b.name as blogName,
                        isnull(vc.viewCount, 0) as viewCount,
                        isnull(uc.utmViewCount, 0) as utmViewCount
                    from ccBlogCopy p
                        left join ccBlogs b on b.id = p.blogId
                        left join (
                            select
                                v.blogEntryId,
                                count(v.id) as viewCount
                            from BlogViewingLog v
                                left join ccVisits vis on vis.id = v.visitId
                            where (vis.id is null or (vis.bot = 0 and vis.excludeFromAnalytics = 0))
                                {dateFilterClause}
                            group by v.blogEntryId
                        ) vc on vc.blogEntryId = p.id
                        left join (
                            select
                                v.blogEntryId,
                                count(v.id) as utmViewCount
                            from BlogViewingLog v
                                left join ccVisits vis on vis.id = v.visitId
                            where (vis.id is null or (vis.bot = 0 and vis.excludeFromAnalytics = 0))
                                and (vis.refererPathPage like '%utm_%' or vis.http_referer like '%utm_%')
                                {dateFilterClause}
                            group by v.blogEntryId
                        ) uc on uc.blogEntryId = p.id
                    where {sqlWhere}";
                sql += $" order by {orderBy}";
                sql += $" OFFSET {(layoutBuilder.paginationPageNumber - 1) * layoutBuilder.paginationPageSize} ROWS FETCH NEXT {layoutBuilder.paginationPageSize} ROWS ONLY";
                //
                // -- build the post detail link base
                string postDetailBaseUrl = cp.AdminUI.GetPortalFeatureLink(constants.guidPortalShare, constants.guidPortalFeatureBlogPostDetails);
                string blogDetailBaseUrl = cp.AdminUI.GetPortalFeatureLink(constants.guidPortalShare, constants.guidPortalFeatureBlogDetails);
                //
                int rowPtr = 0;
                using (DataTable dt = cp.Db.ExecuteQuery(sql)) {
                    if (dt?.Rows != null) {
                        foreach (DataRow dr in dt.Rows) {
                            int postId = cp.Utils.EncodeInteger(dr["postId"]);
                            string postName = cp.Utils.EncodeTextUnsafe(dr["postName"]);
                            if (string.IsNullOrWhiteSpace(postName)) { postName = "(no name)"; }
                            bool postActive = cp.Utils.EncodeBoolean(dr["postActive"]);
                            int blogId = cp.Utils.EncodeInteger(dr["blogId"]);
                            string blogName = cp.Utils.EncodeTextUnsafe(dr["blogName"]);
                            if (string.IsNullOrWhiteSpace(blogName)) { blogName = "(no blog)"; }
                            int viewCount = cp.Utils.EncodeInteger(dr["viewCount"]);
                            int utmViewCount = cp.Utils.EncodeInteger(dr["utmViewCount"]);
                            //
                            string postLink = cp.Utils.ModifyLinkQueryString(postDetailBaseUrl, constants.rnBlogId, blogId);
                            postLink = cp.Utils.ModifyLinkQueryString(postLink, constants.rnBlogPostId, postId);
                            //
                            string blogLink = cp.Utils.ModifyLinkQueryString(blogDetailBaseUrl, constants.rnBlogId, blogId);
                            //
                            layoutBuilder.addRow();
                            layoutBuilder.addRowEllipseMenuItem("Edit Post", postLink);
                            layoutBuilder.addRowEllipseMenuItem("Edit Blog", blogLink);
                            layoutBuilder.setCell((rowPtr + 1).ToString());
                            layoutBuilder.setCellHtml($"<a href=\"{blogLink}\">{cp.Utils.EncodeHTML(blogName)}</a>", blogName);
                            layoutBuilder.setCellHtml($"<a href=\"{postLink}\">{cp.Utils.EncodeHTML(postName)}</a>", postName);
                            layoutBuilder.setCell(viewCount.ToString());
                            layoutBuilder.setCell(utmViewCount.ToString());
                            layoutBuilder.setCell(postActive ? "Yes" : "No");
                            //
                            rowPtr += 1;
                        }
                    }
                }
                //
                // -- layout settings
                layoutBuilder.title = "Blog Post Report";
                layoutBuilder.description = "Blog post views report with period and blog filters.";
                layoutBuilder.includeForm = true;
                layoutBuilder.includeBodyColor = true;
                layoutBuilder.includeBodyPadding = true;
                layoutBuilder.isOuterContainer = false;
                layoutBuilder.paginationPageSizeDefault = 50;
                layoutBuilder.allowDownloadButton = true;
                //
                // -- hiddens
                layoutBuilder.addFormHidden(constants.rnSrcFormId, constants.formIdBlogPostReport);
                //
                return layoutBuilder.getHtml();
            } catch (Exception ex) {
                cp.Site.ErrorReport(ex);
                throw;
            }
        }
    }
}
