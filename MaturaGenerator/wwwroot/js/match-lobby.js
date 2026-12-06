document.addEventListener('DOMContentLoaded', async () => {
    const statusEl = document.getElementById('lobbyStatus');
    const countdownEl = document.getElementById('botWaitSeconds');
    const errorEl = document.getElementById('lobbyError');
    const spinnerEl = document.getElementById('lobbySpinner');
    const cancelBtn = document.getElementById('cancelQueueBtn');

    let waitSeconds = 8;
    let countdownInterval = null;

    const connection = new signalR.HubConnectionBuilder()
        .withUrl('/matchHub')
        .withAutomaticReconnect()
        .build();

    connection.on('MatchFound', (matchId) => {
        if (countdownInterval) clearInterval(countdownInterval);
        if (statusEl) statusEl.textContent = 'Противникът е намерен! Зареждане на теста...';
        window.location.href = `/Match/Arena/${matchId}`;
    });

    connection.on('MatchError', (message) => {
        if (countdownInterval) clearInterval(countdownInterval);
        if (spinnerEl) spinnerEl.classList.add('d-none');
        if (errorEl) {
            errorEl.textContent = message;
            errorEl.classList.remove('d-none');
        }
    });

    if (cancelBtn) {
        cancelBtn.addEventListener('click', async () => {
            try {
                await connection.invoke('LeaveQueue');
            } catch {
                // Ignore if already disconnected
            }
        });
    }

    try {
        await connection.start();
        if (statusEl) statusEl.textContent = 'Търсене на противник...';
        await connection.invoke('JoinQueue');

        countdownInterval = setInterval(() => {
            waitSeconds = Math.max(0, waitSeconds - 1);
            if (countdownEl) countdownEl.textContent = waitSeconds;
            if (waitSeconds <= 0) {
                clearInterval(countdownInterval);
                if (statusEl) statusEl.textContent = 'Свързване с бот...';
            }
        }, 1000);
    } catch {
        if (spinnerEl) spinnerEl.classList.add('d-none');
        if (errorEl) {
            errorEl.textContent = 'Неуспешно свързване със сървъра за дуели.';
            errorEl.classList.remove('d-none');
        }
    }
});
