// Admin "Preview" window for the request letter: PDF, image and .docx are shown in the page;
// the old .doc format cannot be drawn by a browser, so the admin is told to download it.
(function () {
    var modal = document.getElementById('letterModal');
    var body = document.getElementById('letterBody');
    if (!modal || !body) return;

    function message(text) {
        body.innerHTML = '';
        var p = document.createElement('div');
        p.className = 'p-4 text-center text-secondary';
        p.textContent = text;
        body.appendChild(p);
    }

    // Coming from the list's eye button: open the preview straight away.
    if (body.dataset.autoopen === '1' && window.bootstrap) {
        window.bootstrap.Modal.getOrCreateInstance(modal).show();
    }

    modal.addEventListener('shown.bs.modal', function () {
        if (body.dataset.loaded) return;
        body.dataset.loaded = '1';

        var url = body.dataset.url;
        var ext = body.dataset.ext;

        if (ext === '.pdf') {
            var frame = document.createElement('iframe');
            frame.src = url;
            frame.title = 'Letter preview';
            frame.className = 'letter-frame';
            body.appendChild(frame);
        } else if (ext === '.png' || ext === '.jpg' || ext === '.jpeg') {
            var img = document.createElement('img');
            img.src = url;
            img.alt = 'Letter';
            img.className = 'img-fluid d-block mx-auto';
            body.appendChild(img);
        } else if (ext === '.docx') {
            if (!window.docx) { message('The Word viewer could not be loaded. Please use Download instead.'); return; }
            message('Loading preview…');
            fetch(url, { credentials: 'same-origin' })
                .then(function (r) { if (!r.ok) throw new Error('HTTP ' + r.status); return r.arrayBuffer(); })
                .then(function (buffer) {
                    body.innerHTML = '';
                    var holder = document.createElement('div');
                    holder.className = 'letter-docx';
                    body.appendChild(holder);
                    return window.docx.renderAsync(buffer, holder, null, { inWrapper: true, ignoreWidth: false });
                })
                .catch(function () { message('This Word file could not be previewed. Please use Download instead.'); });
        } else {
            message('This file type (older Word .doc) cannot be previewed in the browser. Please use Download.');
        }
    });
})();
