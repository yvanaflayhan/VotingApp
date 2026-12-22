// Admin page: who changed their password, and when (newest first).
(() => {
    const { esc, formatDateTime, firstLetter, display } = App;
    const cfg = window.ChangesPage;

    const SOURCES = { Profile: 'Changed in profile', ForgotPassword: 'Forgot password' };

    function userCell(row) {
        const name = row.fullName || row.userName;
        const avatar = row.profileImagePath
            ? `<img class="avatar me-3" src="${esc(row.profileImagePath)}" alt="" />`
            : `<span class="avatar me-3">${esc(firstLetter(name))}</span>`;

        return `<div class="d-flex align-items-center">
            ${avatar}
            <div>
                <div class="fw-semibold"><a class="row-link" href="${cfg.urls.profile}/${Number(row.userId)}">${esc(name)}</a></div>
                <div class="text-muted small">${esc(row.email)}</div>
            </div>
        </div>`;
    }

    App.createTable('#changesTable', {
        url: cfg.urls.list,
        pageLength: 20,
        language: { emptyTable: 'No password changes yet.', zeroRecords: 'No users found.', infoEmpty: 'No changes' },
        onData: json => $('#totalChip').text(`${json.recordsTotal} changes`),
        columns: [
            { title: 'User', data: 'userName', width: '45%', render: display(userCell) },
            {
                title: 'How', data: 'source', width: '25%', className: 'd-none d-md-table-cell text-muted',
                render: display(r => esc(SOURCES[r.source] || r.source))
            },
            {
                title: 'When', data: 'changedAt', width: '30%', className: 'text-end',
                render: display(r => esc(formatDateTime(r.changedAt)))
            }
        ]
    });
})();