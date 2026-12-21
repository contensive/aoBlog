
using Contensive.BaseClasses;
using Contensive.BaseClasses.LayoutBuilder;
using System;
using System.Data;

namespace Contensive.Blog {
    public class BlogPostListAddon : AddonBaseClass {
        //
        public const string guidPortalFeature = constants.guidPortalFeatureBlogPostList;
        public const string guidAddon = constants.guidAddonBlogPostList;
        //
        public override object Execute(CPBaseClass cp) {
            try {
                if (!cp.User.IsAdmin) { return "<p>You are not authorized to access this feature.</p>"; }
                if (!cp.AdminUI.EndpointContainsPortal()) {
                    cp.Log.Warn($"BlogPostListAddon, endpoint does not contain portal, redirecting to BlogList");
                    return cp.AdminUI.RedirectToPortalFeature(constants.guidPortalShare, constants.guidPortalFeatureBlogList, "");
                }
                processForm(cp);
                return getForm(cp);
            } catch (Exception ex) {
                cp.Site.ErrorReport(ex);
                throw;
            }
        }
        //
        internal static void processForm(CPBaseClass cp) {
            try {
                string button = cp.Doc.GetTextUnsafe(constants.rnButton);
                if (string.IsNullOrEmpty(button)) { return; }
                int blogId = cp.Doc.GetInteger(constants.rnBlogId);
                switch (button) {
                    case constants.buttonAdd: {
                            //
                            // -- redirect to post info with postId=0 for new
                            cp.Log.Warn($"BlogPostListAddon, Add button clicked, blogId [{blogId}], redirecting to BlogPostInfo");
                            cp.AdminUI.RedirectToPortalFeature(constants.guidPortalShare, constants.guidPortalFeatureBlogPostInfo, $"&{constants.rnBlogPostId}=0");
                            return;
                        }
                    case constants.buttonCancel: {
                            cp.Log.Warn($"BlogPostListAddon, Cancel button clicked, blogId [{blogId}], redirecting to BlogDetails");
                            cp.AdminUI.RedirectToPortalFeature(constants.guidPortalShare, constants.guidPortalFeatureBlogDetails, "");
                            return;
                        }
                }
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
                int blogId = cp.Doc.GetInteger(constants.rnBlogId);
                //
                // -- load blog by id including inactive records (admin context)
                string blogName = "";
                using (DataTable dtBlog = cp.Db.ExecuteQuery($"select id,name from ccBlogs where id={blogId}")) {
                    if (dtBlog?.Rows == null || dtBlog.Rows.Count == 0) {
                        cp.Log.Warn($"BlogPostListAddon, blog not found, blogId [{blogId}], showing error message");
                        return "The blog is not valid.";
                    }
                    blogName = cp.Utils.EncodeTextUnsafe(dtBlog.Rows[0]["name"]);
                }
                //
                var layoutBuilder = cp.AdminUI.CreateLayoutBuilderList(constants.guidAddonBlogPostList);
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
                    name = "id",
                    caption = "ID",
                    captionClass = "afwWidth20px afwTextAlignCenter",
                    cellClass = "afwTextAlignCenter",
                    downloadable = true,
                    sortable = true
                });
                layoutBuilder.addColumn(new ReportListColumnBaseClass {
                    name = "name",
                    caption = "Name",
                    captionClass = "afwTextAlignLeft",
                    cellClass = "afwTextAlignLeft",
                    downloadable = true,
                    sortable = true
                });
                layoutBuilder.addColumn(new ReportListColumnBaseClass {
                    name = "dateAdded",
                    caption = "Date Added",
                    captionClass = "afwWidth200px afwTextAlignCenter",
                    cellClass = "afwTextAlignCenter",
                    downloadable = true,
                    sortable = true
                });
                layoutBuilder.addColumn(new ReportListColumnBaseClass {
                    name = "viewings",
                    caption = "Views",
                    captionClass = "afwWidth100px afwTextAlignCenter",
                    cellClass = "afwTextAlignCenter",
                    downloadable = true,
                    sortable = true
                });
                layoutBuilder.addColumn(new ReportListColumnBaseClass {
                    name = "active",
                    caption = "Active",
                    captionClass = "afwWidth100px afwTextAlignCenter",
                    cellClass = "afwTextAlignCenter",
                    downloadable = true,
                    sortable = true
                });
                //
                // -- sql where clause (only posts with a valid blog)
                string sqlWhere = $"(blogId={blogId}) and (blogId in (select id from ccBlogs))";
                if (!string.IsNullOrEmpty(layoutBuilder.sqlSearchTerm)) {
                    sqlWhere += $" and(name like {cp.Db.EncodeSQLTextLike(layoutBuilder.sqlSearchTerm)})";
                }
                //
                // -- count
                string sqlCount = $"select count(*) from ccBlogCopy where {sqlWhere}";
                using (DataTable dt = cp.Db.ExecuteQuery(sqlCount)) {
                    if (dt?.Rows != null && dt.Rows.Count == 1) {
                        layoutBuilder.recordCount = cp.Utils.EncodeInteger(dt.Rows[0][0]);
                    }
                }
                //
                // -- sort-field whitelist
                string orderBy = !string.IsNullOrEmpty(layoutBuilder.sortField)
                    ? (layoutBuilder.sortField switch {
                        "id" => "id",
                        "name" => "name",
                        "dateAdded" => "dateAdded",
                        "viewings" => "viewings",
                        "active" => "active",
                        _ => "dateAdded"
                    }) + (layoutBuilder.sortDirection == "desc" ? " desc" : "")
                    : "dateAdded desc";
                //
                // -- data query
                string sql = $"select id, name, dateAdded, viewings, active from ccBlogCopy where {sqlWhere}";
                sql += $" order by {orderBy}";
                sql += $" OFFSET {(layoutBuilder.paginationPageNumber - 1) * layoutBuilder.paginationPageSize} ROWS FETCH NEXT {layoutBuilder.paginationPageSize} ROWS ONLY";
                //
                string postDetailBaseUrl = cp.AdminUI.GetPortalFeatureLink(constants.guidPortalShare, constants.guidPortalFeatureBlogPostDetails);
                postDetailBaseUrl = cp.Utils.ModifyLinkQueryString(postDetailBaseUrl, constants.rnBlogId, blogId);
                //
                int rowPtr = 0;
                using (DataTable dt = cp.Db.ExecuteQuery(sql)) {
                    foreach (DataRow dr in dt.Rows) {
                        int postId = cp.Utils.EncodeInteger(dr["id"]);
                        string postName = cp.Utils.EncodeTextUnsafe(dr["name"]);
                        if (string.IsNullOrWhiteSpace(postName)) { postName = "(no name)"; }
                        DateTime dateAdded = cp.Utils.EncodeDate(dr["dateAdded"]);
                        int viewings = cp.Utils.EncodeInteger(dr["viewings"]);
                        bool isActive = cp.Utils.EncodeBoolean(dr["active"]);
                        string postLink = $"{postDetailBaseUrl}&{constants.rnBlogPostId}={postId}";
                        //
                        layoutBuilder.addRow();
                        layoutBuilder.addRowEllipseMenuItem("Edit Post", postLink);
                        layoutBuilder.setCell((rowPtr + 1).ToString());
                        layoutBuilder.setCellHtml($"<a href=\"{postLink}\">{postId}</a>", postId.ToString());
                        layoutBuilder.setCellHtml($"<a href=\"{postLink}\">{cp.Utils.EncodeHTML(postName)}</a>", postName);
                        layoutBuilder.setCell(dateAdded == DateTime.MinValue ? "" : dateAdded.ToShortDateString());
                        layoutBuilder.setCell(viewings.ToString());
                        layoutBuilder.setCell(isActive ? "Yes" : "No");
                        //
                        rowPtr += 1;
                    }
                }
                //
                // -- layout settings
                layoutBuilder.title = "Posts";
                layoutBuilder.description = "Blog posts for this blog.";
                layoutBuilder.includeForm = true;
                layoutBuilder.includeBodyColor = true;
                layoutBuilder.includeBodyPadding = true;
                layoutBuilder.isOuterContainer = false;
                layoutBuilder.paginationPageSizeDefault = 50;
                layoutBuilder.allowDownloadButton = true;
                //
                // -- feature subnav
                cp.Doc.AddRefreshQueryString(constants.rnBlogId, blogId);
                layoutBuilder.portalSubNavTitleList.Add($"{blogName}, #{blogId}");
                //
                // -- buttons
                layoutBuilder.addFormButton(constants.buttonAdd);
                layoutBuilder.addFormButton(constants.buttonCancel);
                //
                // -- hiddens
                layoutBuilder.addFormHidden(constants.rnSrcFormId, constants.formIdBlogPostList);
                layoutBuilder.addFormHidden(constants.rnBlogId, blogId);
                //
                return layoutBuilder.getHtml();
            } catch (Exception ex) {
                cp.Site.ErrorReport(ex);
                throw;
            }
        }
    }
}
