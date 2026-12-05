// ortak liste aramasini sayfa bazinda yonetiyoruz
(function () {
    document.querySelectorAll('[data-pt-search]').forEach(function (input) {
        const table = document.querySelector(input.dataset.ptSearch);
        if (!table) return;
        const rows = Array.from(table.querySelectorAll('tbody tr'));
        const empty = document.querySelector(input.dataset.ptEmpty);
        input.addEventListener('input', function () {
            const query = input.value.toLocaleLowerCase('tr-TR').trim();
            let count = 0;
            rows.forEach(function (row) {
                const matches = row.textContent.toLocaleLowerCase('tr-TR').includes(query);
                row.hidden = !matches;
                if (matches) count++;
            });
            if (empty) empty.hidden = count !== 0 || rows.length === 0;
        });
    });
})();
