namespace JobSearch.Api.Services.Linkedin;

/// <summary>
/// CSS selectors for LinkedIn Feed navigation and interactions.
/// Organized by functional area for maintainability.
/// </summary>
public static class LinkedInFeedSelectors
{
    /// <summary>
    /// Feed container and post structure selectors.
    /// </summary>
    public static class Feed
    {
        /// <summary>Main feed container with infinite scroll.</summary>
        public const string Container = "div.scaffold-finite-scroll__content";

        /// <summary>Individual feed post container.</summary>
        public const string Post = "div.feed-shared-update-v2";

        /// <summary>Post text content area.</summary>
        public const string PostText = "div.update-components-text";

        /// <summary>Post author name element.</summary>
        public const string PostAuthor = "span.update-components-actor__name";

        /// <summary>Post author link element (contains profile URL).</summary>
        public const string PostAuthorLink = "a.update-components-actor__meta-link";

        /// <summary>Data attribute for unique post identification.</summary>
        public const string PostUrnAttribute = "data-urn";

        /// <summary>"See more" button to expand truncated post text.</summary>
        public const string SeeMoreButton = "button.feed-shared-inline-show-more-text__see-more-less-toggle";
    }

    /// <summary>
    /// Like button selectors and states.
    /// </summary>
    public static class Like
    {
        /// <summary>The clickable like button trigger (main post only, excludes comment likes).</summary>
        public const string Button = "button.react-button__trigger[aria-label='React Like']";

        /// <summary>Like button when already liked (aria-pressed=true).</summary>
        public const string ButtonLiked = "button.react-button__trigger[aria-label='React Like'][aria-pressed='true']";

        /// <summary>Like button when not liked (aria-pressed=false).</summary>
        public const string ButtonNotLiked = "button.react-button__trigger[aria-label='React Like'][aria-pressed='false']";
    }

    /// <summary>
    /// Repost/Share button and dropdown selectors.
    /// </summary>
    public static class Repost
    {
        /// <summary>Main repost button that opens dropdown.</summary>
        public const string Button = "button.social-reshare-button";

        /// <summary>Dropdown content container.</summary>
        public const string DropdownContent = "div.social-reshare-button__share-dropdown-content";

        /// <summary>Dropdown menu container.</summary>
        public const string DropdownMenu = "div.artdeco-dropdown__content";

        /// <summary>Dropdown item base selector.</summary>
        public const string DropdownItem = "div.artdeco-dropdown__item";

        /// <summary>Instant repost option (no comment).</summary>
        public const string InstantRepostButton = "button[data-control-name='reshare_instant']";

        /// <summary>Repost with thoughts option text.</summary>
        public const string WithThoughtsText = "Repost with your thoughts";

        /// <summary>Instant repost option text.</summary>
        public const string InstantText = "Repost";
    }

    /// <summary>
    /// Comment section selectors.
    /// </summary>
    public static class Comment
    {
        /// <summary>Comment button to open comment section.</summary>
        public const string Button = "button.comment-button";

        /// <summary>Comment text input area (Quill editor - contenteditable div).</summary>
        public const string TextArea = "div.comments-comment-texteditor div.ql-editor[contenteditable='true']";

        /// <summary>Alternative selector for comment text area.</summary>
        public const string TextAreaAlt = "div.ql-editor[data-placeholder*='comment' i]";

        /// <summary>Comment form container.</summary>
        public const string Form = "form.comments-comment-box__form";

        /// <summary>Submit button to post the comment.</summary>
        public const string SubmitButton = "button.comments-comment-box__submit-button--cr";

        /// <summary>Container for all comments on a post.</summary>
        public const string ListContainer = "div.comments-comments-list";

        /// <summary>Individual comment item.</summary>
        public const string Item = "article.comments-comment-entity";

        /// <summary>Comment text content.</summary>
        public const string ItemContent = "span.comments-comment-item__main-content";

        /// <summary>Comment author name.</summary>
        public const string ItemAuthor = "span.comments-comment-meta__description-title";

        /// <summary>Comment reaction/like button (shows count).</summary>
        public const string ReactionButton = "button.comments-comment-social-bar__reactions-count--cr";

        /// <summary>Reply button on a comment.</summary>
        public const string ReplyButton = "button.comments-comment-social-bar__reply-action-button--cr";

        /// <summary>Load more comments button.</summary>
        public const string LoadMoreButton = "button.comments-comments-list__load-more-comments-button--cr";

        /// <summary>Reply box container (appears after clicking reply on a comment).</summary>
        public const string ReplyBox = "div.comments-comment-box--reply";

        /// <summary>Reply text area (appears after clicking reply).</summary>
        public const string ReplyTextArea = "div.comments-comment-box--reply div.ql-editor[contenteditable='true']";

        /// <summary>Reply submit button.</summary>
        public const string ReplySubmitButton = "div.comments-comment-box--reply button.comments-comment-box__submit-button--cr";
    }

    /// <summary>
    /// Modal/Dialog selectors for share with comment.
    /// </summary>
    public static class Modal
    {
        /// <summary>Generic artdeco modal container.</summary>
        public const string Container = "div.artdeco-modal";

        /// <summary>Modal overlay/backdrop.</summary>
        public const string Overlay = "div.artdeco-modal-overlay";

        /// <summary>Modal dismiss button (X).</summary>
        public const string DismissButton = "button.artdeco-modal__dismiss";

        /// <summary>Share modal text editor.</summary>
        public const string ShareTextEditor = "div.share-box-v2__modal div.ql-editor";

        /// <summary>Share modal post button.</summary>
        public const string SharePostButton = "button.share-box-v2__post-button";

        /// <summary>Alternative share post button selector.</summary>
        public const string SharePostButtonAlt = "button.share-actions__primary-action";
    }

    /// <summary>
    /// Social actions bar selectors (common to all posts).
    /// </summary>
    public static class SocialBar
    {
        /// <summary>Social actions container.</summary>
        public const string Container = "div.social-details-social-activity";

        /// <summary>All action buttons in the bar.</summary>
        public const string ActionButtons = "button.social-actions-button";
    }

    /// <summary>
    /// Post metrics selectors (likes, comments counts).
    /// </summary>
    public static class Metrics
    {
        /// <summary>Reactions/likes container (li element).</summary>
        public const string ReactionsContainer = "li.social-details-social-counts__reactions";

        /// <summary>Reactions count fallback number span (e.g., contains "20").</summary>
        public const string ReactionsCountNumber = "span.social-details-social-counts__social-proof-fallback-number";

        /// <summary>Reactions button with data-reaction-details attribute.</summary>
        public const string ReactionsButton = "button[data-reaction-details]";

        /// <summary>Comments count container (li element).</summary>
        public const string CommentsCountContainer = "li.social-details-social-counts__comments";

        /// <summary>Comments count button (text like "4 comments").</summary>
        public const string CommentsCountButton = "li.social-details-social-counts__comments button";
    }
}
