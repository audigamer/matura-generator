document.addEventListener('DOMContentLoaded', () => {
    const header = document.getElementById('testHeader');
    if (!header) return;

    const sessionId = header.dataset.sessionId;
    const saveDraftUrl = header.dataset.saveDraftUrl;
    const finishUrl = header.dataset.finishUrl;
    const totalProblems = parseInt(header.dataset.totalProblems || '0', 10);
    const totalSeconds = parseInt(header.dataset.totalSeconds || '0', 10);

    const scoreEl = document.getElementById('testScore');
    const answeredEl = document.getElementById('testAnswered');
    const timerEl = document.getElementById('testTimer');
    const summaryEl = document.getElementById('testSummary');
    const finishBtn = document.getElementById('finishTestBtn');
    const modalEl = document.getElementById('testResultModal');
    const resultModal = modalEl ? new bootstrap.Modal(modalEl) : null;

    let remainingSeconds = totalSeconds;
    let timerInterval = null;
    let testEnded = false;

    const problemStates = Array.from({ length: totalProblems }, (_, idx) => ({
        index: idx,
        isAnswered: false,
        isCorrect: false
    }));

    function getAntiForgeryToken() {
        return document.querySelector('.test-problem-form input[name="__RequestVerificationToken"]')?.value || '';
    }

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
        if (finishBtn) finishBtn.disabled = true;
    }

    function showSummary(message, alertClass) {
        if (!summaryEl) return;
        summaryEl.className = `alert ${alertClass} shadow-sm mb-4`;
        summaryEl.textContent = message;
    }

    function openResultsModal({ score, total, elapsedSeconds, timeExpired, problems }) {
        if (!resultModal) return;

        const headerEl = document.getElementById('resultModalHeader');
        const titleEl = document.getElementById('resultModalTitle');
        const modalScoreEl = document.getElementById('modalScore');
        const modalAccuracyEl = document.getElementById('modalAccuracy');
        const modalElapsedEl = document.getElementById('modalElapsed');
        const progressBarEl = document.getElementById('modalProgressBar');
        const gradeBadgeEl = document.getElementById('modalGradeBadge');
        const breakdownEl = document.getElementById('modalProblemBreakdown');

        const percent = total > 0 ? Math.round((score / total) * 100) : 0;
        const ratio = total > 0 ? score / total : 0;
        const grade = 2 + 4 * ratio;
        let gradeBg = '#dc3545';
        let gradeTextColor = '#ffffff';
        if (grade >= 5.50) {
            gradeBg = '#059669';
        } else if (grade >= 4.50) {
            gradeBg = '#0284c7';
        } else if (grade >= 3.50) {
            gradeBg = '#eab308';
            gradeTextColor = '#1e293b';
        } else if (grade >= 3.00) {
            gradeBg = '#fd7e14';
        }

        if (headerEl && titleEl) {
            headerEl.className = `modal-header text-white ${timeExpired ? 'bg-warning text-dark' : 'bg-success'}`;
            titleEl.textContent = timeExpired ? 'Времето изтече!' : 'Тестът е завършен!';
        }

        if (modalScoreEl) modalScoreEl.textContent = `${score} / ${total}`;
        if (modalAccuracyEl) modalAccuracyEl.textContent = `${percent}%`;
        if (modalElapsedEl) modalElapsedEl.textContent = formatTime(elapsedSeconds);
        if (progressBarEl) progressBarEl.style.width = `${percent}%`;
        if (gradeBadgeEl) {
            gradeBadgeEl.textContent = grade.toFixed(2);
            gradeBadgeEl.style.backgroundColor = gradeBg;
            gradeBadgeEl.style.color = gradeTextColor;
        }

        if (breakdownEl) {
            breakdownEl.innerHTML = problems.map(p => {
                let badgeClass = 'bg-secondary';
                if (p.isAnswered) {
                    badgeClass = p.isCorrect ? 'bg-success' : 'bg-danger';
                }
                return `<span class="badge ${badgeClass} fs-6 px-3 py-2">${p.index + 1}</span>`;
            }).join('');
        }

        resultModal.show();
    }

    async function saveDraft(problemIndex, answerValue) {
        if (testEnded || !saveDraftUrl || !sessionId) return;
        const formData = new FormData();
        formData.append('__RequestVerificationToken', getAntiForgeryToken());
        formData.append('sessionId', sessionId);
        formData.append('problemIndex', problemIndex);
        formData.append('answer', answerValue);

        try {
            await fetch(saveDraftUrl, { method: 'POST', body: formData });
        } catch {
            // Silent fail for background draft save; Finish will also send current inputs
        }
    }

    function collectUngradedDrafts() {
        const drafts = [];
        document.querySelectorAll('.test-problem-form').forEach(form => {
            const idx = parseInt(form.dataset.problemIndex || '-1', 10);
            if (idx < 0 || problemStates[idx]?.isAnswered) return;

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

    async function finishTest(timeExpired) {
        if (testEnded) return;
        testEnded = true;
        if (timerInterval) clearInterval(timerInterval);

        const drafts = collectUngradedDrafts();
        lockAllForms();

        const formData = new FormData();
        formData.append('__RequestVerificationToken', getAntiForgeryToken());
        formData.append('sessionId', sessionId);
        formData.append('timeExpired', timeExpired ? 'true' : 'false');
        drafts.forEach(d => {
            formData.append(`drafts[${d.index}]`, d.value);
        });

        try {
            const response = await fetch(finishUrl, { method: 'POST', body: formData });
            if (!response.ok) throw new Error(`HTTP ${response.status}`);

            const data = await response.json();
            if (!data.success) {
                showSummary(data.message || 'Грешка при приключване на теста.', 'alert-danger');
                return;
            }

            if (scoreEl) scoreEl.textContent = data.score;
            if (answeredEl) answeredEl.textContent = data.answeredCount;

            data.problems.forEach(p => {
                problemStates[p.index] = {
                    index: p.index,
                    isAnswered: p.isAnswered,
                    isCorrect: p.isCorrect
                };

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
                        resultBox.innerHTML = `<div class="alert alert-secondary py-2 px-3 mb-0 small">Няма подаден отговор. Верният отговор е ${p.correctAnswer}.</div>`;
                    }
                }
            });

            showSummary(
                `${data.timeExpired ? 'Времето изтече!' : 'Тестът е завършен!'} Резултат: ${data.score} от ${data.totalProblems} точки.`,
                data.timeExpired ? 'alert-warning' : 'alert-success'
            );

            openResultsModal({
                score: data.score,
                total: data.totalProblems,
                elapsedSeconds: data.elapsedSeconds,
                timeExpired: data.timeExpired,
                problems: data.problems
            });
        } catch {
            showSummary('Възникна грешка при предаването на теста.', 'alert-danger');
        }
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
                finishTest(true);
            }
        }, 1000);
    }

    if (finishBtn) {
        finishBtn.addEventListener('click', () => {
            finishTest(false);
        });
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
            if (idx !== undefined) {
                saveDraft(idx, slider.value);
            }
        });
    });

    document.querySelectorAll('.test-problem-form input[type="radio"]').forEach(radio => {
        radio.addEventListener('change', () => {
            const form = radio.closest('.test-problem-form');
            const idx = form?.dataset.problemIndex;
            if (idx !== undefined && radio.checked) {
                saveDraft(idx, radio.value);
            }
        });
    });

    document.querySelectorAll('.test-problem-form').forEach(form => {
        form.addEventListener('submit', async (e) => {
            e.preventDefault();
            if (testEnded) return;

            const idx = parseInt(form.dataset.problemIndex || '-1', 10);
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
                    finishTest(true);
                    return;
                }

                if (!data.success) {
                    if (resultBox) {
                        resultBox.innerHTML = `<div class="alert alert-danger py-2 px-3 mb-0 small">${data.message}</div>`;
                    }
                    controls.forEach(el => { el.disabled = false; });
                    return;
                }

                if (idx >= 0 && idx < problemStates.length) {
                    problemStates[idx] = {
                        index: idx,
                        isAnswered: true,
                        isCorrect: data.isCorrect
                    };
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
                    if (finishBtn) finishBtn.disabled = true;

                    showSummary(
                        `Тестът е завършен! Резултат: ${data.score} от ${data.totalProblems} точки за ${formatTime(data.elapsedSeconds)}.`,
                        'alert-success'
                    );

                    openResultsModal({
                        score: data.score,
                        total: data.totalProblems,
                        elapsedSeconds: data.elapsedSeconds,
                        timeExpired: false,
                        problems: problemStates
                    });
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
