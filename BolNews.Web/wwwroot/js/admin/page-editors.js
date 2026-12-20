// Visual editor for the About / Contact / legal pages in Publisher Settings.
// The original <textarea> stays the single source of truth that is posted (and used by Preview): this script keeps it in
// sync with the visual editor. Content the publisher does not touch is posted exactly as stored, so saving settings never
// rewrites a page just because the editor re-formatted it.
(function () {
    'use strict';
    if (!window.Quill) return;

    var TITLE_RE = /^\s*<!--\s*seo-title:\s*([\s\S]*?)\s*-->\s*/i;

    function looksLikeHtml(text) { return /<\/?[a-z][\s\S]*>/i.test(text); }
    function escapeHtml(text) { return text.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;'); }

    function toHtml(body) {
        if (!body || !body.trim()) return '';
        if (looksLikeHtml(body)) return body;
        return body.replace(/\r\n/g, '\n').split('\n').map(function (line) {
            return line.trim() ? '<p>' + escapeHtml(line) + '</p>' : '';
        }).join('');
    }

    function init(root) {
        var ta = root.querySelector('textarea');
        var visual = root.querySelector('[data-pe-visual]');
        var titleInput = root.querySelector('[data-pe-title]');
        var host = root.querySelector('[data-pe-quill]');
        var toggle = root.querySelector('[data-pe-toggle]');
        if (!ta || !visual || !titleInput || !host || !toggle) return;

        var origBody = '';
        var edited = false;
        var inSource = false;

        var quill = new Quill(host, {
            theme: 'snow',
            placeholder: 'Write the page here…',
            modules: {
                toolbar: [
                    [{ header: [1, 2, 3, false] }],
                    ['bold', 'italic', 'underline'],
                    [{ list: 'ordered' }, { list: 'bullet' }],
                    ['link'],
                    ['clean']
                ]
            }
        });

        function loadFromTextarea() {
            var raw = ta.value || '';
            var m = TITLE_RE.exec(raw);
            titleInput.value = m ? m[1] : '';
            origBody = m ? raw.slice(m[0].length) : raw;
            edited = false;
            quill.setContents(quill.clipboard.convert({ html: toHtml(origBody) }), 'silent');
        }

        function bodyHtml() {
            if (!edited) return origBody;
            if (quill.getText().trim() === '' && !quill.root.querySelector('img')) return '';
            return quill.getSemanticHTML().replace(/&nbsp;/g, ' ')
                // Quill opens every link in a new tab; mail and phone links should not.
                .replace(/<a href="((?:mailto|tel):[^"]*)"[^>]*>/gi, '<a href="$1">');
        }

        function compose() {
            var title = (titleInput.value || '').replace(/-{2,}/g, '-').replace(/[<>]/g, '').trim();
            ta.value = (title ? '<!--seo-title: ' + title + '-->\n' : '') + bodyHtml();
        }

        quill.on('text-change', function (delta, old, source) {
            if (source !== 'user') return;
            edited = true;
            compose();
        });
        titleInput.addEventListener('input', compose);

        toggle.addEventListener('click', function () {
            inSource = !inSource;
            if (inSource) {
                compose();
                visual.style.display = 'none';
                ta.style.display = '';
                toggle.textContent = 'Back to the visual editor';
            } else {
                loadFromTextarea();
                ta.style.display = 'none';
                visual.style.display = '';
                toggle.textContent = 'Edit HTML source';
            }
        });

        loadFromTextarea();
        ta.style.display = 'none';
        visual.style.display = '';
        toggle.hidden = false;
    }

    document.querySelectorAll('[data-page-editor]').forEach(init);
})();
