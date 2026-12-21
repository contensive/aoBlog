
using Contensive.BaseClasses;
using Contensive.BaseClasses.LayoutBuilder;
using Contensive.Blog.Models;
using Contensive.Models.Db;
using System;
using System.Data;

namespace Contensive.Blog {
    public class BlogPostImagesAddon : AddonBaseClass {
        //
        public const string guidPortalFeature = constants.guidPortalFeatureBlogPostImages;
        public const string guidAddon = constants.guidAddonBlogPostImages;
        //
        // -- thumbnail width for the image list
        internal const int thumbnailWidth = 100;
        //
        public override object Execute(CPBaseClass cp) {
            try {
                if (!cp.User.IsAdmin) { return "<p>You are not authorized to access this feature.</p>"; }
                if (!cp.AdminUI.EndpointContainsPortal()) {
                    cp.Log.Warn($"BlogPostImagesAddon, endpoint does not contain portal, redirecting to BlogList");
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
                int postId = cp.Doc.GetInteger("id");
                if (postId == 0) { postId = cp.Doc.GetInteger(constants.rnBlogPostId); }
                int blogId = cp.Doc.GetInteger(constants.rnBlogId);
                if (blogId == 0 && postId > 0) {
                    var post = DbBaseModel.create<BlogEntryModel>(cp, postId);
                    if (post != null) { blogId = post.blogId; }
                }
                //
                if (button == constants.buttonAdd) {
                    //
                    // -- redirect to image details with imageId=0 for new
                    cp.Log.Warn($"BlogPostImagesAddon, Add button clicked, blogId [{blogId}], postId [{postId}], redirecting to BlogPostImageDetails");
                    cp.AdminUI.RedirectToPortalFeature(constants.guidPortalShare, constants.guidPortalFeatureBlogPostImageDetails, $"&{constants.rnBlogImageId}=0");
                    return;
                }
                if (button == constants.buttonCancel || button == constants.buttonOK) {
                    //
                    // -- return to post list
                    cp.Log.Warn($"BlogPostImagesAddon, {button} button clicked, blogId [{blogId}], redirecting to BlogPostList");
                    cp.AdminUI.RedirectToPortalFeature(constants.guidPortalShare, constants.guidPortalFeatureBlogPostList, "");
                    return;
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
                int postId = cp.Doc.GetInteger("id");
                if (postId == 0) { postId = cp.Doc.GetInteger(constants.rnBlogPostId); }
                int blogId = cp.Doc.GetInteger(constants.rnBlogId);
                //
                // -- load post by id including inactive records (admin context)
                string postName = "";
                string postPrimaryImage = "";
                string postPrimaryImageDescription = "";
                using (DataTable dtPost = cp.Db.ExecuteQuery($"select id,name,primaryImage,primaryImageDescription,blogId from ccBlogCopy where id={postId}")) {
                    if (dtPost?.Rows == null || dtPost.Rows.Count == 0) {
                        cp.Log.Warn($"BlogPostImagesAddon, post not found, blogId [{blogId}], postId [{postId}], redirecting to BlogPostList");
                        return cp.AdminUI.RedirectToPortalFeature(constants.guidPortalShare, constants.guidPortalFeatureBlogPostList);
                    }
                    postName = cp.Utils.EncodeTextUnsafe(dtPost.Rows[0]["name"]);
                    postPrimaryImage = cp.Utils.EncodeTextUnsafe(dtPost.Rows[0]["primaryImage"]);
                    postPrimaryImageDescription = cp.Utils.EncodeTextUnsafe(dtPost.Rows[0]["primaryImageDescription"]);
                    if (blogId == 0) { blogId = cp.Utils.EncodeInteger(dtPost.Rows[0]["blogId"]); }
                }
                //
                // -- load blog by id including inactive records (admin context)
                string blogName = "";
                using (DataTable dtBlog = cp.Db.ExecuteQuery($"select id,name from ccBlogs where id={blogId}")) {
                    if (dtBlog?.Rows == null || dtBlog.Rows.Count == 0) {
                        cp.Log.Warn($"BlogPostImagesAddon, blog not found, blogId [{blogId}], redirecting to BlogList");
                        return cp.AdminUI.RedirectToPortalFeature(constants.guidPortalShare, constants.guidPortalFeatureBlogList);
                    }
                    blogName = cp.Utils.EncodeTextUnsafe(dtBlog.Rows[0]["name"]);
                }
                //
                var layoutBuilder = cp.AdminUI.CreateLayoutBuilderList(constants.guidAddonBlogPostImages);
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
                    name = "image",
                    caption = "Image",
                    captionClass = "afwWidth100px afwTextAlignCenter",
                    cellClass = "afwTextAlignCenter",
                    downloadable = false,
                    sortable = false
                });
                layoutBuilder.addColumn(new ReportListColumnBaseClass {
                    name = "name",
                    caption = "Name",
                    captionClass = "afwTextAlignLeft",
                    cellClass = "afwTextAlignLeft",
                    downloadable = true,
                    sortable = false
                });
                layoutBuilder.addColumn(new ReportListColumnBaseClass {
                    name = "filename",
                    caption = "Filename",
                    captionClass = "afwTextAlignLeft",
                    cellClass = "afwTextAlignLeft",
                    downloadable = true,
                    sortable = false
                });
                layoutBuilder.addColumn(new ReportListColumnBaseClass {
                    name = "alt",
                    caption = "Alt",
                    captionClass = "afwTextAlignLeft",
                    cellClass = "afwTextAlignLeft",
                    downloadable = true,
                    sortable = false
                });
                layoutBuilder.addColumn(new ReportListColumnBaseClass {
                    name = "title",
                    caption = "Title",
                    captionClass = "afwTextAlignLeft",
                    cellClass = "afwTextAlignLeft",
                    downloadable = true,
                    sortable = false
                });
                //
                // -- base url for image detail links
                string imageDetailBaseUrl = cp.AdminUI.GetPortalFeatureLink(constants.guidPortalShare, constants.guidPortalFeatureBlogPostImageDetails);
                imageDetailBaseUrl = cp.Utils.ModifyLinkQueryString(imageDetailBaseUrl, constants.rnBlogId, blogId);
                imageDetailBaseUrl = cp.Utils.ModifyLinkQueryString(imageDetailBaseUrl, constants.rnBlogPostId, postId);
                //
                // -- build image list: primary image first, then secondary images by sort order
                int rowPtr = 0;
                //
                // -- primary image
                if (!string.IsNullOrEmpty(postPrimaryImage)) {
                    string imageLink = $"{imageDetailBaseUrl}&{constants.rnBlogImageIsPrimary}=1";
                    string thumbnailSrc = cp.Http.CdnFilePathPrefix + cp.Image.ResizeAndCrop(postPrimaryImage, thumbnailWidth, 0);
                    string thumbnailHtml = $"<a href=\"{imageLink}\"><img src=\"{thumbnailSrc}\" alt=\"{cp.Utils.EncodeHTML(postPrimaryImageDescription)}\" style=\"max-width:{thumbnailWidth}px;\"></a>";
                    // -- extract just the filename from the path
                    string filename = postPrimaryImage;
                    int lastSlash = filename.LastIndexOf('/');
                    string displayFilename = lastSlash >= 0 ? filename.Substring(lastSlash + 1) : filename;
                    //
                    layoutBuilder.addRow();
                    layoutBuilder.addRowEllipseMenuItem("Edit Image", imageLink);
                    layoutBuilder.setCell((rowPtr + 1).ToString());
                    layoutBuilder.setCellHtml(thumbnailHtml);
                    layoutBuilder.setCellHtml($"<a href=\"{imageLink}\">(Primary Image)</a>", "(Primary Image)");
                    layoutBuilder.setCell(displayFilename);
                    layoutBuilder.setCell(postPrimaryImageDescription);
                    layoutBuilder.setCell(postPrimaryImageDescription);
                    rowPtr++;
                }
                //
                // -- secondary images ordered by sort order
                string sql = $@"
                    select
                        i.id, i.name, i.filename, i.description, i.sortorder
                    from
                        BlogImages i
                    where
                        i.blogentryid={postId}
                    order by
                        i.sortOrder, i.id";
                using (DataTable dt = cp.Db.ExecuteQuery(sql)) {
                    foreach (DataRow dr in dt.Rows) {
                        int imageId = cp.Utils.EncodeInteger(dr["id"]);
                        string imageName = cp.Utils.EncodeTextUnsafe(dr["name"]);
                        string imageFilename = cp.Utils.EncodeTextUnsafe(dr["filename"]);
                        string imageDescription = cp.Utils.EncodeTextUnsafe(dr["description"]);
                        string imageLink = $"{imageDetailBaseUrl}&{constants.rnBlogImageId}={imageId}";
                        //
                        // -- thumbnail
                        string thumbnailHtml = "";
                        if (!string.IsNullOrEmpty(imageFilename)) {
                            string thumbnailSrc = cp.Http.CdnFilePathPrefix + cp.Image.ResizeAndCrop(imageFilename, thumbnailWidth, 0);
                            thumbnailHtml = $"<a href=\"{imageLink}\"><img src=\"{thumbnailSrc}\" alt=\"{cp.Utils.EncodeHTML(imageName)}\" style=\"max-width:{thumbnailWidth}px;\"></a>";
                        }
                        // -- extract just the filename from the path
                        int lastSlash = imageFilename.LastIndexOf('/');
                        string displayFilename = lastSlash >= 0 ? imageFilename.Substring(lastSlash + 1) : imageFilename;
                        //
                        layoutBuilder.addRow();
                        layoutBuilder.addRowEllipseMenuItem("Edit Image", imageLink);
                        layoutBuilder.setCell((rowPtr + 1).ToString());
                        layoutBuilder.setCellHtml(thumbnailHtml);
                        layoutBuilder.setCellHtml($"<a href=\"{imageLink}\">{cp.Utils.EncodeHTML(string.IsNullOrEmpty(imageName) ? "(no name)" : imageName)}</a>", imageName);
                        layoutBuilder.setCell(displayFilename);
                        layoutBuilder.setCell(imageName);
                        layoutBuilder.setCell(imageDescription);
                        rowPtr++;
                    }
                }
                //
                layoutBuilder.recordCount = rowPtr;
                //
                // -- layout settings
                layoutBuilder.title = "Post Images";
                layoutBuilder.description = "";
                layoutBuilder.includeForm = true;
                layoutBuilder.includeBodyColor = true;
                layoutBuilder.includeBodyPadding = true;
                layoutBuilder.isOuterContainer = false;
                //
                // -- feature subnav
                cp.Doc.AddRefreshQueryString(constants.rnBlogId, blogId);
                cp.Doc.AddRefreshQueryString(constants.rnBlogPostId, postId);
                layoutBuilder.portalSubNavTitleList.Add($"{blogName}, #{blogId}");
                layoutBuilder.portalSubNavTitleList.Add(postName);
                //
                // -- buttons
                layoutBuilder.addFormButton(constants.buttonAdd);
                layoutBuilder.addFormButton(constants.buttonOK);
                layoutBuilder.addFormButton(constants.buttonCancel);
                //
                // -- hiddens
                layoutBuilder.addFormHidden(constants.rnSrcFormId, constants.formIdBlogPostImages);
                layoutBuilder.addFormHidden(constants.rnBlogPostId, postId);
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
