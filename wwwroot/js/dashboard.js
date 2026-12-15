// The admin dashboard: draws the four charts with Chart.js.
// The numbers come from the server in window.DashboardPage (see Admin.cshtml).
(() => {
    const cfg = window.DashboardPage;
    if (!cfg || !window.Chart) return;

    const PRIMARY = '#5b5bd6';
    const PRIMARY_SOFT = 'rgba(91, 91, 214, 0.15)';
    const GRID = '#eef0f4';

    // The charts use the same font and a soft grey text as the site
    Chart.defaults.font.family = getComputedStyle(document.body).fontFamily;
    Chart.defaults.color = '#6b7280';

    const shorten = (text, max) => (text.length > max ? text.slice(0, max - 1) + '…' : text);
    const hasData = series => series.values.some(v => v > 0);

    // Draws one chart in a canvas, or a small message when there is nothing to show
    function draw(canvasId, series, build) {
        const canvas = document.getElementById(canvasId);
        if (!canvas) return;

        if (!hasData(series)) {
            canvas.parentElement.innerHTML = '<p class="dash-empty">No data yet.</p>';
            return;
        }

        new Chart(canvas, build(series));
    }

    //Chart types

    // A line with a soft area under it
    const line = (label, pointRadius) => series => ({
        type: 'line',
        data: {
            labels: series.labels,
            datasets: [{
                label,
                data: series.values,
                borderColor: PRIMARY,
                backgroundColor: PRIMARY_SOFT,
                fill: true,
                tension: 0.35,
                pointRadius,
                pointHoverRadius: 5
            }]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            plugins: { legend: { display: false } },
            scales: {
                x: { grid: { display: false }, ticks: { maxTicksLimit: 8 } },
                y: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: GRID } }
            }
        }
    });

    // Bars: horizontal for long names (polls), vertical for short names (users)
    const bars = (label, horizontal) => series => {
        // Long names are cut on the axis only. The tooltip still shows the full name.
        const names = {
            grid: { display: false },
            ticks: { callback() { return shorten(this.getLabelForValue(arguments[0]), 26); } }
        };
        const numbers = { beginAtZero: true, ticks: { precision: 0 }, grid: { color: GRID } };

        return {
            type: 'bar',
            data: {
                labels: series.labels,
                datasets: [{
                    label,
                    data: series.values,
                    backgroundColor: PRIMARY,
                    borderRadius: 8,
                    maxBarThickness: 28
                }]
            },
            options: {
                indexAxis: horizontal ? 'y' : 'x',
                responsive: true,
                maintainAspectRatio: false,
                plugins: { legend: { display: false } },
                scales: horizontal ? { x: numbers, y: names } : { x: names, y: numbers }
            }
        };
    };

    //The four charts

    draw('chartVotesPerDay', cfg.votesPerDay, line('Votes', 0));
    draw('chartTopPolls', cfg.topPolls, bars('Votes', true));
    draw('chartTopVoters', cfg.topVoters, bars('Votes', false));
    draw('chartNewUsers', cfg.newUsers, line('New users', 4));
    draw('chartMyActivity', cfg.myActivity, line('My votes', 0));
})();