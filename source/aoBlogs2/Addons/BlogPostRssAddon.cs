
using Contensive.BaseClasses;
using Contensive.Blog.Models;
using Contensive.Models.Db;
using System;
using System.Data;

namespace Contensive.Blog {
    public class BlogPostRssAddon : AddonBaseClass {
        //
        public const string guidPortalFeature = constants.guidPortalFeatureBlogPostRss;
        public const string guidAddon = constants.guidAddonBlogPostRss;
        //
        public override object Execute(CPBaseClass cp) {
            try {
                if (!cp.User.IsAdmin) { return "<p>You are not authorized to access this feature.</p>"; }
                if (!cp.AdminUI.EndpointContainsPortal()) {
                    cp.Log.Warn($"BlogPostRssAddon, endpoint does not contain portal, redirecting to BlogList");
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
                if (button == constants.buttonSave || button == constants.buttonOK) {
                    //
                    // -- save
                    var post = DbBaseModel.create<BlogEntryModel>(cp, postId);
                    if (post != null) {
                        post.rssTitle = cp.Doc.GetTextUnsafe("rnPostRssTitle");
                        post.rssDescription = cp.Doc.GetTextUnsafe("rnPostRssDescription");
                        post.podcastMediaLink = cp.Doc.GetTextUnsafe("rnPostPodcastMediaLink");
                        post.save(cp);
                        //
                        // -- handle RSS feed inclusion checkbox
                        if (blogId == 0) { blogId = post.blogId; }
                        var blog = DbBaseModel.create<BlogModel>(cp, blogId);
                        if (blog != null) {
                            var rssFeed = RSSFeedModel.verifyFeed(cp, blog);
                            if (rssFeed != null) {
                                bool includeInRss = cp.Doc.GetBoolean("rnIncludeInRss");
                                if (includeInRss) {
                                    RSSFeedBlogRuleModel.ensureRssFeedRule(cp, rssFeed.id, post.id, rssFeed.name, post.name);
                                } else {
                                    var existingRules = RSSFeedBlogRuleModel.createList(cp, $"(RSSFeedID={rssFeed.id})and(BlogPostID={post.id})");
                                    foreach (var rule in existingRules) {
                                        RSSFeedBlogRuleModel.delete(cp, rule.id);
                                    }
                                }
                                RSSFeedModel.UpdateBlogFeed(cp);
                            }
                        }
                    }
                }
                if (button == constants.buttonCancel || button == constants.buttonOK) {
                    //
                    // -- return to post list
                    cp.Log.Warn($"BlogPostRssAddon, {button} button clicked, blogId [{blogId}], redirecting to BlogPostList");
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
                string postRssTitle = "";
                string postRssDescription = "";
                string postPodcastMediaLink = "";
                using (DataTable dtPost = cp.Db.ExecuteQuery($"select id,name,rssTitle,rssDescription,podcastMediaLink,blogId from ccBlogCopy where id={postId}")) {
                    if (dtPost?.Rows == null || dtPost.Rows.Count == 0) {
                        cp.Log.Warn($"BlogPostRssAddon, post not found, blogId [{blogId}], postId [{postId}], redirecting to BlogPostList");
                        return cp.AdminUI.RedirectToPortalFeature(constants.guidPortalShare, constants.guidPortalFeatureBlogPostList);
                    }
                    postName = cp.Utils.EncodeTextUnsafe(dtPost.Rows[0]["name"]);
                    postRssTitle = cp.Utils.EncodeTextUnsafe(dtPost.Rows[0]["rssTitle"]);
                    postRssDescription = cp.Utils.EncodeTextUnsafe(dtPost.Rows[0]["rssDescription"]);
                    postPodcastMediaLink = cp.Utils.EncodeTextUnsafe(dtPost.Rows[0]["podcastMediaLink"]);
                    if (blogId == 0) { blogId = cp.Utils.EncodeInteger(dtPost.Rows[0]["blogId"]); }
                }
                //
                // -- load blog by id including inactive records (admin context)
                string blogName = "";
                using (DataTable dtBlog = cp.Db.ExecuteQuery($"select id,name from ccBlogs where id={blogId}")) {
                    if (dtBlog?.Rows == null || dtBlog.Rows.Count == 0) {
                        cp.Log.Warn($"BlogPostRssAddon, blog not found, blogId [{blogId}], redirecting to BlogList");
                        return cp.AdminUI.RedirectToPortalFeature(constants.guidPortalShare, constants.guidPortalFeatureBlogList);
                    }
                    blogName = cp.Utils.EncodeTextUnsafe(dtBlog.Rows[0]["name"]);
                }
                //
                // -- check if an RSS feed rule exists for this post
                bool includeInRss = false;
                int rssFeedId = 0;
                string rssFeedName = "";
                var blog = DbBaseModel.create<BlogModel>(cp, blogId);
                if (blog != null) {
                    var rssFeed = RSSFeedModel.verifyFeed(cp, blog);
                    if (rssFeed != null) {
                        rssFeedId = rssFeed.id;
                        rssFeedName = rssFeed.name;
                        var existingRules = RSSFeedBlogRuleModel.createList(cp, $"(RSSFeedID={rssFeed.id})and(BlogPostID={postId})");
                        includeInRss = existingRules.Count > 0;
                    }
                }
                //
                var layoutBuilder = cp.AdminUI.CreateLayoutBuilderNameValue();
                layoutBuilder.callbackAddonGuid = constants.guidAddonBlogPostRss;
                //
                // -- form fields
                layoutBuilder.addRow();
                layoutBuilder.rowName = "Include in RSS Feed";
                layoutBuilder.rowValue = cp.Html5.CheckBox("rnIncludeInRss", includeInRss, "form-check-input");
                layoutBuilder.rowHelp = "When checked, this post will be included in the blog's RSS feed.";
                //
                layoutBuilder.addRow();
                layoutBuilder.rowName = "RSS Title";
                layoutBuilder.rowValue = cp.Html5.InputText("rnPostRssTitle", 255, postRssTitle, "form-control");
                layoutBuilder.rowHelp = "The title used in the RSS feed for this post.";
                //
                layoutBuilder.addRow();
                layoutBuilder.rowName = "RSS Description";
                layoutBuilder.rowValue = cp.Html5.InputText("rnPostRssDescription", 255, postRssDescription, "form-control");
                layoutBuilder.rowHelp = "The description used in the RSS feed for this post.";
                //
                layoutBuilder.addRow();
                layoutBuilder.rowName = "Podcast Media Link";
                layoutBuilder.rowValue = cp.Html5.InputText("rnPostPodcastMediaLink", 255, postPodcastMediaLink, "form-control");
                layoutBuilder.rowHelp = "A link to a video or audio file. The RSS feed will create it as a podcast enclosure.";
                //
                // -- layout settings
                layoutBuilder.title = "Post RSS";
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
                layoutBuilder.portalSubNavTitleList.Add($"{postName}");
                //
                // -- buttons
                layoutBuilder.addFormButton(constants.buttonOK);
                layoutBuilder.addFormButton(constants.buttonSave);
                layoutBuilder.addFormButton(constants.buttonCancel);
                //
                // -- hiddens
                layoutBuilder.addFormHidden(constants.rnSrcFormId, constants.formIdBlogPostRss);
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
