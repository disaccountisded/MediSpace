// Helpers for the reservation form: equipment quick-picks and a live duration hint.
(function () {
    var equipment = document.getElementById('EquipmentNeeded');
    document.querySelectorAll('[data-equipment]').forEach(function (chip) {
        chip.addEventListener('click', function () {
            var item = chip.getAttribute('data-equipment');
            var current = equipment.value.trim();
            if (current.toLowerCase().indexOf(item.toLowerCase()) !== -1) return;
            equipment.value = current ? current + (current.endsWith(',') ? ' ' : ', ') + item : item;
            equipment.dispatchEvent(new Event('input'));
        });
    });

    var start = document.querySelector('[name="StartTime"]');
    var end = document.querySelector('[name="EndTime"]');
    var hint = document.getElementById('durationHint');
    function update() {
        if (!start || !end || !hint || !start.value || !end.value) return;
        var s = start.value.split(':'), e = end.value.split(':');
        var minutes = (parseInt(e[0]) * 60 + parseInt(e[1])) - (parseInt(s[0]) * 60 + parseInt(s[1]));
        if (minutes <= 0) { hint.textContent = 'End time must be later than the start time.'; hint.className = 'form-text text-danger'; return; }
        hint.textContent = 'Requested duration: ' + Math.floor(minutes / 60) + ' h ' + (minutes % 60) + ' min. There is no maximum — the administrator decides until what time the room can be used.';
        hint.className = 'form-text';
    }
    if (start) start.addEventListener('input', update);
    if (end) end.addEventListener('input', update);
    update();
})();
