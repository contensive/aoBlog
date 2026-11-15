using Contensive.BaseClasses;
using Contensive.Blog.Controllers;
using Contensive.Blog.Models;
using Contensive.Models.Db;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Contensive.Blog.Views {
    // 
    public class BlogEntryCellView {
        // 
        // ====================================================================================
        // 
        public static string getBlogPostCell(CPBaseClass cp, ApplicationEnvironmentModel app, BlogEntryModel blogPost, List<BlogImageModel> blogImageList, bool isArticleView, bool IsSearchListing, ref int Return_CommentCnt, string entryEditLink, int entryIndex = 0) {
            int hint = 0;
            try {
                string result = "";
                hint = 10;
                // 
                // -- argument test
                if (blogPost is null)
                    throw new ApplicationException("BlogEntryCell called without valid BlogEntry");
                // 
                // -- verify link alias for this page
                int currentPageId = cp.Doc.PageId;
                if (currentPageId > 0) {
                    LinkAliasController.addLinkAlias(cp, blogPost.name, blogPost.id, $"getBlogPostCell()");
                    if (blogPost.blogpostpageid != currentPageId) {
                        blogPost.blogpostpageid = currentPageId;
                        blogPost.save(cp);
                    }
                } else {
                    cp.Log.Warn($"getBlogPostCell, cp.Doc.PageId is 0 for blogPost [{blogPost.id}] '{blogPost.name}', skipping link alias update");
                }
                //
                string qs = LinkAliasController.getLinkAliasQueryString(cp, blogPost.id);
                int linkPageId = currentPageId > 0 ? currentPageId : blogPost.blogpostpageid;
                string entryLink = cp.Content.GetPageLink(linkPageId, qs);
                hint = 20;
                string TagListRow = "";
                if (isArticleView) {
                    hint = 30;
                    // 
                    // -- article view
                    result += "<h1 class=\"aoBlogEntryName\">" + cp.Utils.EncodeHTML(blogPost.name) + "</h1>";
                    result += "<div class=\"aoBlogEntryCopy\">";
                    if (blogImageList.Count > 0) {
                        hint = 40;
                        string ThumbnailFilename = "";
                        string imageFilename = "";
                        string imageName = "";
                        string imageDescription = "";
                        BlogImageView.getBlogImage(cp, app, blogImageList.First(), ref ThumbnailFilename, ref imageFilename, ref imageDescription, ref imageName);
                        switch (blogPost.primaryImagePositionId) {
                            case 2: {
                                    // 
                                    // align right
                                    result += "<img alt=\"" + cp.Utils.EncodeHTML(imageName) + "\" title=\"" + cp.Utils.EncodeHTML(imageName) + "\" class=\"aoBlogEntryThumbnailRight\" src=\"" + _GenericController.encodeURLForHrefSrc(cp.Http.CdnFilePathPrefix + ThumbnailFilename) + "\" style=\"width:40%;\">";
                                    break;
                                }
                            case 3: {
                                    //
                                    // align left
                                    result += "<img alt=\"" + cp.Utils.EncodeHTML(imageName) + "\" title=\"" + cp.Utils.EncodeHTML(imageName) + "\" class=\"aoBlogEntryThumbnailLeft\" src=\"" + _GenericController.encodeURLForHrefSrc(cp.Http.CdnFilePathPrefix + ThumbnailFilename) + "\" style=\"width:40%;\">";
                                    break;
                                }
                            //
                            // hide
                            case 4: {
                                    break;
                                }

                            default: {
                                    //
                                    // 1 and none align per stylesheet
                                    result += "<img alt=\"" + cp.Utils.EncodeHTML(imageName) + "\" title=\"" + cp.Utils.EncodeHTML(imageName) + "\" class=\"aoBlogEntryThumbnail\" src=\"" + _GenericController.encodeURLForHrefSrc(cp.Http.CdnFilePathPrefix + ThumbnailFilename) + "\" style=\"width:40%;\">";
                                    break;
                                }
                        }
                    }
                    hint = 50;
                    result += blogPost.copy + "</div>";
                    if (app.sitePropertyAllowTags & !string.IsNullOrEmpty(blogPost.tagList)) {
                        hint = 60;
                        // 
                        // -- make a clickable section
                        string clickableLinkList = "";
                        string[] tags = blogPost.tagList.Replace(",", "\r\n").Split(new[] { "\r\n" }, StringSplitOptions.None);
                        foreach (var tag in tags) {
                            string Link = app.blogBaseLink + "?" + constants.rnFormID + "=" + constants.FormBlogSearch + "&" + constants.rnQueryTag + "=" + cp.Utils.EncodeHTML(tag);
                            clickableLinkList += ", <a href=\"" + Link + "\">" + cp.Utils.EncodeHTML(tag) + "</a>";
                        }
                        TagListRow = "<div class=\"aoBlogTagListSection\"><div class=\"aoBlogTagListHeader\">Tags</div><div class=\"aoBlogTagList\">" + clickableLinkList.Substring(2) + "</div></div>";



                    }
                }
                else {
                    hint = 70;
                    // 
                    // -- list view
                    result += "\r\n" + entryEditLink + "<h2 class=\"aoBlogEntryName\"><a href=\"" + entryLink + "\">" + cp.Utils.EncodeHTML(blogPost.name) + "</a></h2>";
                    result += "<div class=\"aoBlogEntryCopy\">";
                    if (blogImageList.Count > 0) {
                        hint = 80;
                        string ThumbnailFilename = "";
                        string imageFilename = "";
                        string imageName = "";
                        string imageDescription = "";
                        BlogImageView.getBlogImage(cp, app, blogImageList.First(), ref ThumbnailFilename, ref imageFilename, ref imageDescription, ref imageName);
                        if (!string.IsNullOrEmpty(ThumbnailFilename)) {
                            switch (blogPost.primaryImagePositionId) {
                                case 2: {
                                        // 
                                        // align right
                                        // 
                                        result += "<a href=\"" + entryLink + "\"><img alt=\"" + cp.Utils.EncodeHTML(imageName) + "\" title=\"" + cp.Utils.EncodeHTML(imageName) + "\" class=\"aoBlogEntryThumbnailRight\" src=\"" + _GenericController.encodeURLForHrefSrc(cp.Http.CdnFilePathPrefix + ThumbnailFilename) + "\" style=\"width:25%;\"></a>";
                                        break;
                                    }
                                case 3: {
                                        //
                                        // align left
                                        //
                                        result += "<a href=\"" + entryLink + "\"><img alt=\"" + cp.Utils.EncodeHTML(imageName) + "\" title=\"" + cp.Utils.EncodeHTML(imageName) + "\" class=\"aoBlogEntryThumbnailLeft\" src=\"" + _GenericController.encodeURLForHrefSrc(cp.Http.CdnFilePathPrefix + ThumbnailFilename) + "\" style=\"width:25%;\"></a>";
                                        break;
                                    }
                                //
                                // hide
                                //
                                case 4: {
                                        break;
                                    }

                                default: {
                                        //
                                        // 1 and none align per stylesheet
                                        //
                                        result += "<a href=\"" + entryLink + "\"><img alt=\"" + cp.Utils.EncodeHTML(imageName) + "\" title=\"" + cp.Utils.EncodeHTML(imageName) + "\" class=\"aoBlogEntryThumbnail\" src=\"" + _GenericController.encodeURLForHrefSrc(cp.Http.CdnFilePathPrefix + ThumbnailFilename) + "\" style=\"width:25%;\"></a>";
                                        break;
                                    }

                            }
                        }
                    }
                    result += "<p>" + _GenericController.getBriefCopy(cp, blogPost.copy, app.blog.overviewLength) + "</p></div>";
                    result += "<div class=\"aoBlogEntryReadMore\"><a href=\"" + entryLink + "\">Read More</a></div>";
                }
                hint = 90;
                // 
                // Podcast link
                // 
                if (!string.IsNullOrEmpty(blogPost.podcastMediaLink)) {
                    cp.Doc.SetProperty("Media Link", blogPost.podcastMediaLink);
                    cp.Doc.SetProperty("Media Link", blogPost.podcastSize.ToString());
                    cp.Doc.SetProperty("Hide Player", "True");
                    cp.Doc.SetProperty("Auto Start", "False");
                    // 
                    result += cp.Addon.Execute(constants.addonGuidWebcast);
                }
                hint = 100;
                // 
                // Author Row
                // 
                string rowCopy = "";
                var datePublished = blogPost.datePublished;
                if (datePublished is null)
                    datePublished = blogPost.dateAdded;
                // 
                if (blogPost.authorMemberId == 0 & blogPost.createdBy > 0) {
                    blogPost.authorMemberId = cp.Utils.EncodeInteger(blogPost.createdBy);
                    blogPost.save(cp);
                }
                var author = DbBaseModel.create<Models.PersonModel>(cp, blogPost.authorMemberId);
                if (author is not null) {
                    rowCopy += "By " + author.name;
                    if (datePublished.HasValue && datePublished.Value != DateTime.MinValue) {
                        rowCopy += $" | {cp.Utils.EncodeDate(datePublished):MMMM dd, yyyy}";
                    }
                }
                else if (datePublished.HasValue && datePublished.Value != DateTime.MinValue) {
                    rowCopy += $"{cp.Utils.EncodeDate(datePublished):MMMM dd, yyyy}";
                }
                var visit = DbBaseModel.create<VisitModel>(cp, cp.Visit.Id);
                if (blogPost.allowComments & (visit is not null && cp.Visit.CookieSupport & !visit.bot)) {
                    hint = 110;
                    // 
                    // Show comment count
                    var BlogCommentModelList = DbBaseModel.createList<BlogCommentModel>(cp, "(Approved<>0)and(EntryID=" + blogPost.id + ")");
                    if (isArticleView) {
                        if (BlogCommentModelList.Count == 1) {
                            rowCopy += " | 1 Comment";
                        }
                        else if (BlogCommentModelList.Count > 1) {
                            rowCopy += " | " + BlogCommentModelList.Count + " Comments&nbsp;(" + BlogCommentModelList.Count + ")";
                        }
                    }
                    else {
                        qs = app.blogBaseLink;
                        qs = cp.Utils.ModifyQueryString(qs, constants.RequestNameBlogEntryID, blogPost.id.ToString());
                        qs = cp.Utils.ModifyQueryString(qs, constants.rnFormID, constants.FormBlogPostDetails.ToString());
                        if (BlogCommentModelList.Count == 0) {
                            rowCopy += " | <a href=\"" + entryLink + "\">Comment</a>";
                        }
                        else {
                            rowCopy += " | <a href=\"" + entryLink + "\">Comments</a>&nbsp;(" + BlogCommentModelList.Count + ")";
                        }
                    }
                }
                if (!string.IsNullOrEmpty(rowCopy)) {
                    result += "<div class=\"aoBlogEntryByLine\">Posted " + rowCopy + "</div>";
                }
                hint = 120;
                // 
                // Tag List Row
                // 
                if (!string.IsNullOrEmpty(TagListRow)) {
                    result += TagListRow;
                }
                string toolLine = "";
                var CommentPtr = default(int);
                if (blogPost.allowComments & cp.Visit.CookieSupport & (visit is not null && !visit.bot)) {
                    hint = 130;
                    // 
                    // --
                    if (!isArticleView) {
                        hint = 140;
                        // 
                        // Show comment count
                        // 
                        var BlogCommentModelList = DbBaseModel.createList<BlogCommentModel>(cp, "(Approved<>0)and(EntryID=" + blogPost.id + ")");
                        // 
                        qs = app.blogBaseLink;
                        qs = cp.Utils.ModifyQueryString(qs, constants.RequestNameBlogEntryID, blogPost.id.ToString());
                        qs = cp.Utils.ModifyQueryString(qs, constants.rnFormID, constants.FormBlogPostDetails.ToString());
                        string CommentLine = "";
                        if (BlogCommentModelList.Count == 0) {
                            CommentLine = CommentLine + "<a href=\"?" + qs + "\">Comment</a>";
                        }
                        else {
                            CommentLine = CommentLine + "<a href=\"?" + qs + "\">Comments</a>&nbsp;(" + BlogCommentModelList.Count + ")";
                        }

                        // get the unapproved comments
                        if (app.user != null && app.user.isBlogEditor(cp, app.blog)) {
                            hint = 150;
                            var BlogUnapprovedCommentModelList = DbBaseModel.createList<BlogCommentModel>(cp, "(Approved=0)and(EntryID=" + blogPost.id + ")");
                            int unapprovedCommentCount = BlogUnapprovedCommentModelList.Count;
                            if (!string.IsNullOrEmpty(toolLine)) {
                                toolLine = toolLine + "&nbsp;|&nbsp;";
                            }
                            toolLine = toolLine + "Unapproved Comments (" + unapprovedCommentCount + ")";
                            qs = app.blogBaseLink;
                            qs = cp.Utils.ModifyQueryString(qs, constants.RequestNameBlogEntryID, blogPost.id.ToString());
                            qs = cp.Utils.ModifyQueryString(qs, constants.rnFormID, constants.FormBlogEntryEditor.ToString());
                            if (!string.IsNullOrEmpty(toolLine)) {
                                toolLine = toolLine + "&nbsp;|&nbsp;";
                            }
                            toolLine = toolLine + "<a href=\"?" + qs + "\">Edit</a>";
                        }
                    }
                    else {
                        hint = 160;
                        // 
                        // Show all comments
                        // 
                        string Criteria = "(EntryID=" + blogPost.id + ")";
                        if (app.user == null || !app.user.isBlogEditor(cp, app.blog)) {
                            // 
                            // non-owner - just approved comments plus your own comments
                            // 
                            Criteria += "and((Approved<>0)or(createdby=" + cp.User.Id + "))";
                        }
                        var BlogCommentModelList = DbBaseModel.createList<BlogCommentModel>(cp, Criteria, "dateAdded");
                        if (BlogCommentModelList.Count > 0) {
                            string Divider = "<div class=\"aoBlogCommentDivider\">&nbsp;</div>";
                            result += "<div class=\"aoBlogCommentHeader\">Comments</div>";
                            result += "\r\n" + Divider;
                            CommentPtr = 0;
                            foreach (var blogComment in DbBaseModel.createList<BlogCommentModel>(cp, Criteria)) {
                                string fieldSuffix = $"{entryIndex}.{CommentPtr}";
                                result += BlogCommentCellView.getBlogCommentCell(cp, app.blog, blogPost, blogComment, app.user, false, fieldSuffix);
                                result += "\r\n" + Divider;
                                CommentPtr += 1;
                            }
                        }
                    }
                }
                hint = 170;
                // 
                if (!string.IsNullOrEmpty(toolLine)) {
                    result += "<div class=\"aoBlogToolLink\">" + toolLine + "</div>";
                }
                result += "\r\n" + cp.Html.Hidden($"CommentCnt{entryIndex}", CommentPtr.ToString());
                // 
                Return_CommentCnt = CommentPtr;
                return result;
            }
            catch (Exception ex) {
                cp.Site.ErrorReport(ex, "hint " + hint);
                throw;
            }
        }
    }
}