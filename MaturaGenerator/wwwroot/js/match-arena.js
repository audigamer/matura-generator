document.addEventListener('DOMContentLoaded', async () => {
    const header = document.getElementById('arenaHeader');
    if (!header) return;

    const matchId = header.dataset.matchId;
    const currentUserId = header.dataset.currentUserId;
    const saveDraftUrl = header.dataset.saveDraftUrl;
    const checkUrl = header.dataset.checkUrl;
    const finishUrl = header.dataset.finishUrl;
    const totalProblems = parseInt(header.dataset.totalProblems || '0', 10);

    let remainingSeconds = parseInt(header.dataset.remainingSeconds || '0', 10);
    let graceSeconds = parseInt(header.dataset.graceSeconds || '0', 10);
    let graceActive = header.dataset.graceActive === 'true';
    let matchEnded = header.dataset.matchEnded === 'true';
    let iSubmitted = false;

    const myScoreEl = document.getElementById('myScore');
    const myAnsweredEl = document.getElementById('myAnswered');
    const oppScoreEl = document.getElementById('oppScore');
    const oppAnsweredEl = document.getElementById('oppAnswered');
    const timerEl = document.getElementById('arenaTimer');
    const finishBtn = document.getElementById('finishMatchBtn');
    const graceBanner = document.getElementById('graceBanner');
    const graceBannerText = document.getElementById('graceBannerText');
    const waitingBanner = document.getElementById('waitingOpponentBanner');
    const modalEl = document.getElementById('matchResultModal');
    const resultModal = modalEl ? new bootstrap.Modal(modalEl) : null;

    const answeredProblems = new Set();
    document.querySelectorAll('.test-problem-form').forEach(form => {
        const idx = parseInt(form.dataset.problemIndex || '-1', 10);
        if (form.querySelector('input:disabled') && idx >= 0) {
            answeredProblems.add(idx);
        }
    });

    function getAntiForgeryToken() {
        return document.querySelector('.test-problem-form input[name="__RequestVerificationToken"]')?.value || '';
    }

    function formatTime(sec) {
        const clamped = Math.max(0, sec);
        const mins = Math.floor(clamped / 60);
        const secs = clamped % 60;
        return `${String(mins).padStart(2, '0')}:${String(secs).padStart(2, '0')}`;
    }

    function computeBulgarianGrade(score, total) {
        const ratio = total > 0 ? score / total : 0;
        const grade = 2 + 4 * ratio;
        let bg = '#dc3545';
        let textColor = '#ffffff';

        if (grade >= 5.50) {
            bg = '#059669';
        } else if (grade >= 4.50) {
            bg = '#0284c7';
        } else if (grade >= 3.50) {
            bg = '#eab308';
            textColor = '#1e293b';
        } else if (grade >= 3.00) {
            bg = '#fd7e14';
        }

        return { text: grade.toFixed(2), bg, textColor };
    }

    function lockAllForms() {
        document.querySelectorAll('.test-problem-form').forEach(form => {
            form.querySelectorAll('input, button').forEach(el => {
                el.disabled = true;
            });
        });
        if (finishBtn) finishBtn.disabled = true;
    }

    function showMatchResultModal(payload) {
        if (!resultModal) return;

        const headerEl = document.getElementById('matchModalHeader');
        const titleEl = document.getElementById('matchModalTitle');
        const reasonEl = document.getElementById('matchModalReason');
        const myScoreModalEl = document.getElementById('matchModalMyScore');
        const oppScoreModalEl = document.getElementById('matchModalOppScore');
        const oppNameEl = document.getElementById('matchModalOppName');
        const gradeBadgeEl = document.getElementById('matchModalGradeBadge');

        const amPlayer1 = payload.player1Id === currentUserId;
        const myScore = amPlayer1 ? payload.player1Score : payload.player2Score;
        const oppScore = amPlayer1 ? payload.player2Score : payload.player1Score;
        const oppName = amPlayer1 ? payload.player2Name : payload.player1Name;

        if (myScoreEl) myScoreEl.textContent = myScore;
        if (oppScoreEl) oppScoreEl.textContent = oppScore;

        if (headerEl && titleEl) {
            if (payload.isDraw) {
                headerEl.className = 'modal-header text-white bg-primary';
                titleEl.textContent = 'Равенство — и двамата сте победители!';
            } else if (payload.winnerId === currentUserId) {
                headerEl.className = 'modal-header text-white bg-success';
                titleEl.textContent = 'Победа!';
            } else {
                headerEl.className = 'modal-header text-white bg-danger';
                titleEl.textContent = 'Загуба';
            }
        }

        if (reasonEl) {
            switch (payload.endReason) {
                case 1:
                    reasonEl.textContent = payload.winnerId === currentUserId
                        ? 'Постигна 100%, а противникът има грешка!'
                        : 'Противникът завърши с 100%, а ти допусна грешка.';
                    break;
                case 2:
                    reasonEl.textContent = 'Изтече 20-секундното добавено време.';
                    break;
                case 3:
                    reasonEl.textContent = 'Общото време за теста изтече.';
                    break;
                default:
                    reasonEl.textContent = 'И двамата играчи предадоха теста.';
                    break;
            }
        }

        if (myScoreModalEl) myScoreModalEl.textContent = `${myScore} / ${payload.totalQuestions}`;
        if (oppNameEl) oppNameEl.textContent = oppName;
        if (oppScoreModalEl) oppScoreModalEl.textContent = `${oppScore} / ${payload.totalQuestions}`;

        if (gradeBadgeEl) {
            const g = computeBulgarianGrade(myScore, payload.totalQuestions);
            gradeBadgeEl.textContent = g.text;
            gradeBadgeEl.style.backgroundColor = g.bg;
            gradeBadgeEl.style.color = g.textColor;
        }

        resultModal.show();
    }

    // SignalR setup
    const connection = new signalR.HubConnectionBuilder()
        .withUrl('/matchHub')
        .withAutomaticReconnect()
        .build();

    connection.on('OpponentProgress', (data) => {
        if (oppScoreEl) oppScoreEl.textContent = data.score;
        if (oppAnsweredEl) oppAnsweredEl.textContent = data.answeredCount;
    });

    connection.on('GracePeriodStarted', (data) => {
        graceActive = true;
        graceSeconds = data.seconds;
        if (graceBanner && graceBannerText) {
            graceBanner.classList.remove('d-none');
            if (data.finisherId === currentUserId) {
                graceBannerText.innerHTML = `Предаде с 100%! Противникът има <strong id="graceSeconds">${graceSeconds}</strong> сек. да завърши без грешка.`;
            } else {
                graceBannerText.innerHTML = `Противникът предаде с 100% верни отговори! Имаш <strong id="graceSeconds">${graceSeconds}</strong> сек. да завършиш без грешка!`;
            }
        }
    });

    connection.on('MatchEnded', (payload) => {
        matchEnded = true;
        lockAllForms();
        if (graceBanner) graceBanner.classList.add('d-none');
        if (waitingBanner) waitingBanner.classList.add('d-none');
        showMatchResultModal(payload);
    });

    try {
        await connection.start();
        await connection.invoke('JoinMatchGroup', matchId);
    } catch {
        // Fallback if SignalR fails
    }

    // Timers
    if (timerEl) {
        timerEl.textContent = formatTime(remainingSeconds);
        setInterval(() => {
            if (matchEnded) return;
            remainingSeconds = Math.max(0, remainingSeconds - 1);
            timerEl.textContent = formatTime(remainingSeconds);

            if (remainingSeconds <= 60) {
                timerEl.classList.remove('text-dark');
                timerEl.classList.add('text-danger');
            }

            if (graceActive) {
                graceSeconds = Math.max(0, graceSeconds - 1);
                const graceSecEl = document.getElementById('graceSeconds');
                if (graceSecEl) graceSecEl.textContent = graceSeconds;
            }
        }, 1000);
    }

    async function saveDraft(problemIndex, answerValue) {
        if (matchEnded || iSubmitted || !saveDraftUrl) return;
        const formData = new FormData();
        formData.append('__RequestVerificationToken', getAntiForgeryToken());
        formData.append('matchId', matchId);
        formData.append('problemIndex', problemIndex);
        formData.append('answer', answerValue);

        try {
            await fetch(saveDraftUrl, { method: 'POST', body: formData });
        } catch {
            // Silent fail
        }
    }

    function collectUngradedDrafts() {
        const drafts = [];
        document.querySelectorAll('.test-problem-form').forEach(form => {
            const idx = parseInt(form.dataset.problemIndex || '-1', 10);
            if (idx < 0 || answeredProblems.has(idx)) return;

            const slider = form.querySelector('.test-slider');
            if (slider && slider.dataset.touched === 'true') {
                drafts.push({ index: idx, value: slider.value });
                return;
            }

            const checkedRadio = form.querySelector('input[type="radio"]:checked');
            if (checkedRadio) {
                drafts.push({ index: idx, value: checkedRadio.value });
            }
        });
        return drafts;
    }

    async function submitFinish(timeExpired) {
        if (matchEnded || iSubmitted) return;
        iSubmitted = true;
        const drafts = collectUngradedDrafts();
        lockAllForms();

        const formData = new FormData();
        formData.append('__RequestVerificationToken', getAntiForgeryToken());
        formData.append('matchId', matchId);
        formData.append('timeExpired', timeExpired ? 'true' : 'false');
        drafts.forEach(d => {
            formData.append(`drafts[${d.index}]`, d.value);
        });

        try {
            const response = await fetch(finishUrl, { method: 'POST', body: formData });
            if (!response.ok) throw new Error(`HTTP ${response.status}`);
            const data = await response.json();

            if (data.success) {
                if (myScoreEl) myScoreEl.textContent = data.score;
                if (myAnsweredEl) myAnsweredEl.textContent = data.answeredCount;

                data.problems.forEach(p => {
                    answeredProblems.add(p.index);
                    const card = document.getElementById(`problemCard_${p.index}`);
                    const form = document.querySelector(`.test-problem-form[data-problem-index="${p.index}"]`);
                    const resultBox = form?.querySelector('.test-problem-result');

                    if (card && !card.classList.contains('border-success') && !card.classList.contains('border-danger')) {
                        if (p.isAnswered) {
                            card.classList.add('border', p.isCorrect ? 'border-success' : 'border-danger');
                            if (resultBox) {
                                const alertClass = p.isCorrect ? 'alert-success' : 'alert-danger';
                                const msg = p.isCorrect
                                    ? 'Верен отговор! (+1 точка)'
                                    : `Грешен отговор. Верният отговор е ${p.correctAnswer}.`;
                                resultBox.innerHTML = `<div class="alert ${alertClass} py-2 px-3 mb-0 small">${msg}</div>`;
                            }
                        } else if (resultBox && !resultBox.innerHTML.trim()) {
                            card.classList.add('border', 'border-secondary');
                            resultBox.innerHTML = `<div class="alert alert-secondary py-2 px-3 mb-0 small">Няма подаден отговор. Верният отговор е ${p.correctAnswer}.</div>`;
                        }
                    }
                });

                if (!matchEnded && waitingBanner) {
                    waitingBanner.classList.remove('d-none');
                }
            }
        } catch {
            // Silent
        }
    }

    if (finishBtn) {
        finishBtn.addEventListener('click', () => submitFinish(false));
    }

    document.querySelectorAll('.test-slider').forEach(slider => {
        const targetSelector = slider.dataset.target;
        const target = targetSelector ? document.querySelector(targetSelector) : null;

        slider.addEventListener('input', () => {
            slider.dataset.touched = 'true';
            if (target) target.textContent = slider.value;
        });

        slider.addEventListener('change', () => {
            slider.dataset.touched = 'true';
            const form = slider.closest('.test-problem-form');
            const idx = form?.dataset.problemIndex;
            if (idx !== undefined) saveDraft(idx, slider.value);
        });
    });

    document.querySelectorAll('.test-problem-form input[type="radio"]').forEach(radio => {
        radio.addEventListener('change', () => {
            const form = radio.closest('.test-problem-form');
            const idx = form?.dataset.problemIndex;
            if (idx !== undefined && radio.checked) saveDraft(idx, radio.value);
        });
    });

    document.querySelectorAll('.test-problem-form').forEach(form => {
        form.addEventListener('submit', async (e) => {
            e.preventDefault();
            if (matchEnded || iSubmitted) return;

            const idx = parseInt(form.dataset.problemIndex || '-1', 10);
            const card = document.getElementById(`problemCard_${idx}`);
            const resultBox = form.querySelector('.test-problem-result');
            const controls = form.querySelectorAll('input, button');

            const rawFormData = new FormData(form);
            const answerVal = rawFormData.get('answer');
            controls.forEach(el => { el.disabled = true; });

            const payload = new FormData();
            payload.append('__RequestVerificationToken', getAntiForgeryToken());
            payload.append('matchId', matchId);
            payload.append('problemIndex', idx);
            if (answerVal !== null) payload.append('answer', answerVal);

            try {
                const response = await fetch(checkUrl, { method: 'POST', body: payload });
                if (!response.ok) throw new Error(`HTTP ${response.status}`);

                const data = await response.json();
                if (!data.success) {
                    if (resultBox) {
                        resultBox.innerHTML = `<div class="alert alert-danger py-2 px-3 mb-0 small">${data.message}</div>`;
                    }
                    if (!data.timeExpired) {
                        controls.forEach(el => { el.disabled = false; });
                    }
                    return;
                }

                answeredProblems.add(idx);
                if (myScoreEl) myScoreEl.textContent = data.score;
                if (myAnsweredEl) myAnsweredEl.textContent = data.answeredCount;

                if (card) {
                    card.classList.remove('border-0');
                    card.classList.add('border', data.isCorrect ? 'border-success' : 'border-danger');
                }

                if (resultBox) {
                    const alertClass = data.isCorrect ? 'alert-success' : 'alert-danger';
                    resultBox.innerHTML = `<div class="alert ${alertClass} py-2 px-3 mb-0 small">${data.message}</div>`;
                }

                if (data.isCompleted) {
                    iSubmitted = true;
                    lockAllForms();
                    if (!matchEnded && waitingBanner) {
                        waitingBanner.classList.remove('d-none');
                    }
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
