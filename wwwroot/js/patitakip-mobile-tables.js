
// yonetim tablolarini mobil kartlara hazirliyoruz
function prepareMobileTables() {
    document.querySelectorAll(".pt-data-table").forEach(table => {

        // evcil hayvanlar tablosunun mevcut tasarimini koruyoruz
        if (table.id === "petsTable") return;

        const wrapper = table.closest(".table-responsive");
        const tbody = table.tBodies[0];

        if (!wrapper || !tbody) return;

        const headers = Array.from(
            table.querySelectorAll("thead tr:first-child th")
        ).map(th => th.textContent.trim());

        if (!headers.length) return;

        const rows = Array.from(tbody.rows);

        // farkli sutun yapisina sahip tablolari zorlamiyoruz
        if (rows.some(row =>
            row.cells.length > 1 &&
            row.cells.length !== headers.length
        )) return;

        rows.forEach(row => {
            Array.from(row.cells).forEach((cell, index) => {

                if (cell.colSpan > 1) return;

                let label = headers[index] || "";

                if (!label && cell.querySelector(
                    ".pt-row-actions, button, a"
                )) {
                    label = "İŞLEMLER";
                }

                cell.setAttribute("data-mobile-label", label);
            });
        });

        wrapper.classList.add("pt-mobile-cards");
    });
}

if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", prepareMobileTables);
} else {
    prepareMobileTables();
}
