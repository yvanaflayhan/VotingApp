// Shared helpers for every page (loaded once, by the layout).
// Use them as App.esc(...), App.post(...), App.showMessage(...)

const App = (() => {

    //Safety
    // Turns text into safe HTML. Use it on EVERY value that comes from a user.
    const esc = value => String(value ?? '').replace(/[&<>"']/g,
        c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

    // The anti-forgery token that Razor writes in the page with @Html.AntiForgeryToken()
    const token = () => $('input[name="__RequestVerificationToken"]').first().val();

    //Server calls
    // POST to an action. Always returns an object like { success, message }.
    async function post(url, data) {
        try {
            const response = await fetch(url, {
                method: 'POST',
                headers: {
                    'RequestVerificationToken': token(),
                    'Content-Type': 'application/x-www-form-urlencoded'
                },
                body: new URLSearchParams(data)
            });
            return await response.json();
        } catch {
            return { success: false, message: 'Something went wrong. Please try again.' };
        }
    }

    //Messages
    let messageTimer;

    // Shows the green or red box (<div id="msg">) for 4 seconds
    function showMessage(text, ok = true) {
        const box = $('#msg');
        box.removeClass('d-none alert-success alert-danger')
            .addClass(ok ? 'alert-success' : 'alert-danger')
            .text(text);

        clearTimeout(messageTimer);
        messageTimer = setTimeout(() => box.addClass('d-none'), 4000);
    }

    //Text and dates
    const pad = n => String(n).padStart(2, '0');
    const firstLetter = text => String(text || '?').charAt(0).toUpperCase();

    // The server sends UTC dates. These show them in the visitor's own time zone.
    const formatDate = date => new Date(date).toLocaleDateString([], { dateStyle: 'medium' });
    const formatDateTime = date => new Date(date).toLocaleString([], { dateStyle: 'medium', timeStyle: 'short' });

    // A Date as the value of an <input type="datetime-local">
    const toLocalInput = d =>
        `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;


    //Badges
    const STATUS_STYLE = {
        Open: 'bg-success-subtle text-success',
        Upcoming: 'bg-warning-subtle text-warning-emphasis',
        Closed: 'bg-secondary-subtle text-secondary'
    };

    const statusBadge = status =>
        `<span class="badge ${STATUS_STYLE[status] || STATUS_STYLE.Closed} rounded-pill px-3">${esc(status)}</span>`;


    //Photos
    const MAX_IMAGE_BYTES = 2 * 1024 * 1024;

    // Convenience check before uploading (the server checks again). Clears the input if too big.
    function checkImageSize(input) {
        const file = input.files[0];
        if (file && file.size > MAX_IMAGE_BYTES) {
            alert('The photo must be 2 MB or smaller.');
            input.value = '';
            return false;
        }
        return true;
    }

    //DataTables

    const TABLE_DOM = 'rt<"d-flex justify-content-between align-items-center flex-wrap gap-2 p-3"ip>';

    // For a column: draw the cell only when it is displayed. renderer(row, value) returns HTML.
    const display = renderer => (value, type, row) => type === 'display' ? renderer(row, value) : value;

    // The settings that every table of the app shares (server-side, no sorting, Previous/Next)
    function createTable(selector, { url, pageLength, columns, extraData, onData, drawCallback, dom, language }) {
        // Fires every time the server answers (before the rows are drawn)
        if (onData)
            $(selector).on('xhr.dt', (e, settings, json) => json && onData(json));

        const table = $(selector).DataTable({
            serverSide: true,
            processing: false,
            pageLength,
            lengthChange: false,
            autoWidth: false,
            pagingType: 'simple',
            ordering: false,
            dom: dom ?? TABLE_DOM,
            language: {
                zeroRecords: 'Nothing found.',
                info: 'Showing _START_ to _END_ of _TOTAL_',
                infoEmpty: 'Nothing to show',
                paginate: { previous: 'Previous', next: 'Next' },
                ...language
            },
            ajax: {
                url,
                type: 'POST',
                headers: { 'RequestVerificationToken': token() },
                data: d => ({
                    draw: d.draw,
                    start: d.start,
                    length: d.length,
                    search: $('#txtSearch').val(),
                    ...(extraData ? extraData() : {})
                }),
                error: xhr => showMessage(`Could not load the data (error ${xhr.status}).`, false)
            },
            columns,
            drawCallback
        });

        // The Search button and the Enter key reload the table, back to page 1
        $('#btnSearch').on('click', () => table.ajax.reload());
        $('#txtSearch').on('keydown', e => { if (e.key === 'Enter') table.ajax.reload(); });

        return table;
    }

    //Deleting a poll (the admin table and the user cards share it)

    // A delete button carries its data: class="poll-delete" data-id data-title data-votes
    function initPollDelete(tableSelector, table, deleteUrl) {
        const modal = new bootstrap.Modal(document.getElementById('deleteModal'));
        let pending = null;

        // The rows are drawn by AJAX, so the click listener is on the table
        $(tableSelector).on('click', '.poll-delete', function () {
            pending = { id: this.dataset.id, title: this.dataset.title, votes: Number(this.dataset.votes) };

            $('#dTitle').text(pending.title);
            $('#dNote').text(pending.votes > 0
                ? `This will also delete its ${pending.votes} vote(s) and its photos. This cannot be undone.`
                : 'This cannot be undone.');
            modal.show();
        });

        $('#dConfirm').on('click', async function () {
            const button = this;
            button.disabled = true;

            const result = await post(deleteUrl, { id: pending.id });

            modal.hide();
            showMessage(result.message, result.success);
            table.ajax.reload(null, false);      // refresh, staying on the same page
            button.disabled = false;
        });
    }

    // ---------- Icons and action buttons ----------

    const ICONS = {
        edit: '<svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M17 3a2.828 2.828 0 1 1 4 4L7.5 20.5 2 22l1.5-5.5L17 3z"/></svg>',
        trash: '<svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polyline points="3 6 5 6 21 6"/><path d="M19 6l-1 14a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2L5 6"/><path d="M10 11v6M14 11v6"/><path d="M9 6V4a1 1 0 0 1 1-1h4a1 1 0 0 1 1 1v2"/></svg>'
    };

    // Edit and Delete as small round icon buttons. Nothing is drawn when the visitor can do neither.
    function pollActions(poll, editUrl, { canEdit, canDelete }) {
        if (!canEdit && !canDelete) return '';

        const id = Number(poll.id);
        const edit = canEdit
            ? `<a class="icon-btn" href="${editUrl}/${id}" title="Edit" aria-label="Edit">${ICONS.edit}</a>` : '';
        const remove = canDelete
            ? `<button type="button" class="icon-btn danger poll-delete" title="Delete" aria-label="Delete"
                       data-id="${id}" data-title="${esc(poll.title)}" data-votes="${Number(poll.votes)}">${ICONS.trash}</button>` : '';

        return `<div class="icon-actions">${edit}${remove}</div>`;
    }

    //Animation

    // The bars start at 0 and grow to their value. Call it after the cards are drawn.
    function growBars(scope) {
        requestAnimationFrame(() => requestAnimationFrame(() =>
            scope.querySelectorAll('.progress-bar[data-w]').forEach(bar => bar.style.width = bar.dataset.w + '%')));
    }

    //Time left, short ("3d 4h left")
    function timeLeft(endDate) {
        const ms = new Date(endDate) - Date.now();
        if (ms <= 0) return 'Ended';
        const min = Math.floor(ms / 60000);
        const hours = Math.floor(min / 60);
        const days = Math.floor(hours / 24);
        if (days >= 1) return `${days}d ${hours % 24}h left`;
        if (hours >= 1) return `${hours}h ${min % 60}m left`;
        return `${Math.max(min, 1)}m left`;
    }

    //The vote popup (the cards and the poll page share it)
    // open(poll) needs: poll.id, poll.title, poll.options [{ id, text, imageUrl }]
    // onVoted(poll, result) runs after the server saved the vote.
    function initVoteModal(voteUrl, onVoted) {
        const modal = new bootstrap.Modal(document.getElementById('voteModal'));
        let current = null;

        // With photos (Awards): a grid of photo tiles. Without photos: a simple list.
        function optionHtml(option, index, withPhotos) {
            const picture = !withPhotos ? ''
                : option.imageUrl
                    ? `<img class="vote-pic" src="${esc(option.imageUrl)}" alt="" />`
                    : `<div class="vote-pic vote-pic-ph">${esc(firstLetter(option.text))}</div>`;

            return `<label class="vote-choice ${withPhotos ? 'with-pic' : ''}" style="--i:${index}">
                <input type="radio" name="choice" value="${Number(option.id)}" />
                <span>${picture}${esc(option.text)}</span>
            </label>`;
        }

        $('#vOptions').on('change', 'input', function () {
            const option = current.options.find(o => o.id === Number(this.value));
            $('#vNote').empty().append('Vote for ', $('<strong>').text(option.text), '? A vote cannot be changed.');
            $('#vConfirm').prop('disabled', false);
        });

        $('#vConfirm').on('click', async function () {
            const chosen = document.querySelector('#vOptions input:checked');
            if (!current || !chosen) return;

            const button = this;
            button.disabled = true;
            $('#vError').addClass('d-none');

            const result = await post(voteUrl, { pollId: current.id, choiceId: chosen.value });

            if (!result.success) {
                $('#vError').text(result.message).removeClass('d-none');
                button.disabled = false;
                return;
            }

            modal.hide();
            onVoted(current, result);
        });

        return {
            open(poll) {
                current = poll;
                const withPhotos = poll.options.some(o => o.imageUrl);

                $('#vTitle').text(poll.title);
                $('#vNote').text('Only one vote is possible in this poll. Choose carefully: it cannot be changed.');
                $('#vError').addClass('d-none');
                $('#vConfirm').prop('disabled', true);
                $('#vOptions')
                    .toggleClass('vote-grid', withPhotos)
                    .html(poll.options.map((o, i) => optionHtml(o, i, withPhotos)).join(''));

                modal.show();
            }
        };
    }

    return {
        esc, token, post, showMessage,
        firstLetter, formatDate, formatDateTime, toLocalInput,
        statusBadge, checkImageSize, growBars,
        display, createTable, initPollDelete, pollActions, timeLeft, initVoteModal
    };
})();
