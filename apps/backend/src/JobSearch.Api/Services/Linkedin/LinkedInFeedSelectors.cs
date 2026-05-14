namespace JobSearch.Api.Services.Linkedin;

/// <summary>
/// CSS selectors for LinkedIn Feed navigation and interactions.
/// Organized by functional area for maintainability.
/// Uses stable attributes (role, data-testid, aria-label) instead of CSS classes
/// since LinkedIn uses CSS-in-JS with hashed class names that change frequently.
/// </summary>
public static class LinkedInFeedSelectors
{
    /// <summary>
    /// Feed container and post structure selectors.
    /// </summary>
    public static class Feed
    {
        /// <summary>Main feed container - uses data-testid for stability.</summary>
        public const string Container = "[data-testid='mainFeed']";

        /// <summary>Individual feed post container - uses role attribute for stability.</summary>
        public const string Post = "[data-testid='mainFeed'] [role='listitem']";

        /// <summary>Post text content area - uses data-testid for stability.</summary>
        public const string PostText = "[data-testid='expandable-text-box']";

        /// <summary>Post author name element - fallback to link with profile URL.</summary>
        public const string PostAuthor = "a[href*='/in/'] p";

        /// <summary>Post author link element (contains profile URL).</summary>
        public const string PostAuthorLink = "a[href*='/in/']";

        /// <summary>Data attribute for unique post identification - using componentkey as fallback.</summary>
        public const string PostUrnAttribute = "componentkey";

        /// <summary>"See more" button to expand truncated post text.</summary>
        public const string SeeMoreButton = "[data-testid='expandable-text-button']";

        /// <summary>Legacy selector for backwards compatibility.</summary>
        public const string PostLegacy = "div.feed-shared-update-v2";
    }

    /// <summary>
    /// Like button selectors and states.
    /// Uses aria-label for stability since LinkedIn uses CSS-in-JS.
    /// </summary>
    public static class Like
    {
        /// <summary>The clickable like button trigger - uses aria-label for stability.</summary>
        public const string Button = "button[aria-label*='Reaction button state']";

        /// <summary>Like button when already liked (contains "liked" in aria-label).</summary>
        public const string ButtonLiked = "button[aria-label*='Reaction button state'][aria-label*='liked']";

        /// <summary>Like button when not liked (contains "no reaction" in aria-label).</summary>
        public const string ButtonNotLiked = "button[aria-label*='Reaction button state: no reaction']";

        /// <summary>Legacy selector for backwards compatibility.</summary>
        public const string ButtonLegacy = "button.react-button__trigger[aria-label='React Like']";
    }

    /// <summary>
    /// Repost/Share button and dropdown selectors.
    /// Uses SVG id and aria attributes for stability.
    /// </summary>
    public static class Repost
    {
        /// <summary>Main repost button - identified by containing repost SVG icon.</summary>
        public const string Button = "button:has(svg[id='repost-small'])";

        /// <summary>Dropdown menu container - generic modal/dropdown.</summary>
        public const string DropdownMenu = "[role='menu']";

        /// <summary>Dropdown item base selector.</summary>
        public const string DropdownItem = "[role='menuitem']";

        /// <summary>Instant repost option text.</summary>
        public const string InstantText = "Repost";

        /// <summary>Repost with thoughts option text.</summary>
        public const string WithThoughtsText = "Repost with your thoughts";

        /// <summary>Instant repost button - legacy selector still used for action execution.</summary>
        public const string InstantRepostButton = "button[data-control-name='reshare_instant']";

        /// <summary>Legacy selectors for backwards compatibility.</summary>
        public const string ButtonLegacy = "button.social-reshare-button";
        public const string DropdownContentLegacy = "div.social-reshare-button__share-dropdown-content";
        public const string DropdownMenuLegacy = "div.artdeco-dropdown__content";
        public const string DropdownItemLegacy = "div.artdeco-dropdown__item";
        public const string InstantRepostButtonLegacy = "button[data-control-name='reshare_instant']";
    }

    /// <summary>
    /// Comment section selectors.
    /// Uses SVG id and aria attributes for stability.
    /// </summary>
    public static class Comment
    {
        /// <summary>Comment button - identified by containing comment SVG icon.</summary>
        public const string Button = "button:has(svg[id='comment-small'])";

        /// <summary>Comment text input area (contenteditable div).</summary>
        public const string TextArea = "[contenteditable='true']";

        /// <summary>Alternative selector for comment text area using placeholder.</summary>
        public const string TextAreaAlt = "[data-placeholder*='comment' i]";

        /// <summary>Submit button - uses componentkey containing 'commentButtonSection'.</summary>
        public const string SubmitButton = "button[componentkey*='commentButtonSection']";

        /// <summary>Container for all comments on a post.</summary>
        public const string ListContainer = "[role='list']";

        /// <summary>Individual comment item.</summary>
        public const string Item = "[role='listitem']";

        /// <summary>Comment item content - legacy selector still used for action execution.</summary>
        public const string ItemContent = "span.comments-comment-item__main-content";

