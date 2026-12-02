document.addEventListener('DOMContentLoaded', () => {
    const container = document.getElementById('slotsContainer');
    const addBtn = document.getElementById('addSlotBtn');
    const template = document.getElementById('slotRowTemplate');

    if (!container || !addBtn || !template) return;

    function reindexSlots() {
        const rows = container.querySelectorAll('.slot-row');
        rows.forEach((row, idx) => {
            const num = row.querySelector('.slot-number');
            if (num) num.textContent = idx + 1;

            const select = row.querySelector('.slot-select');
            if (select) select.name = `SelectedGroupIds[${idx}]`;

            const removeBtn = row.querySelector('.remove-slot-btn');
            if (removeBtn) {
                removeBtn.style.display = rows.length <= 1 ? 'none' : '';
            }
        });
    }

    addBtn.addEventListener('click', () => {
        const clone = template.content.cloneNode(true);
        const row = clone.querySelector('.slot-row');
        row.querySelector('.remove-slot-btn').addEventListener('click', () => {
            row.remove();
            reindexSlots();
        });
        container.appendChild(row);
        reindexSlots();
    });

    container.querySelectorAll('.remove-slot-btn').forEach(btn => {
        btn.addEventListener('click', (e) => {
            e.target.closest('.slot-row').remove();
            reindexSlots();
        });
    });

    reindexSlots();
});
