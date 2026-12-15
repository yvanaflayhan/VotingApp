// The poll page: local dates, the countdown, and the vote popup.
(() => {
    const cfg = window.PollDetails;
    if (!cfg) return;

    // Dates arrive in UTC and are shown in the visitor's time zone
    document.querySelectorAll('[data-date]').forEach(el => el.textContent = App.formatDateTime(el.dataset.date));

    // Countdown
    const box = document.getElementById('countdown');
    if (box) {
        const status = box.dataset.status;

        const tick = () => {
            if (status === 'Closed') { box.textContent = 'Ended'; return true; }

            const target = new Date(status === 'Upcoming' ? box.dataset.start : box.dataset.end);
            let s = Math.floor((target - Date.now()) / 1000);
            if (s <= 0) { box.textContent = status === 'Upcoming' ? 'Starting...' : 'Ended'; return true; }

            const d = Math.floor(s / 86400); s %= 86400;
            const h = Math.floor(s / 3600); s %= 3600;
            const m = Math.floor(s / 60);
            box.textContent = `${d ? d + 'd ' : ''}${d || h ? h + 'h ' : ''}${m}m ${s % 60}s`;
            return false;
        };

        if (!tick()) {
            const timer = setInterval(() => { if (tick()) clearInterval(timer); }, 1000);
        }
    }

    // The vote popup (shared code in site.js). After the vote, the page reloads to show the gray button.
    const open = document.getElementById('openVote');
    if (open) {
        const voteBox = App.initVoteModal(cfg.voteUrl, () => location.reload());
        open.addEventListener('click', () => voteBox.open(cfg));
    }
})();