        /// <summary>Comment item author - legacy selector still used for action execution.</summary>
        public const string ItemAuthor = "span.comments-comment-meta__description-title";

        /// <summary>Reply button on a comment - legacy selector still used for action execution.</summary>
        public const string ReplyButton = "button.comments-comment-social-bar__reply-action-button--cr";

        /// <summary>Load more comments button - legacy selector still used for action execution.</summary>
        public const string LoadMoreButton = "button.comments-comments-list__load-more-comments-button--cr";

        /// <summary>Reply submit button - legacy selector still used for action execution.</summary>
        public const string ReplySubmitButton = "div.comments-comment-box--reply button.comments-comment-box__submit-button--cr";

        /// <summary>Legacy selectors for backwards compatibility.</summary>
        public const string ButtonLegacy = "button.comment-button";
        public const string TextAreaLegacy = "div.comments-comment-texteditor div.ql-editor[contenteditable='true']";
        public const string FormLegacy = "form.comments-comment-box__form";
        public const string SubmitButtonLegacy = "button.comments-comment-box__submit-button--cr";
        public const string ListContainerLegacy = "div.comments-comments-list";
        public const string ItemLegacy = "article.comments-comment-entity";
        public const string ItemContentLegacy = "span.comments-comment-item__main-content";
        public const string ItemAuthorLegacy = "span.comments-comment-meta__description-title";
        public const string ReactionButtonLegacy = "button.comments-comment-social-bar__reactions-count--cr";
        public const string ReplyButtonLegacy = "button.comments-comment-social-bar__reply-action-button--cr";
        public const string LoadMoreButtonLegacy = "button.comments-comments-list__load-more-comments-button--cr";
        public const string ReplyBoxLegacy = "div.comments-comment-box--reply";
        public const string ReplyTextAreaLegacy = "div.comments-comment-box--reply div.ql-editor[contenteditable='true']";
        public const string ReplySubmitButtonLegacy = "div.comments-comment-box--reply button.comments-comment-box__submit-button--cr";
    }

    /// <summary>
    /// Modal/Dialog selectors for share with comment.
    /// Uses role attributes for stability.
    /// </summary>
    public static class Modal
    {
        /// <summary>Generic modal container using role.</summary>
        public const string Container = "[role='dialog']";

        /// <summary>Modal dismiss button using aria-label.</summary>
        public const string DismissButton = "button[aria-label*='Close'], button[aria-label*='Dismiss']";

        /// <summary>Share modal text editor.</summary>
        public const string ShareTextEditor = "[role='dialog'] [contenteditable='true']";

        /// <summary>Share modal post button.</summary>
        public const string SharePostButton = "[role='dialog'] button[aria-label*='Post']";

        /// <summary>Alternative share/post button - legacy selector still used for action execution.</summary>
        public const string SharePostButtonAlt = "button.share-actions__primary-action";

        /// <summary>Legacy selectors for backwards compatibility.</summary>
        public const string ContainerLegacy = "div.artdeco-modal";
        public const string OverlayLegacy = "div.artdeco-modal-overlay";
        public const string DismissButtonLegacy = "button.artdeco-modal__dismiss";
        public const string ShareTextEditorLegacy = "div.share-box-v2__modal div.ql-editor";
        public const string SharePostButtonLegacy = "button.share-box-v2__post-button";
        public const string SharePostButtonAltLegacy = "button.share-actions__primary-action";
    }

    /// <summary>
    /// Social actions bar selectors (common to all posts).
    /// </summary>
    public static class SocialBar
    {
        /// <summary>Social actions container - contains Like, Comment, Repost, Send buttons.</summary>
        public const string Container = "hr[role='presentation'] + div";

        /// <summary>All action buttons in the bar.</summary>
        public const string ActionButtons = "button";

        /// <summary>Legacy selectors for backwards compatibility.</summary>
        public const string ContainerLegacy = "div.social-details-social-activity";
        public const string ActionButtonsLegacy = "button.social-actions-button";
    }

    /// <summary>
    /// Post metrics selectors (likes, comments counts).
    /// Uses text content matching for stability.
    /// </summary>
    public static class Metrics
    {
        /// <summary>Reactions count - look for "X reactions" text pattern.</summary>
        public const string ReactionsLink = "a:has(span._4c50b7df)";

        /// <summary>Comments count - look for button/div with "X comments" pattern.</summary>
        public const string CommentsButton = "[role='button']:has(span._4c50b7df)";

        /// <summary>Legacy selectors for backwards compatibility.</summary>
        public const string ReactionsContainerLegacy = "li.social-details-social-counts__reactions";
        public const string ReactionsCountNumberLegacy = "span.social-details-social-counts__social-proof-fallback-number";
        public const string ReactionsButtonLegacy = "button[data-reaction-details]";
        public const string CommentsCountContainerLegacy = "li.social-details-social-counts__comments";
        public const string CommentsCountButtonLegacy = "li.social-details-social-counts__comments button";
    }
}
