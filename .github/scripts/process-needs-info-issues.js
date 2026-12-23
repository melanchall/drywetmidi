// Reminds authors of issues labeled with 'needs_info' about requested information
// 7, 14 and 21 days after the request and closes such issues after 30 days without a reply.
// The request time is the time the label was added or the last comment of someone other
// than the issue author, whichever is later. If the author has replied after the request,
// the issue is waiting for the maintainer and is skipped.

const SUPPORT_ARTICLE_URL = 'https://melanchall.github.io/drywetmidi/articles/dev/Support.html';
const REMINDER_COMMENT_MARKER = '<!-- needs-info-reminder -->';
const NEEDS_INFO_LABEL = 'needs_info';

const REMINDER_DAYS = [7, 14, 21];
const CLOSE_DAYS = 30;
const MILLISECONDS_PER_DAY = 24 * 60 * 60 * 1000;

const IssueAction = Object.freeze({
    None: 'none',
    Remind: 'remind',
    Close: 'close',
});

function isBot(user) {
    return user?.type === 'Bot';
}

function getIssueAction(issue, timelineEvents, now) {
    const labeledEvents = timelineEvents.filter(event => event.event === 'labeled' && event.label?.name === NEEDS_INFO_LABEL);
    if (labeledEvents.length === 0)
        return { action: IssueAction.None };

    const labeledAt = new Date(labeledEvents[labeledEvents.length - 1].created_at);
    const commentEvents = timelineEvents.filter(event => event.event === 'commented' && new Date(event.created_at) > labeledAt);
    const humanComments = commentEvents.filter(event => !isBot(event.user));
    const lastHumanComment = humanComments[humanComments.length - 1];

    if (lastHumanComment?.user?.login === issue.user.login)
        return { action: IssueAction.None };

    const requestedAt = lastHumanComment ? new Date(lastHumanComment.created_at) : labeledAt;
    const elapsedDays = (now - requestedAt) / MILLISECONDS_PER_DAY;

    if (elapsedDays >= CLOSE_DAYS)
        return { action: IssueAction.Close };

    const reachedReminderDays = REMINDER_DAYS.filter(days => elapsedDays >= days);
    if (reachedReminderDays.length === 0)
        return { action: IssueAction.None };

    const lastReminderDays = reachedReminderDays[reachedReminderDays.length - 1];
    const lastReminderDueAt = new Date(requestedAt.getTime() + lastReminderDays * MILLISECONDS_PER_DAY);
    const isReminderPosted = commentEvents.some(event =>
        isBot(event.user) &&
        new Date(event.created_at) >= lastReminderDueAt &&
        (event.body ?? '').includes(REMINDER_COMMENT_MARKER));

    return isReminderPosted
        ? { action: IssueAction.None }
        : { action: IssueAction.Remind, daysLeft: Math.ceil(CLOSE_DAYS - elapsedDays) };
}

function buildReminderComment(issue, daysLeft) {
    return [
        REMINDER_COMMENT_MARKER,
        `@${issue.user.login}, this issue is waiting for the information you've been asked for. Please reply to the questions above.`,
        '',
        `The issue will be closed in ${daysLeft} days if there is no reply. Please read the [Support](${SUPPORT_ARTICLE_URL}) article to learn what makes a good issue.`,
    ].join('\n');
}

function buildCloseComment() {
    return [
        `Closing the issue since there was no reply within ${CLOSE_DAYS} days. If you can still provide the requested information, please add it in a comment and the issue can be reopened.`,
    ].join('\n');
}

module.exports = async ({ github, context, core }) => {
    const now = new Date();
    const issues = await github.paginate(github.rest.issues.listForRepo, {
        ...context.repo,
        state: 'open',
        labels: NEEDS_INFO_LABEL,
        per_page: 100,
    });

    for (const issue of issues) {
        if (issue.pull_request)
            continue;

        const timelineEvents = await github.paginate(github.rest.issues.listEventsForTimeline, {
            ...context.repo,
            issue_number: issue.number,
            per_page: 100,
        });
        const issueAction = getIssueAction(issue, timelineEvents, now);

        if (issueAction.action === IssueAction.Remind) {
            await github.rest.issues.createComment({
                ...context.repo,
                issue_number: issue.number,
                body: buildReminderComment(issue, issueAction.daysLeft),
            });

            core.info(`#${issue.number}: reminder posted.`);
        }
        else if (issueAction.action === IssueAction.Close) {
            await github.rest.issues.createComment({
                ...context.repo,
                issue_number: issue.number,
                body: buildCloseComment(),
            });

            await github.rest.issues.update({
                ...context.repo,
                issue_number: issue.number,
                state: 'closed',
                state_reason: 'not_planned',
            });

            core.info(`#${issue.number}: closed.`);
        }
        else {
            core.info(`#${issue.number}: no action required.`);
        }
    }
};

module.exports.IssueAction = IssueAction;
module.exports.getIssueAction = getIssueAction;
