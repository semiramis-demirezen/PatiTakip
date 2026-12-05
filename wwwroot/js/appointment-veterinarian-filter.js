// hizmet secimine gore veteriner listesini guncelliyoruz
(function (window) {
    "use strict";

    window.initAppointmentVeterinarianFilter = function (pairs, onServiceChanged) {
        var serviceSelect = document.getElementById("ServiceId");
        var vetSelect = document.getElementById("VeterinarianId");
        if (!serviceSelect || !vetSelect) { return; }

        var allVets = Array.from(vetSelect.options)
            .filter(function (option) { return option.value !== ""; })
            .map(function (option) {
                return { value: option.value, text: option.text };
            });

        function updateVeterinarians(keepSelected) {
            var selectedId = keepSelected ? vetSelect.value : "";
            var serviceId = serviceSelect.value;
            var allowedIds = new Set((pairs || [])
                .filter(function (pair) { return String(pair.ServiceId) === serviceId; })
                .map(function (pair) { return String(pair.VeterinarianId); }));
            var matching = serviceId
                ? allVets.filter(function (vet) { return allowedIds.has(vet.value); })
                : [];

            var placeholder = !serviceId ? "Önce hizmet seçin"
                : matching.length === 0 ? "Bu hizmeti veren veteriner bulunamadı"
                : "Veteriner seçin";

            vetSelect.replaceChildren(new Option(placeholder, ""));
            matching.forEach(function (vet) {
                vetSelect.add(new Option(vet.text, vet.value));
            });

            vetSelect.disabled = matching.length === 0;
            vetSelect.value = matching.some(function (vet) { return vet.value === selectedId; })
                ? selectedId : "";
        }

        serviceSelect.addEventListener("change", function () {
            updateVeterinarians(false);
            if (typeof onServiceChanged === "function") {
                onServiceChanged();
            }
        });

        updateVeterinarians(true);
    };
})(window);
