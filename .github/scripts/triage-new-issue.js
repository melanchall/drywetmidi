// Checks a newly opened issue: adds the 'unity' label for Unity-related bug reports
// and asks for missing information (adding the 'needs_info' label) when the report
// lacks a valid library version or both a code sample and attached files.

const SUPPORT_ARTICLE_URL = 'https://melanchall.github.io/drywetmidi/articles/dev/Support.html';
const CHECK_COMMENT_MARKER = '<!-- new-issue-check -->';
const NO_RESPONSE = '_No response_';

const NEEDS_INFO_LABEL = 'needs_info';
const UNITY_LABEL = 'unity';

const VERSION_SECTION = 'DryWetMIDI version';
const PACKAGE_SECTION = 'Package';
const UNITY_VERSION_SECTION = 'Unity version';
const FEATURE_REQUEST_SECTION = 'Use case';
const QUESTION_SECTION = 'Acknowledgement';

const MAINTAINER_ASSOCIATIONS = ['OWNER', 'MEMBER', 'COLLABORATOR'];

const VERSION_REGEX = /(^|[^\w.])v?\d+\.\d+(\.\d+)?(-[0-9A-Za-z]+(\.[0-9A-Za-z]+)*)?(?=$|[\s,;:!?)\]'"`]|\.(\s|$))/;
const CODE_BLOCK_REGEX = /```|~~~/;
const ATTACHED_FILE_REGEX = /github\.com\/(user-attachments\/files|[^/\s]+\/[^/\s]+\/files)\/|https?:\/\/\S+\.(mid|midi|kar|rmi|smf|zip|7z|rar)\b/i;

function parseFormSections(body) {
    const sections = {};
    const parts = body.split(/^### +(.+?) *$/m);

    for (let i = 1; i < parts.length; i += 2) {
        const value = parts[i + 1].trim();
        sections[parts[i]] = value === NO_RESPONSE ? '' : value;
    }

    return sections;
}

function getMissingInformation(body, sections) {
    const missingInformation = [];

    const versionText = VERSION_SECTION in sections ? sections[VERSION_SECTION] : body;
    if (!VERSION_REGEX.test(versionText))
        missingInformation.push('**library version** – please specify the exact version of DryWetMIDI you use (for example, `9.0.0`);');

    if (!CODE_BLOCK_REGEX.test(body) && !ATTACHED_FILE_REGEX.test(body))
        missingInformation.push('**code sample or MIDI files** – please provide a minimal code sample reproducing the problem (as text in a code block, not as a screenshot) and/or attach MIDI files the problem is related to.');

    return missingInformation;
}

function isUnityRelated(sections) {
    return (sections[UNITY_VERSION_SECTION] ?? '') !== '' ||
        (sections[PACKAGE_SECTION] ?? '').startsWith('Unity asset');
}

function buildCheckComment(missingInformation) {
    return [
        CHECK_COMMENT_MARKER,
        'Thanks for the report! It seems some information required to investigate the problem is missing:',
        '',
        ...missingInformation.map(item => `* ${item}`),
        '',
        `Please add the missing information in a comment below. Please read the [Support](${SUPPORT_ARTICLE_URL}) article to learn what makes a good issue.`,
        '',
        'Issues waiting for information are closed if there is no reply within 30 days.',
    ].join('\n');
}

module.exports = async ({ github, context, core }) => {
    const issue = context.payload.issue;
    const body = issue.body ?? '';
    const sections = parseFormSections(body);

    if (issue.user.type === 'Bot') {
        core.info('Issue is opened by a bot, skipping.');
        return;
    }

    if (FEATURE_REQUEST_SECTION in sections || QUESTION_SECTION in sections) {
        core.info('Issue is a feature request or a question, skipping.');
        return;
    }

    const labels = [];

    if (isUnityRelated(sections))
        labels.push(UNITY_LABEL);

    const isMaintainer = MAINTAINER_ASSOCIATIONS.includes(issue.author_association);
    const missingInformation = isMaintainer ? [] : getMissingInformation(body, sections);

    if (missingInformation.length > 0) {
        labels.push(NEEDS_INFO_LABEL);

        await github.rest.issues.createComment({
            ...context.repo,
            issue_number: issue.number,
            body: buildCheckComment(missingInformation),
        });

        core.info(`Requested missing information: ${missingInformation.length} item(s).`);
    }

    if (labels.length > 0) {
        await github.rest.issues.addLabels({
            ...context.repo,
            issue_number: issue.number,
            labels,
        });

        core.info(`Added labels: ${labels.join(', ')}.`);
    }
};

module.exports.parseFormSections = parseFormSections;
module.exports.getMissingInformation = getMissingInformation;
module.exports.isUnityRelated = isUnityRelated;
