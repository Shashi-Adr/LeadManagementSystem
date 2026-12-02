(function () {
    const KEY = 'lmsChat';
    const fab = document.getElementById('chatFab');
    const panel = document.getElementById('chatPanel');
    const log = document.getElementById('chatLog');
    const chips = document.getElementById('chatChips');
    const form = document.getElementById('chatForm');
    const input = document.getElementById('chatInput');
    if (!fab || !panel || !form) return;

    const GREETING = {
        text: "Hi! I'm LeadBot. Ask me about today's leads, total leads, today's payments or pending followups.",
        columns: [], rows: [],
        suggestions: ["How many leads registered today?", "Show total leads", "Today's payment received", "Show pending followups"]
    };

    let state = { open: false, history: [] };
    try { state = Object.assign(state, JSON.parse(sessionStorage.getItem(KEY) || '{}')); } catch (e) { }
    const save = () => { try { sessionStorage.setItem(KEY, JSON.stringify(state)); } catch (e) { } };

    function scrollDown() { log.scrollTop = log.scrollHeight; }

    function userBubble(text) {
        const d = document.createElement('div');
        d.className = 'cb-msg cb-user';
        d.textContent = text;
        log.appendChild(d);
        scrollDown();
    }

    function botBubble(r) {
        const d = document.createElement('div');
        d.className = 'cb-msg cb-bot';
        d.textContent = r.text;
        if (r.columns && r.columns.length && r.rows && r.rows.length) {
            const wrap = document.createElement('div');
            wrap.className = 'table-responsive mt-2';
            const t = document.createElement('table');
            t.className = 'table table-sm table-bordered mb-0';
            const head = t.createTHead().insertRow();
            r.columns.forEach(c => { const th = document.createElement('th'); th.textContent = c; head.appendChild(th); });
            const body = t.createTBody();
            r.rows.forEach(row => { const tr = body.insertRow(); row.forEach(v => { tr.insertCell().textContent = v; }); });
            wrap.appendChild(t);
            d.appendChild(wrap);
        }
        if (r.link) {
            const a = document.createElement('a');
            a.href = r.link; a.textContent = r.linkText || 'Open';
            a.className = 'd-inline-block mt-2 small';
            d.appendChild(a);
        }
        log.appendChild(d);
        scrollDown();
        showChips(r.suggestions);
    }

    function showChips(list) {
        chips.innerHTML = '';
        (list || []).forEach(s => {
            const b = document.createElement('button');
            b.type = 'button';
            b.className = 'btn btn-outline-primary btn-sm';
            b.textContent = s;
            b.addEventListener('click', () => send(s));
            chips.appendChild(b);
        });
    }

    function typing() {
        const d = document.createElement('div');
        d.className = 'cb-msg cb-bot cb-typing';
        d.innerHTML = '<span></span><span></span><span></span>';
        log.appendChild(d);
        scrollDown();
        return d;
    }

    async function send(text) {
        text = (text || '').trim();
        if (!text) return;
        userBubble(text);
        state.history.push({ who: 'user', text: text });
        chips.innerHTML = '';
        const t = typing();
        let reply;
        try {
            const fd = new FormData(form);
            fd.set('message', text);
            const res = await fetch(form.action, { method: 'POST', body: fd });
            if (!res.ok || res.redirected) throw new Error('bad response');
            reply = await res.json();
        } catch (e) {
            reply = { text: 'Sorry, I could not fetch that. Please refresh the page and try again.', suggestions: GREETING.suggestions };
        }
        t.remove();
        botBubble(reply);
        // keep stored history small: store only the text and the first 10 rows
        state.history.push({ who: 'bot', reply: reply });
        if (state.history.length > 40) state.history = state.history.slice(-40);
        save();
    }

    function restore() {
        log.innerHTML = '';
        if (!state.history.length) { botBubble(GREETING); return; }
        let last = null;
        state.history.forEach(h => {
            if (h.who === 'user') userBubble(h.text);
            else { botBubble(h.reply); last = h.reply; }
        });
        showChips(last ? last.suggestions : GREETING.suggestions);
    }

    function setOpen(v) {
        state.open = v;
        panel.classList.toggle('d-none', !v);
        fab.classList.toggle('d-none', v);
        if (v) { scrollDown(); input.focus(); }
        save();
    }

    fab.addEventListener('click', () => setOpen(true));
    document.getElementById('chatClose').addEventListener('click', () => setOpen(false));
    document.getElementById('chatClear').addEventListener('click', () => { state.history = []; save(); restore(); });
    document.getElementById('openChat')?.addEventListener('click', e => { e.preventDefault(); setOpen(true); });
    form.addEventListener('submit', e => { e.preventDefault(); const t = input.value; input.value = ''; send(t); });

    restore();
    setOpen(!!state.open);
})();
