
using Contensive.BaseClasses;
using Contensive.BaseClasses.LayoutBuilder;
using System;
using System.Data;

namespace Contensive.Blog {
    public class PostListAddon : AddonBaseClass {
        //
        public const string guidPortalFeature = constants.guidPortalFeaturePostList;
        public const string guidAddon = constants.guidAddonPostList;
        //
        public override object Execute(CPBaseClass cp) {
            try {
                if (!cp.User.IsAdmin) { return "<p>You are not authorized to access this feature.</p>"; }
                if (!cp.AdminUI.EndpointContainsPortal()) {
                    cp.Log.Warn($"PostListAddon, endpoint does not contain portal, redirecting to PostList");
                    return cp.AdminUI.RedirectToPortalFeature(constants.guidPortalShare, constants.guidPortalFeaturePostList, "");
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
                var layoutBuilder = cp.AdminUI.CreateLayoutBuilderList(constants.guidAddonPostList);
                //
                // -- columns
                layoutBuilder.addColumn(new ReportListColumnBaseClass {
                    name = "",
                    caption = "Row",
                    captionClass = "afwWidth20px afwTextAlignCenter",
                    cellClass = "afwTextAlignCenter",
                    downloadable = false,
                    sortable = false
                });
                layoutBuilder.addColumn(new ReportListColumnBaseClass {
                    name = "p.id",
                    caption = "ID",
                    captionClass = "afwWidth50px afwTextAlignCenter",
                    cellClass = "afwTextAlignCenter",
                    downloadable = true,
                    sortable = true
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
                    name = "p.dateAdded",
                    caption = "Date Added",
                    captionClass = "afwWidth200px afwTextAlignCenter",
                    cellClass = "afwTextAlignCenter",
                    downloadable = true,
                    sortable = true
                });
                layoutBuilder.addColumn(new ReportListColumnBaseClass {
                    name = "p.viewings",
                    caption = "Views",
                    captionClass = "afwWidth100px afwTextAlignCenter",
                    cellClass = "afwTextAlignCenter",
                    downloadable = true,
                    sortable = true
                });
                //
                // -- sql where clause
                string sqlWhere = "(1=1)";
                if (!string.IsNullOrEmpty(layoutBuilder.sqlSearchTerm)) {
                    string likeTerm = cp.Db.EncodeSQLTextLike(layoutBuilder.sqlSearchTerm);
                    sqlWhere += $" and (p.name like {likeTerm} or b.name like {likeTerm})";
                }
                //
                // -- count
                string sqlCount = $"select count(*) from ccBlogCopy p inner join ccBlogs b on b.id = p.blogId where {sqlWhere}";
                using (DataTable dt = cp.Db.ExecuteQuery(sqlCount)) {
                    if (dt?.Rows != null && dt.Rows.Count == 1) {
                        layoutBuilder.recordCount = cp.Utils.EncodeInteger(dt.Rows[0][0]);
                    }
                }
                //
                // -- sort-field whitelist
                string orderBy = !string.IsNullOrEmpty(layoutBuilder.sortField)
                    ? (layoutBuilder.sortField switch {
                        "p.id" => "p.id",
                        "b.name" => "b.name",
                        "p.name" => "p.name",
                        "p.dateAdded" => "p.dateAdded",
                        "p.viewings" => "p.viewings",
                        _ => "p.dateAdded"
                    }) + (layoutBuilder.sortDirection == "desc" ? " desc" : "")
                    : "p.dateAdded desc";
                //
                // -- data query
                string sql = $"select p.id, p.name, p.dateAdded, p.viewings, p.blogId, b.name as blogName from ccBlogCopy p inner join ccBlogs b on b.id = p.blogId where {sqlWhere}";
                sql += $" order by {orderBy}";
                sql += $" OFFSET {(layoutBuilder.paginationPageNumber - 1) * layoutBuilder.paginationPageSize} ROWS FETCH NEXT {layoutBuilder.paginationPageSize} ROWS ONLY";
                //
                // -- link to post edit view (BlogPostDetails under BlogList)
                string postDetailBaseUrl = cp.AdminUI.GetPortalFeatureLink(constants.guidPortalShare, constants.guidPortalFeatureBlogPostDetails);
                //
                int rowPtr = 0;
                int rowPtrStart = layoutBuilder.paginationPageSize * (layoutBuilder.paginationPageNumber - 1);
                using (DataTable dt = cp.Db.ExecuteQuery(sql)) {
                    if (dt?.Rows != null) {
                        foreach (DataRow dr in dt.Rows) {
                            int postId = cp.Utils.EncodeInteger(dr["id"]);
                            string postName = cp.Utils.EncodeTextUnsafe(dr["name"]);
                            if (string.IsNullOrWhiteSpace(postName)) { postName = "(no name)"; }
                            DateTime dateAdded = cp.Utils.EncodeDate(dr["dateAdded"]);
                            int viewings = cp.Utils.EncodeInteger(dr["viewings"]);
                            int blogId = cp.Utils.EncodeInteger(dr["blogId"]);
                            string blogName = cp.Utils.EncodeTextUnsafe(dr["blogName"]);
                            if (string.IsNullOrWhiteSpace(blogName)) { blogName = "(no blog)"; }
                            //
                            string postLink = $"{postDetailBaseUrl}&{constants.rnBlogId}={blogId}&{constants.rnBlogPostId}={postId}";
                            //
                            layoutBuilder.addRow();
                            layoutBuilder.addRowEllipseMenuItem("Edit Post", postLink);
                            layoutBuilder.setCell((rowPtrStart + rowPtr + 1).ToString());
                            layoutBuilder.setCellHtml($"<a href=\"{postLink}\">{postId}</a>", postId.ToString());
                            layoutBuilder.setCell(blogName);
                            layoutBuilder.setCellHtml($"<a href=\"{postLink}\">{cp.Utils.EncodeHTML(postName)}</a>", postName);
                            layoutBuilder.setCell(dateAdded == DateTime.MinValue ? "" : dateAdded.ToShortDateString());
                            layoutBuilder.setCell(viewings.ToString());
                            //
                            rowPtr += 1;
                        }
                    }
                }
                //
                // -- layout settings
                layoutBuilder.title = "Posts";
                layoutBuilder.description = "All blog posts across all blogs. Click a post to edit.";
                layoutBuilder.includeBodyColor = true;
                layoutBuilder.includeBodyPadding = true;
                layoutBuilder.includeForm = true;
                layoutBuilder.isOuterContainer = false;
                layoutBuilder.paginationPageSizeDefault = 50;
                layoutBuilder.allowDownloadButton = true;
                //
                // -- hiddens
                layoutBuilder.addFormHidden(constants.rnSrcFormId, constants.formIdPostList);
                //
                // -- refresh query string
                cp.Doc.AddRefreshQueryString(constants.rnDstFeatureGuid, constants.guidPortalFeaturePostList);
                //
                return layoutBuilder.getHtml();
            } catch (Exception ex) {
                cp.Site.ErrorReport(ex);
                throw;
            }
        }
    }
}
