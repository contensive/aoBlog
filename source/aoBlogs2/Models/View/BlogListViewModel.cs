
using Contensive.BaseClasses;
using Contensive.Blog.Controllers;
using Contensive.Blog.Views;
using Contensive.Models.Db;
using System;
using System.Collections.Generic;

namespace Contensive.Blog.Models.View {
    public class BlogListViewModel {
        //
        // -- blog header
        public bool hasDescription { get; set; }
        public string description { get; set; }
        public bool hasCategory { get; set; }
        public string categoryName { get; set; }
        //
        // -- posts
        public bool hasPosts { get; set; }
        public string postCellsHtml { get; set; }
        public string noneMessage { get; set; }
        //
        // -- pagination
        public string paginationHtml { get; set; }
        //
        // -- footer
        public string addLinkHtml { get; set; }
        public bool hasRssFeed { get; set; }
        public string rssFeedUrl { get; set; }
        public string rssFeedName { get; set; }
        public string rssIcon { get; set; }
        //
        // -- pagination data (used by layout-level caption)
        public int pageNumber { get; set; }
        public int pageCount { get; set; }
        //
        // -- hidden fields
        public string sourceFormId { get; set; }
        //
        //====================================================================================================
        /// <summary>
        /// Create the BlogListViewModel. Extracts rendering logic from ListView.getListView().
        /// </summary>
        public static BlogListViewModel create(CPBaseClass cp, ApplicationEnvironmentModel app, RequestModel request) {
            try {
                var result = new BlogListViewModel();
                var blog = app.blog;
                var user = app.user;
                var rssFeed = app.rssFeed;
                //
                string noneMsg = "There are no articles available";
                //
                // -- build criteria
                string criteria = $"(blogId={blog.id})";
                if (!cp.User.IsEditing()) {
                    criteria += $"and(COALESCE(datePublished,dateAdded)<{cp.Db.EncodeSQLDate(DateTime.Now)})";
                }
                var blogCategory = request.categoryId.Equals(0) ? null : DbBaseModel.create<BlogCategoriesModel>(cp, request.categoryId);
                if (blogCategory is not null) {
                    criteria += $"and(BlogCategoryID={request.categoryId})";
                    noneMsg = $"There are no articles available in the category {blogCategory.name}";
                    result.hasCategory = true;
                    result.categoryName = blogCategory.name;
                }
                int recordCount = DbBaseModel.getCount<BlogEntryModel>(cp, criteria);
                int pageCount = (int)Math.Round(Math.Truncate(recordCount / (double)blog.postsToDisplay + 0.999d));
                int pageNumber = request.page;
                if (pageNumber > pageCount) { pageNumber = pageCount; }
                if (pageNumber < 1) { pageNumber = 1; }
                string pageOneOfTenMsg = $"Page {pageNumber} of {pageCount}";
                //
                // -- pagination data (used by layout-level caption)
                result.pageNumber = pageNumber;
                result.pageCount = pageCount;
                //
                // -- description
                if (!string.IsNullOrEmpty(blog.copy)) {
                    result.hasDescription = true;
                    result.description = blog.copy;
                }
                //
                // -- render post cells
                var postList = DbBaseModel.createList<BlogEntryModel>(cp, criteria, "COALESCE(datePublished,dateAdded) desc", blog.postsToDisplay, pageNumber);
                var isBlogCategoryBlockedDict = new Dictionary<int, bool>();
                int recordsOnThisPage = 0;
                if (postList.Count == 0) {
                    result.noneMessage = noneMsg;
                } else {
                    result.hasPosts = true;
                    string postCellsHtml = "";
                    foreach (BlogEntryModel post in postList) {
                        BlogEntryModel.verifyPost(cp, post);
                        if (recordsOnThisPage >= blog.postsToDisplay) { break; }
                        bool isBlocked = false;
                        if (isBlogCategoryBlockedDict.ContainsKey(post.blogCategoryId)) {
                            isBlocked = isBlogCategoryBlockedDict[post.blogCategoryId];
                        } else {
                            var blogEntryCategory = DbBaseModel.create<BlogCategoriesModel>(cp, post.blogCategoryId);
                            if (blogEntryCategory is not null) {
                                if (blogEntryCategory.UserBlocking) {
                                    isBlocked = !_GenericController.isGroupListMember(cp, GroupModel.GetBlockingGroups(cp, blogEntryCategory.id));
                                }
                                isBlogCategoryBlockedDict.Add(post.blogCategoryId, isBlocked);
                            }
                        }
                        if (!isBlocked) {
                            List<BlogImageModel> blogImageList = BlogImageModel.getPostImageList(cp, post);
                            var postCellVm = BlogPostCellViewModel.create(cp, app, post, blogImageList, false, true, "");
                            postCellVm.hasSidebar = app.hasSidebar;
                            //
                            // -- add edit wrapper HTML as template variables (only when editing enabled)
                            if (cp.User.IsEditing()) {
                                string editWrapperHtml = _GenericController.addEditWrapper(cp, "EDIT_WRAPPER_PLACEHOLDER", post.id, post.name, BlogEntryModel.tableMetadata.contentName);
                                int placeholderIndex = editWrapperHtml.IndexOf("EDIT_WRAPPER_PLACEHOLDER");
                                if (placeholderIndex >= 0) {
                                    postCellVm.editWrapperStart = editWrapperHtml.Substring(0, placeholderIndex);
                                    postCellVm.editWrapperEnd = editWrapperHtml.Substring(placeholderIndex + "EDIT_WRAPPER_PLACEHOLDER".Length);
                                }
                            }
                            string blogArticleCell = cp.Mustache.Render(cp.Layout.GetLayout(constants.layoutGuidBlogPostCell, constants.layoutNameBlogPostCell, constants.layoutPathFilenameBlogPostCell), postCellVm);
                            postCellsHtml += blogArticleCell;
                        }
                        recordsOnThisPage++;
                    }
                    result.postCellsHtml = postCellsHtml;
                }
                //
                // -- pagination
                result.paginationHtml = PaginationController.getRecordPagination(cp, app.pageId, blog.postsToDisplay, pageNumber, recordsOnThisPage, recordCount);
                //
                // -- footer
                if (user != null && user.isBlogEditor(cp, blog)) {
                    result.addLinkHtml = cp.Content.GetAddLink(BlogEntryModel.tableMetadata.contentName, $"blogId={app.blog.id}", false, app.userIsEditing, false);
                }
                //
                // -- RSS feed link
                if (!string.IsNullOrEmpty(rssFeed.rssFilename)) {
                    result.hasRssFeed = true;
                    result.rssFeedUrl = cp.Http.CdnFilePathPrefix + rssFeed.rssFilename;
                    result.rssFeedName = rssFeed.name;
                    result.rssIcon = constants.iconRSS_16x16;
                }
                //
                result.sourceFormId = constants.FormBlogPostList.ToString();
                //
                // -- set metadata
                MetadataController.setBlogMetadata(app, blog, pageCount, pageNumber, pageOneOfTenMsg);
                //
                return result;
            } catch (Exception ex) {
                cp.Site.ErrorReport(ex, "BlogListViewModel.create");
                return new BlogListViewModel();
            }
        }
    }
}
