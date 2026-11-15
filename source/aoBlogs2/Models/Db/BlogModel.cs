using Contensive.Blog.Controllers;
using Contensive.BaseClasses;
using Contensive.DesignBlockBase.Models.Db;
using Contensive.Models.Db;
using System;
using System.Runtime.CompilerServices;
using System.Data;

namespace Contensive.Blog.Models {
    public class BlogModel : SettingsBaseModel {
        // 
        // ====================================================================================================
        public static DbBaseTableMetadataModel tableMetadata { get; private set; } = new DbBaseTableMetadataModel("Blogs", "ccBlogs", "default", false);
        // -- const
        // 
        // ====================================================================================================
        // -- instance properties
        public bool allowAnonymous { get; set; }
        public bool allowArchiveList { get; set; }
        public bool allowArticleCTA { get; set; }
        public bool allowCategories { get; set; }
        public bool allowEmailSubscribe { get; set; }
        public bool allowFacebookLink { get; set; }
        public bool allowGooglePlusLink { get; set; }
        public bool allowRSSSubscribe { get; set; }
        public bool allowSearch { get; set; }
        public bool allowTwitterLink { get; set; }
        // Public Property AuthoringGroupID As Integer
        public bool autoApproveComments { get; set; }
        public string briefFilename { get; set; }
        public string caption { get; set; }
        public string copy { get; set; }
        public bool emailComment { get; set; }
        public int emailSubscribeGroupId { get; set; }
        public string facebookLink { get; set; }
        public string followUsCaption { get; set; }
        public string googlePlusLink { get; set; }
        public int imageWidthMax { get; set; }
        public int defaultImageAspectRatioId { get; set; }
        public int overviewLength { get; set; }
        public int ownerMemberId { get; set; }
        public int postsToDisplay { get; set; }
        public bool recaptcha { get; set; }
        public int blogUpdateAlarmDays { get; set; }
        public DateTime? blogUpdateAlarmSnoozeDate { get; set; }
        public int rssFeedId { get; set; }
        public int thumbnailImageWidth { get; set; }
        public string twitterLink { get; set; }
        public FieldTypeFile defaultImageFilename { get; set; }
        /// <summary>
        /// Meta data for the landing page of the blog
        /// </summary>
        /// <returns></returns>
        public string metaTitle { get; set; }
        public string metaDescription { get; set; }
        public string metaKeywordList { get; set; }
        //
        // ====================================================================================================
        /// <summary>
        /// Required by renderWidget pattern. Finds or creates the settings record for this widget instance.
        /// </summary>
        public static new BlogModel createOrAddSettings(CPBaseClass cp, string settingsGuid, string recordNameSuffix) {
            try {
                var result = create<BlogModel>(cp, settingsGuid);
                if (result != null) { return result; }
                //
                // -- no existing blog, use verifyBlog to create a default
                result = verifyBlog(cp, settingsGuid);
                if (result != null) { return result; }
                //
                // -- create minimal default
                result = addDefault<BlogModel>(cp);
                result.name = $"{tableMetadata.contentName} {result.id}, created {DateTime.Now}" + (string.IsNullOrEmpty(recordNameSuffix) ? "" : $", {recordNameSuffix}");
                result.ccguid = settingsGuid;
                result.save(cp);
                cp.Content.LatestContentModifiedDate.Track(result.modifiedDate);
                return result;
            } catch (Exception ex) {
                cp.Site.ErrorReport($"Error in BlogModel createOrAddSettings: {ex}");
                return new BlogModel();
            }
        }
        //
        // ====================================================================================================
        /// <summary>
        /// Create a new default blog, ready to use.
        /// admin user
        ///     return blog if found
        ///     if inactive blog found, return null. user should should a message that the blog is inactive
        ///     if no blog found create a new blog
        /// if not admin user
        ///     return blog if found
        ///     if no blog or inactive, return null
        /// </summary>
        /// <param name="cp"></param>
        /// <param name="instanceGuid"></param>
        /// <returns></returns>
        public static BlogModel verifyBlog(CPBaseClass cp, string instanceGuid) {
            try {
                var Blog = create<BlogModel>(cp, instanceGuid);
                if (Blog is not null) { return Blog; }
                //
                // -- no blog or inactive blog
                // -- if not admin, return null
                if (!cp.User.IsAdmin) {  return null;  }
                //
                using (DataTable dt = cp.Db.ExecuteQuery($"select id from ccBlogs where (active=0)and(ccguid={cp.Db.EncodeSQLText(instanceGuid)})")) {
                    if( dt.Rows.Count > 0 ) {
                        //
                        // -- admin user, inactive blog, return null
                        return null;
                    };
                }
                //
                // -- admin user, missing blog, create default
                Blog = addDefault<BlogModel>(cp);
                Blog.name = $"Blog {Blog.id} Name (please update), created {DateTime.Now} by {cp.User.Name} on page '{cp.Doc.PageId}, {cp.Doc.PageName}'";
                Blog.caption = $"Blog {Blog.id} Caption (please update)";
                Blog.copy = "<p>This is the description of your new blog. It always appears at the top of your list of blog posts. Edit or remove this description by editing the blog features.</p>";
                Blog.ownerMemberId = cp.User.Id;
                Blog.allowAnonymous = true;
                Blog.autoApproveComments = false;
                Blog.allowCategories = true;
                Blog.postsToDisplay = 5;
                Blog.overviewLength = 500;
                Blog.thumbnailImageWidth = 200;
                Blog.imageWidthMax = 800;
                Blog.defaultImageAspectRatioId = 5; // 16:9 aspect ratio
                Blog.allowArticleCTA = true;
                Blog.ccguid = instanceGuid;
                Blog.save(cp);
                var rssFeed = RSSFeedModel.verifyFeed(cp, Blog);
                Blog.rssFeedId = rssFeed is not null ? rssFeed.id : 0;
                Blog.save(cp);

                var blogEntry = DbBaseModel.addDefault<BlogEntryModel>(cp);
                if (blogEntry is not null) {
                    blogEntry.blogId = Blog.id;
                    blogEntry.name = $"Blog Post (please update)";
                    blogEntry.rssTitle = "";
                    blogEntry.copy = cp.PrivateFiles.Read(@"blogs\defaultpostcopy.txt");
                    blogEntry.rssDescription = _GenericController.getBriefCopy(cp, blogEntry.copy, 150);
                    blogEntry.save(cp);
                    //
                    if (cp.Doc.PageId > 0) {
                        LinkAliasController.addLinkAlias(cp, blogEntry.name, blogEntry.id, $"verifyBlog()");
                    } else {
                        cp.Log.Warn($"verifyBlog, cp.Doc.PageId is 0 for new blogEntry [{blogEntry.id}] '{blogEntry.name}', skipping link alias creation");
                    }
                }
                // 
                // Add this new default post to the new feed
                // 
                var RSSFeedBlogRules = RSSFeedBlogRuleModel.@add(cp);
                if (RSSFeedBlogRules is not null) {
                    RSSFeedBlogRules.RSSFeedID = rssFeed.id;
                    RSSFeedBlogRules.BlogPostID = blogEntry.id;
                    RSSFeedBlogRules.name = "RSS Feed [" + rssFeed.name + "], Blog Post [" + blogEntry.name + "]";
                    RSSFeedBlogRules.save(cp);
                }
                // 
                // Add this new Call to Action
                // 
                var callToAction = create<CallsToActionModel>(cp, constants.guidDefaultCallToAction);
                if (callToAction is null) {
                    callToAction = addDefault<CallsToActionModel>(cp);
                    callToAction.name = "Sample Call To Action Widget";
                    callToAction.link = "http://www.Contensive.com";
                    callToAction.headline = "Manage Your Web Presence";
                    callToAction.brief = "<p>The best all-in-one-place solution to build and manage your online web presence membership community.</p>";
                    callToAction.ccguid = constants.guidDefaultCallToAction;
                    callToAction.save(cp);
                }
                // 
                RSSFeedModel.UpdateBlogFeed(cp);
                // 
                return Blog;
            } catch (Exception ex) {
                cp.Site.ErrorReport(ex);
                throw new ApplicationException("Exception creating default blog");
            }
        }
    }
}