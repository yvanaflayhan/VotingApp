// The polls page for users and guests: one card per row, loaded with DataTables (server-side).
(() => {
    const { esc, statusBadge, formatDate, formatDateTime, firstLetter, display, pollActions, growBars, timeLeft } = App;
    const cfg = window.PollsPage;

    const PAGE_SIZE = 4;
    const MAX_OPTIONS_SHOWN = 6;     // options drawn on a card
    const FADE_AFTER = 3;            // with more options than this, the list fades out
    const CARDS_DOM = 'rt<"d-flex justify-content-between align-items-center flex-wrap gap-2 mt-4"ip>';

    const polls = {};                // poll id -> poll data, so a card can redraw itself

    //Pieces of a card

    const note = html => `<div class="poll-note">${html}</div>`;

    function optionHtml(poll, option) {
        const isMine = option.id === poll.myChoiceId;
        const photo = option.imageUrl
            ? `<img class="opt-thumb" src="${esc(option.imageUrl)}" alt="" loading="lazy" />` : '';
        const yourVote = isMine
            ? ' <span class="badge bg-primary-subtle text-primary rounded-pill ms-1">Your vote</span>' : '';

        return `<div class="opt-line ${isMine ? 'mine' : ''}">
            <div class="opt-top">
                <span class="opt-name">${photo}<span class="opt-text">${esc(option.text)}</span>${yourVote}</span>
            </div>
        </div>`;
    }

    // Your own vote goes first, so the fade can never hide it
    function sortedOptions(poll) {
        const mine = poll.options.find(o => o.id === poll.myChoiceId);
        return mine ? [mine, ...poll.options.filter(o => o !== mine)] : poll.options;
    }

    function optionsHtml(poll) {
        const options = sortedOptions(poll);
        const lines = options.slice(0, MAX_OPTIONS_SHOWN).map(o => optionHtml(poll, o)).join('');
        return `<div class="poll-options ${options.length > FADE_AFTER ? 'fade-out' : ''}">${lines}</div>`;
    }

    // The bottom right of the card: a button or a short note, depending on the situation
    function actionHtml(poll) {
        if (!poll.options.length) return note('No options yet');
        if (poll.myChoiceId != null) return '<button type="button" class="btn btn-secondary rounded-pill px-4" disabled>&#10003; Voted</button>';
        if (poll.status === 'Closed') return note('This poll is closed');
        if (poll.status === 'Upcoming') return note(`Starts ${esc(formatDateTime(poll.startDate))}`);
        if (!cfg.isAuth) return `<a class="btn btn-primary rounded-pill px-4" href="${cfg.urls.login}">Log in to vote</a>`;
        return '<button type="button" class="btn btn-primary rounded-pill px-4 vote-open">Vote</button>';
    }

    function cardHtml(poll) {
        const url = `${cfg.urls.details}/${Number(poll.id)}`;
        const photo = poll.imageUrl
            ? `<img src="${esc(poll.imageUrl)}" alt="" loading="lazy" />`
            : `<span>${esc(firstLetter(poll.title))}</span>`;

        return `<div class="poll-card" data-id="${Number(poll.id)}">
            <a class="poll-photo ${poll.imageUrl ? '' : 'ph'}" href="${url}">${photo}</a>
            <div class="poll-content">
                <div class="poll-head">
                    <h5 class="poll-title"><a href="${url}">${esc(poll.title)}</a></h5>
                    <div class="d-flex align-items-center gap-2 flex-shrink-0">
                        ${statusBadge(poll.status)}
                        ${pollActions(poll, cfg.urls.edit, { canEdit: poll.isMine, canDelete: poll.isMine })}
                    </div>
                </div>
                ${optionsHtml(poll)}
                <div class="poll-bottom">
                    <div class="poll-meta">
                        <span>${Number(poll.choices)} choices</span>
                        <span>Ends ${esc(formatDate(poll.endDate))}</span>
                        ${poll.status === 'Open' ? `<span>${esc(timeLeft(poll.endDate))}</span>` : ''}
                    </div>
                    <div class="poll-action">${actionHtml(poll)}</div>
                </div>
            </div>
        </div>`.trim();
    }

    // Draws one card again, without reloading the table
    function redrawCard(poll) {
        const old = document.querySelector(`.poll-card[data-id="${poll.id}"]`);
        if (!old) return;
        old.replaceWith($(cardHtml(poll))[0]);
    }

    //The table

    const table = App.createTable('#pollsTable', {
        url: cfg.urls.list,
        pageLength: PAGE_SIZE,
        dom: CARDS_DOM,
        extraData: () => ({
            type: cfg.type,
            mine: cfg.mine,
            waiting: !!cfg.waiting
        }),
        language: {
            emptyTable: cfg.mine ? 'You have not created any poll yet.' : 'No polls yet.',
            zeroRecords: 'No polls found.',
            infoEmpty: 'No polls'
        },
        onData: json => {
            json.data.forEach(p => polls[p.id] = p);
            $('#totalChip').text(`${json.recordsTotal} polls`);
        },
        columns: [{ title: '', data: 'id', render: display(cardHtml) }],     // one column: each row is a card
        drawCallback: () => growBars(document.getElementById('pollsTable'))
    });

    //The vote popup (shared code in site.js)

    const voteBox = App.initVoteModal(cfg.urls.vote, (poll, result) => {
        if (cfg.waiting) {
            table.ajax.reload(null, false);
            return;
        }

        // The server answers with the fresh options (without numbers): redraw only this card
        Object.assign(poll, { myChoiceId: result.myChoiceId, options: result.options });
        redrawCard(poll);
    });

    $('#pollsTable').on('click', '.vote-open', function () {
        voteBox.open(polls[this.closest('.poll-card').dataset.id]);
    });

    //Delete (only your own polls show the button)

    App.initPollDelete('#pollsTable', table, cfg.urls.remove);
})();