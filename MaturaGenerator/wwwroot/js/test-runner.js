document.addEventListener('DOMContentLoaded', () => {
    const header = document.getElementById('testHeader');
    if (!header) return;

    const scoreEl = document.getElementById('testScore');
    const answeredEl = document.getElementById('testAnswered');
    const timerEl = document.getElementById('testTimer');
    const summaryEl = document.getElementById('testSummary');
    const totalProblems = parseInt(header.dataset.totalProblems || '0', 10);

    let remainingSeconds = parseInt(header.dataset.totalSeconds || '0', 10);
    let timerInterval = null;
    let testEnded = false;

    function formatTime(sec) {
        const clamped = Math.max(0, sec);
        const mins = Math.floor(clamped / 60);
        const secs = clamped % 60;
        return `${String(mins).padStart(2, '0')}:${String(secs).padStart(2, '0')}`;
    }

    function lockAllForms() {
        document.querySelectorAll('.test-problem-form').forEach(form => {
            form.querySelectorAll('input, button').forEach(el => {
                el.disabled = true;
            });
        });
    }

    function showSummary(message, alertClass) {
        if (!summaryEl) return;
        summaryEl.className = `alert ${alertClass} shadow-sm mb-4`;
        summaryEl.textContent = message;
    }

    if (timerEl) {
        timerEl.textContent = formatTime(remainingSeconds);
        timerInterval = setInterval(() => {
            if (testEnded) return;
            remainingSeconds--;
            timerEl.textContent = formatTime(remainingSeconds);

            if (remainingSeconds <= 60) {
                timerEl.classList.remove('text-dark');
                timerEl.classList.add('text-danger');
            }

            if (remainingSeconds <= 0) {
                clearInterval(timerInterval);
                testEnded = true;
                lockAllForms();
                showSummary(
                    `Времето изтече! Краен резултат: ${scoreEl?.textContent ?? '0'} от ${totalProblems} точки.`,
                    'alert-warning'
                );
            }
        }, 1000);
    }

    document.querySelectorAll('.test-slider').forEach(slider => {
        const targetSelector = slider.dataset.target;
        const target = targetSelector ? document.querySelector(targetSelector) : null;
        if (!target) return;

        slider.addEventListener('input', () => {
            target.textContent = slider.value;
        });
    });

    document.querySelectorAll('.test-problem-form').forEach(form => {
        form.addEventListener('submit', async (e) => {
            e.preventDefault();
            if (testEnded) return;

            const idx = form.dataset.problemIndex;
            const card = document.getElementById(`problemCard_${idx}`);
            const resultBox = form.querySelector('.test-problem-result');
            const controls = form.querySelectorAll('input, button');

            const formData = new FormData(form);
            controls.forEach(el => { el.disabled = true; });

            try {
                const response = await fetch(form.action, {
                    method: 'POST',
                    body: formData
                });

                if (!response.ok) {
                    throw new Error(`HTTP ${response.status}`);
                }

                const data = await response.json();

                if (scoreEl && typeof data.score === 'number') {
                    scoreEl.textContent = data.score;
                }
                if (answeredEl && typeof data.answeredCount === 'number') {
                    answeredEl.textContent = data.answeredCount;
                }

                if (data.timeExpired) {
                    testEnded = true;
                    if (timerInterval) clearInterval(timerInterval);
                    lockAllForms();
                    showSummary(
                        `Времето изтече! Краен резултат: ${data.score} от ${data.totalProblems} точки.`,
                        'alert-warning'
                    );
                    return;
                }

                if (!data.success) {
                    if (resultBox) {
                        resultBox.innerHTML = `<div class="alert alert-danger py-2 px-3 mb-0 small">${data.message}</div>`;
                    }
                    controls.forEach(el => { el.disabled = false; });
                    return;
                }

                if (card) {
                    card.classList.add('border', data.isCorrect ? 'border-success' : 'border-danger');
                }

                if (resultBox) {
                    const alertClass = data.isCorrect ? 'alert-success' : 'alert-danger';
                    resultBox.innerHTML = `<div class="alert ${alertClass} py-2 px-3 mb-0 small">${data.message}</div>`;
                }

                if (data.isCompleted) {
                    testEnded = true;
                    if (timerInterval) clearInterval(timerInterval);
                    showSummary(
                        `Тестът е завършен! Резултат: ${data.score} от ${data.totalProblems} точки за ${formatTime(data.elapsedSeconds)}.`,
                        'alert-success'
                    );
                }
            } catch {
                if (resultBox) {
                    resultBox.innerHTML = '<div class="alert alert-danger py-2 px-3 mb-0 small">Грешка при проверка на отговора. Опитайте отново.</div>';
                }
                controls.forEach(el => { el.disabled = false; });
            }
        });
    });
});
