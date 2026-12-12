using MaybeResults;
using snowcoreBlog.Backend.Articles.Context;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;

namespace snowcoreBlog.Backend.Articles.Delegates;

public delegate Task<IMaybe<ArticleAdminDto>> SubmitArticleForReviewDelegate(SubmitArticleForReviewContext context, CancellationToken token = default);
