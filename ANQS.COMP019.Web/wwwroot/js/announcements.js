(function (window, document) {
    'use strict';

    var SOON_MS = 24 * 60 * 60 * 1000;
    var TITLE_MAX = 150;
    var BODY_MAX = 4000;

    // Static SVG icons only (user strings always use textContent for XSS safety).
    var ICON = {
        pin: '<svg viewBox="0 0 24 24" focusable="false"><path d="M12 17v5M9 3h6l-1 6 3 3v2H7v-2l3-3-1-6z"/></svg>',
        edit: '<svg viewBox="0 0 24 24" focusable="false"><path d="M12 20h9M16.5 3.5a2.1 2.1 0 013 3L7 19l-4 1 1-4 12.5-12.5z"/></svg>',
        trash: '<svg viewBox="0 0 24 24" focusable="false"><path d="M3 6h18M8 6V4h8v2M19 6l-1 14H6L5 6M10 11v6M14 11v6"/></svg>',
        alert: '<svg viewBox="0 0 24 24" focusable="false"><path d="M12 3l10 18H2L12 3z"/><path d="M12 10v5M12 18h.01"/></svg>',
        plus: '<svg viewBox="0 0 24 24" focusable="false"><path d="M12 5v14M5 12h14"/></svg>',
        search: '<svg viewBox="0 0 24 24" focusable="false"><circle cx="11" cy="11" r="7"/><path d="M21 21l-4.3-4.3"/></svg>',
        megaphone: '<svg viewBox="0 0 24 24" focusable="false"><path d="M3 11v2a1 1 0 001 1h2l5 4V6L6 10H4a1 1 0 00-1 1zM16 8a5 5 0 010 8M19 5a9 9 0 010 14"/></svg>',
        check: '<svg viewBox="0 0 24 24" focusable="false"><path d="M20 6L9 17l-5-5"/></svg>',
        clock: '<svg viewBox="0 0 24 24" focusable="false"><circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/></svg>',
        refresh: '<svg viewBox="0 0 24 24" focusable="false"><path d="M21 12a9 9 0 11-2.64-6.36L21 8"/><path d="M21 3v5h-5"/></svg>'
    };

    var dtf = new Intl.DateTimeFormat('en-PH', {
        timeZone: 'Asia/Manila', month: 'short', day: 'numeric', year: 'numeric',
        hour: 'numeric', minute: '2-digit'
    });

    var expDateFmt = new Intl.DateTimeFormat('en-PH', {
        timeZone: 'Asia/Manila', month: 'short', day: 'numeric'
    });

    var expTimeFmt = new Intl.DateTimeFormat('en-PH', {
        timeZone: 'Asia/Manila', hour: 'numeric', minute: '2-digit'
    });

    function $(id) { return document.getElementById(id); }

    function el(tag, cls, text) {
        var n = document.createElement(tag);
        if (cls) { n.className = cls; }
        if (text !== undefined && text !== null) { n.textContent = text; }
        return n;
    }

    function ico(name, extra) {
        var s = el('span', 'ann-ico' + (extra ? ' ' + extra : ''));
        s.setAttribute('aria-hidden', 'true');
        s.innerHTML = ICON[name];
        return s;
    }

    function clear(node) { if (node) { node.textContent = ''; } }

    function fmt(iso) {
        var d = new Date(iso);
        return isNaN(d.getTime()) ? '' : dtf.format(d);
    }

    function fmtExpiry(iso) {
        var d = new Date(iso);
        if (isNaN(d.getTime())) { return ''; }
        return expDateFmt.format(d) + ' \u00B7 ' + expTimeFmt.format(d);
    }

    function isExpired(item, nowMs) {
        if (!item.expiresAt) { return false; }
        var t = new Date(item.expiresAt).getTime();
        return !isNaN(t) && t <= (nowMs || Date.now());
    }

    function isExpiringSoon(item, nowMs) {
        if (!item.expiresAt) { return false; }
        var now = nowMs || Date.now();
        var t = new Date(item.expiresAt).getTime();
        return !isNaN(t) && t > now && (t - now) < SOON_MS;
    }

    function toExcerpt(body) {
        return String(body || '').replace(/\s+/g, ' ').trim();
    }

    function pad2(n) { return n < 10 ? '0' + n : String(n); }

    function toLocalInputValue(date) {
        if (!date || isNaN(date.getTime())) { return ''; }
        return date.getFullYear() + '-' + pad2(date.getMonth() + 1) + '-' + pad2(date.getDate()) +
            'T' + pad2(date.getHours()) + ':' + pad2(date.getMinutes());
    }

    function badge(kind, iconName, label) {
        var b = el('span', 'ann-badge ann-badge-' + kind);
        b.appendChild(ico(iconName));
        b.appendChild(el('span', null, label));
        return b;
    }

    function roleBadge(role) {
        return el('span', 'ann-role ann-role-' + String(role).toLowerCase(), role);
    }

    function expiryPill(item, nowMs) {
        if (!item.expiresAt) { return null; }
        var expired = isExpired(item, nowMs);
        var soon = !expired && isExpiringSoon(item, nowMs);
        var cls = 'ann-expiry' + (expired ? ' ann-expiry-past' : (soon ? ' ann-expiry-soon' : ''));
        var pill = el('span', cls);
        pill.appendChild(ico('clock'));
        var prefix = expired ? 'Expired ' : 'Expires ';
        pill.appendChild(el('span', null, prefix + fmtExpiry(item.expiresAt)));
        return pill;
    }

    function init(cfg) {
        var mode = cfg.mode === 'dashboard' ? 'dashboard' : 'board';
        var root = $(cfg.rootId);
        if (!root) { return; }

        var CAN_MANAGE = !!cfg.canManage;
        var SECTION_NAME = (cfg.sectionName && String(cfg.sectionName).trim()) || 'this section';
        var ME = {
            id: (cfg.me && cfg.me.id) || '',
            name: (cfg.me && cfg.me.name) || '',
            role: (cfg.me && cfg.me.role) || 'Student'
        };
        var items = Array.isArray(cfg.items) ? cfg.items.slice() : [];

        // RBAC permission helper (mirrored server-side in AnnouncementService / [HttpPost] endpoints):
        // - Admin can Pin / Edit / Delete / Extend any announcement.
        // - Officer can only Pin / Edit / Delete / Extend their own posts (never Admin-authored posts).
        // - Student has read-only access.
        function canManageItem(item) {
            if (!CAN_MANAGE || !item) { return false; }
            if (typeof item.canManage === 'boolean') { return item.canManage; }
            if (ME.role === 'Admin') { return true; }
            if (ME.role === 'Officer') {
                if (String(item.role).toLowerCase() === 'admin') { return false; }
                if (ME.id && item.authorId) { return item.authorId === ME.id; }
                return String(item.author).trim().toLowerCase() === String(ME.name).trim().toLowerCase();
            }
            return false;
        }

        function getAntiForgeryToken() {
            var tokenInput = document.querySelector('#annForm input[name="__RequestVerificationToken"]');
            return tokenInput ? tokenInput.value : '';
        }

        async function postAnnouncementAction(url, params) {
            var token = getAntiForgeryToken();
            var body = new URLSearchParams();
            Object.keys(params).forEach(function (k) {
                var v = params[k];
                if (v !== undefined && v !== null) {
                    body.append(k, String(v));
                }
            });
            if (token && !body.has('__RequestVerificationToken')) {
                body.append('__RequestVerificationToken', token);
            }

            var response = await fetch(url, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8',
                    'X-Requested-With': 'XMLHttpRequest',
                    'Accept': 'application/json',
                    'RequestVerificationToken': token
                },
                body: body.toString()
            });

            var data = null;
            try { data = await response.json(); } catch (_) { data = null; }
            if (!response.ok || !data || !data.ok) {
                var err = new Error((data && data.error) || 'Could not save announcement changes.');
                err.field = data && data.field;
                throw err;
            }
            return data;
        }

        var state = { search: '', priority: 'all', tag: 'All', sort: 'newest' };
        var activeOverlay = null;
        var lastFocus = null;
        var editingId = 0;
        var editingWasExpired = false;
        var deleteId = 0;
        var toastTimer = null;
        var resizeTimer = null;

        // Shared elements
        var elSearch = $('annSearch');
        var elToasts = $('annToasts');
        var elNavBadge = $('navAnnBadge');
        var viewOv = $('annViewOverlay');
        var formOv = $('annFormOverlay');
        var delOv = $('annDeleteOverlay');

        // Board-specific elements
        var elTotal = $('annCountTotal'), elPinned = $('annCountPinned'), elUrgent = $('annCountUrgent');
        var elExpiredChipCount = $('annExpiredCount');
        var elToolbar = $('annToolbar');
        var elResultsBar = $('annResultsBar'), elLive = $('annLive'), elClearBar = $('annClearBar'), elSort = $('annSort');
        var secPinned = $('annPinnedSection'), secRecent = $('annRecentSection'), secExpired = $('annExpiredSection');
        var gridPinned = $('annPinnedGrid'), gridRecent = $('annRecentGrid'), gridExpired = $('annExpiredGrid');
        var cntPinned = $('annPinnedCount'), cntRecent = $('annRecentCount'), cntExpired = $('annExpiredSectionCount');
        var elEmpty = $('annEmpty');

        // Dashboard-specific elements
        var dashGrid = $('annGrid');
        var dashFilters = $('annFilters');
        var dashSearchWrap = $('dashSearchWrap');
        var dashDayOneEmpty = $('dashDayOneEmpty');
        var kpiPinned = $('kpiPinned');
        var kpiUrgent = $('kpiUrgent');

        function find(id) {
            for (var i = 0; i < items.length; i++) {
                if (items[i].id === id) { return items[i]; }
            }
            return null;
        }

        function hasActiveFilters() {
            return state.search.trim() !== '' || state.priority !== 'all' || state.tag !== 'All';
        }

        function matches(item, nowMs) {
            var expired = isExpired(item, nowMs);
            if (mode === 'dashboard') {
                if (expired) { return false; }
            } else {
                if (!CAN_MANAGE && expired) { return false; }
                if (state.priority === 'expired') {
                    if (!expired) { return false; }
                } else {
                    if (expired) { return false; }
                    if (state.priority === 'pinned' && !item.pinned) { return false; }
                    if (state.priority === 'urgent' && !item.urgent) { return false; }
                }
            }

            if (state.tag !== 'All' && item.tag !== state.tag) { return false; }

            var q = state.search.trim().toLowerCase();
            if (q) {
                var hay = (item.title + ' ' + item.body + ' ' + item.tag + ' ' + item.author).toLowerCase();
                if (hay.indexOf(q) === -1) { return false; }
            }
            return true;
        }

        function sortItems(list) {
            var copy = list.slice();
            if (mode === 'dashboard') {
                copy.sort(function (a, b) {
                    if (!!a.pinned !== !!b.pinned) { return a.pinned ? -1 : 1; }
                    return new Date(b.ts).getTime() - new Date(a.ts).getTime();
                });
                return copy;
            }
            if (state.sort === 'oldest') {
                copy.sort(function (a, b) { return new Date(a.ts).getTime() - new Date(b.ts).getTime(); });
            } else if (state.sort === 'expiring') {
                copy.sort(function (a, b) {
                    var ea = a.expiresAt ? new Date(a.expiresAt).getTime() : Infinity;
                    var eb = b.expiresAt ? new Date(b.expiresAt).getTime() : Infinity;
                    if (ea !== eb) { return ea - eb; }
                    return new Date(b.ts).getTime() - new Date(a.ts).getTime();
                });
            } else {
                copy.sort(function (a, b) { return new Date(b.ts).getTime() - new Date(a.ts).getTime(); });
            }
            return copy;
        }

        function toolBtn(action, label, aria, item, iconName) {
            var b = el('button', 'ann-tool' + (action === 'delete' ? ' ann-tool-danger' : ''));
            b.type = 'button';
            b.setAttribute('data-action', action);
            b.setAttribute('aria-label', aria + item.title);
            b.appendChild(ico(iconName));
            b.appendChild(el('span', null, label));
            return b;
        }

        function buildCard(item, nowMs) {
            var expired = isExpired(item, nowMs);
            var cls = 'ann-card ann-card-clickable' +
                (item.pinned && !expired ? ' ann-card-pinned' : '') +
                (item.urgent && !expired ? ' ann-card-urgent' : '') +
                (expired ? ' ann-card-expired' : '');

            var card = el('article', cls);
            card.setAttribute('data-id', String(item.id));
            card.setAttribute('aria-labelledby', 'annT' + item.id);

            // Consistent badge order on both Dashboard & Announcements: [Pinned/Expired] [Urgent] [Subject]
            var badges = el('div', 'ann-badges');
            if (expired) {
                badges.appendChild(badge('expired', 'clock', 'Expired'));
            } else if (item.pinned) {
                badges.appendChild(badge('pinned', 'pin', 'Pinned'));
            }
            if (item.urgent) { badges.appendChild(badge('urgent', 'alert', 'Urgent')); }
            badges.appendChild(el('span', 'ann-tag', item.tag));
            card.appendChild(badges);

            var h = el('h3', 'ann-card-title', item.title);
            h.id = 'annT' + item.id;
            card.appendChild(h);

            var bodyEl = el('p', 'ann-card-body', toExcerpt(item.body));
            if (/\r?\n/.test(item.body)) {
                bodyEl.setAttribute('data-multiline', 'true');
            }
            card.appendChild(bodyEl);

            var more = el('button', 'ann-link', 'Read more');
            more.type = 'button';
            more.hidden = true;
            more.setAttribute('data-action', 'view');
            more.setAttribute('aria-label', 'Read more: ' + item.title);
            card.appendChild(more);

            // Consistent 2-row footer: Row 1 = Author + Role pill, Row 2 = Posted timestamp + optional Expiry pill
            var foot = el('div', 'ann-card-foot');
            var by = el('div', 'ann-by');
            by.appendChild(el('span', 'ann-author', item.author));
            by.appendChild(roleBadge(item.role));
            foot.appendChild(by);

            var dates = el('div', 'ann-foot-dates');
            var time = el('time', 'ann-time', fmt(item.ts));
            time.setAttribute('datetime', String(item.ts));
            dates.appendChild(time);
            var exp = expiryPill(item, nowMs);
            if (exp) { dates.appendChild(exp); }
            foot.appendChild(dates);
            card.appendChild(foot);

            if (canManageItem(item)) {
                var tools = el('div', 'ann-tools');
                if (expired) {
                    tools.appendChild(toolBtn('extend', 'Extend / Repost', 'Extend or repost: ', item, 'refresh'));
                    tools.appendChild(toolBtn('delete', 'Delete', 'Delete: ', item, 'trash'));
                } else {
                    tools.appendChild(toolBtn('pin', item.pinned ? 'Unpin' : 'Pin', item.pinned ? 'Unpin: ' : 'Pin: ', item, 'pin'));
                    tools.appendChild(toolBtn('edit', 'Edit', 'Edit: ', item, 'edit'));
                    tools.appendChild(toolBtn('delete', 'Delete', 'Delete: ', item, 'trash'));
                }
                card.appendChild(tools);
            }
            return card;
        }

        function syncReadMore() {
            var cards = root.querySelectorAll('.ann-card');
            for (var i = 0; i < cards.length; i++) {
                var bodyEl = cards[i].querySelector('.ann-card-body');
                var moreBtn = cards[i].querySelector('.ann-link');
                if (!bodyEl || !moreBtn) { continue; }
                var overflowed = bodyEl.scrollHeight > bodyEl.clientHeight + 1;
                var collapsed = bodyEl.getAttribute('data-multiline') === 'true';
                moreBtn.hidden = !(overflowed || collapsed);
            }
        }

        function buildEmpty(kind) {
            if (!elEmpty) { return; }
            clear(elEmpty);
            var wrap = el('div', 'ann-empty-inner');
            var badgeIco = el('span', 'ann-empty-ico');
            badgeIco.setAttribute('aria-hidden', 'true');
            badgeIco.innerHTML = kind === 'nodata' ? ICON.megaphone : (kind === 'noexpired' ? ICON.clock : ICON.search);
            wrap.appendChild(badgeIco);

            if (kind === 'nodata') {
                wrap.appendChild(el('h2', 'ann-empty-title', 'No announcements yet'));
                wrap.appendChild(el('p', 'ann-empty-text', CAN_MANAGE
                    ? 'Post the first bulletin for ' + SECTION_NAME + ' so everyone stays in the loop on deadlines and schedule changes.'
                    : 'Your officers have not posted anything yet. Check back soon for deadlines and schedule updates.'));
                if (CAN_MANAGE) {
                    var post = el('button', 'ann-btn ann-btn-primary');
                    post.type = 'button';
                    post.setAttribute('data-action', 'post');
                    post.appendChild(ico('plus'));
                    post.appendChild(el('span', null, 'Post Announcement'));
                    wrap.appendChild(post);
                }
            } else if (kind === 'noexpired') {
                wrap.appendChild(el('h2', 'ann-empty-title', 'No expired announcements'));
                wrap.appendChild(el('p', 'ann-empty-text', 'Announcements with a past auto-expire date will appear here for review, extension, or reposting.'));
                var back = el('button', 'ann-btn ann-btn-ghost', 'Back to active announcements');
                back.type = 'button';
                back.setAttribute('data-action', 'clear');
                wrap.appendChild(back);
            } else {
                wrap.appendChild(el('h2', 'ann-empty-title', 'No announcements match'));
                wrap.appendChild(el('p', 'ann-empty-text', 'Try a different keyword, or clear your filters to see every bulletin.'));
                var clr = el('button', 'ann-btn ann-btn-ghost', 'Clear filters');
                clr.type = 'button';
                clr.setAttribute('data-action', 'clear');
                wrap.appendChild(clr);
            }
            elEmpty.appendChild(wrap);
        }

        function updateSidebarBadge(activeCount) {
            if (elNavBadge) {
                elNavBadge.textContent = String(activeCount);
            }
        }

        function renderDashboard(nowMs, activeCount, pinnedN, urgentN) {
            if (kpiPinned) { kpiPinned.textContent = String(pinnedN); }
            if (kpiUrgent) { kpiUrgent.textContent = String(urgentN); }
            updateSidebarBadge(activeCount);

            var hasAny = activeCount > 0;
            if (dashSearchWrap) { dashSearchWrap.hidden = !hasAny; }
            if (dashFilters) { dashFilters.hidden = !hasAny; }
            if (dashDayOneEmpty) { dashDayOneEmpty.hidden = hasAny; }
            if (!dashGrid) { return; }

            clear(dashGrid);
            if (!hasAny) {
                dashGrid.hidden = true;
                if (elEmpty) { elEmpty.hidden = true; }
                return;
            }

            var list = sortItems(items.filter(function (x) { return matches(x, nowMs); }));
            dashGrid.hidden = list.length === 0;
            list.forEach(function (x) { dashGrid.appendChild(buildCard(x, nowMs)); });

            if (elEmpty) {
                if (list.length === 0) {
                    buildEmpty('nomatch');
                    elEmpty.hidden = false;
                } else {
                    elEmpty.hidden = true;
                }
            }

            syncReadMore();
        }

        function renderBoard(nowMs, activeCount, pinnedN, urgentN, expiredN) {
            if (elTotal) { elTotal.textContent = String(activeCount); }
            if (elPinned) { elPinned.textContent = String(pinnedN); }
            if (elUrgent) { elUrgent.textContent = String(urgentN); }
            if (elExpiredChipCount) { elExpiredChipCount.textContent = String(expiredN); }
            updateSidebarBadge(activeCount);

            var visiblePool = CAN_MANAGE ? items.length : activeCount;
            if (elToolbar) { elToolbar.hidden = visiblePool === 0; }
            if (elResultsBar) { elResultsBar.hidden = visiblePool === 0; }

            var list = sortItems(items.filter(function (x) { return matches(x, nowMs); }));
            var showingExpired = CAN_MANAGE && state.priority === 'expired';

            clear(gridPinned); clear(gridRecent);
            if (gridExpired) { clear(gridExpired); }

            if (showingExpired && secExpired && gridExpired) {
                list.forEach(function (x) { gridExpired.appendChild(buildCard(x, nowMs)); });
                secPinned.hidden = true;
                secRecent.hidden = true;
                secExpired.hidden = list.length === 0;
                if (cntExpired) { cntExpired.textContent = list.length ? '(' + list.length + ')' : ''; }
            } else {
                var pinned = list.filter(function (x) { return x.pinned; });
                var recent = list.filter(function (x) { return !x.pinned; });

                pinned.forEach(function (x) { gridPinned.appendChild(buildCard(x, nowMs)); });
                recent.forEach(function (x) { gridRecent.appendChild(buildCard(x, nowMs)); });

                gridPinned.classList.toggle('ann-grid-2', pinned.length > 0 && pinned.length <= 2);

                secPinned.hidden = pinned.length === 0;
                secRecent.hidden = recent.length === 0;
                if (secExpired) { secExpired.hidden = true; }
                if (cntPinned) { cntPinned.textContent = pinned.length ? '(' + pinned.length + ')' : ''; }
                if (cntRecent) { cntRecent.textContent = recent.length ? '(' + recent.length + ')' : ''; }
            }

            if (elEmpty) {
                if (list.length === 0) {
                    if (visiblePool === 0) { buildEmpty('nodata'); }
                    else if (showingExpired && expiredN === 0) { buildEmpty('noexpired'); }
                    else { buildEmpty('nomatch'); }
                    elEmpty.hidden = false;
                } else {
                    elEmpty.hidden = true;
                }
            }

            var filtered = hasActiveFilters();
            if (elClearBar) { elClearBar.hidden = !filtered; }

            if (elLive) {
                var noun = list.length === 1 ? 'announcement' : 'announcements';
                if (showingExpired) {
                    elLive.textContent = 'Showing ' + list.length + ' expired ' + noun;
                } else if (filtered) {
                    elLive.textContent = 'Showing ' + list.length + ' of ' + activeCount + ' ' + (activeCount === 1 ? 'announcement' : 'announcements');
                } else {
                    elLive.textContent = 'Showing ' + list.length + ' ' + noun;
                }
            }

            syncReadMore();
        }

        function render() {
            var nowMs = Date.now();
            var activeCount = 0, pinnedN = 0, urgentN = 0, expiredN = 0;

            for (var i = 0; i < items.length; i++) {
                if (isExpired(items[i], nowMs)) {
                    expiredN++;
                } else {
                    activeCount++;
                    if (items[i].pinned) { pinnedN++; }
                    if (items[i].urgent) { urgentN++; }
                }
            }

            if (mode === 'dashboard') {
                renderDashboard(nowMs, activeCount, pinnedN, urgentN);
            } else {
                renderBoard(nowMs, activeCount, pinnedN, urgentN, expiredN);
            }
        }

        function focusAction(id, action) {
            var btn = root.querySelector('.ann-card[data-id="' + id + '"] [data-action="' + action + '"]');
            if (btn) { btn.focus(); }
        }

        // ---- Toast ----
        function createToastBadge() {
            var wrap = el('span', 'koku-toast-badge');
            wrap.setAttribute('aria-hidden', 'true');
            var img = document.createElement('img');
            img.src = '/images/koku-mascot-badge.svg';
            img.alt = '';
            img.width = 18;
            img.height = 18;
            wrap.appendChild(img);
            return wrap;
        }

        function toast(msg) {
            if (!elToasts) { return; }
            clear(elToasts);
            var t = el('div', 'ann-toast');
            t.appendChild(createToastBadge());
            t.appendChild(el('span', null, msg));
            elToasts.appendChild(t);
            if (toastTimer) { clearTimeout(toastTimer); }
            toastTimer = setTimeout(function () { clear(elToasts); }, 3200);
        }

        // ---- Overlays ----
        function openOverlay(ov, focusEl) {
            if (!ov) { return; }
            lastFocus = document.activeElement;
            ov.hidden = false;
            activeOverlay = ov;
            document.body.classList.add('ann-lock');
            if (focusEl) { setTimeout(function () { focusEl.focus(); }, 0); }
        }

        function closeOverlay() {
            if (!activeOverlay) { return; }
            activeOverlay.hidden = true;
            activeOverlay = null;
            document.body.classList.remove('ann-lock');
            if (lastFocus && document.body.contains(lastFocus)) {
                lastFocus.focus();
            } else {
                var h = $('annHeading') || $('boardTitle') || $('heroTitle');
                if (h && typeof h.focus === 'function') { h.focus(); }
            }
            lastFocus = null;
        }

        function wireOverlay(ov) {
            if (!ov) { return; }
            ov.addEventListener('mousedown', function (e) {
                if (e.target === ov) { closeOverlay(); }
            });
            ov.addEventListener('click', function (e) {
                var t = e.target;
                if (t && t.closest && t.closest('[data-ann-close]')) { closeOverlay(); }
            });
        }

        document.addEventListener('keydown', function (e) {
            if (!activeOverlay) { return; }
            if (e.key === 'Escape') { e.preventDefault(); closeOverlay(); return; }
            if (e.key === 'Tab') {
                var nodes = activeOverlay.querySelectorAll('button:not([disabled]), input:not([disabled]), select, textarea, [href]');
                var f = [];
                for (var i = 0; i < nodes.length; i++) {
                    if (nodes[i].offsetParent !== null) { f.push(nodes[i]); }
                }
                if (!f.length) { return; }
                var first = f[0], last = f[f.length - 1];
                if (e.shiftKey && document.activeElement === first) { e.preventDefault(); last.focus(); }
                else if (!e.shiftKey && document.activeElement === last) { e.preventDefault(); first.focus(); }
            }
        });

        // ---- View modal ----
        function openView(item) {
            var nowMs = Date.now();
            var expired = isExpired(item, nowMs);
            var badges = $('annViewBadges');
            clear(badges);
            if (expired) { badges.appendChild(badge('expired', 'clock', 'Expired')); }
            else if (item.pinned) { badges.appendChild(badge('pinned', 'pin', 'Pinned')); }
            if (item.urgent) { badges.appendChild(badge('urgent', 'alert', 'Urgent')); }
            badges.appendChild(el('span', 'ann-tag', item.tag));
            $('annViewTitle').textContent = item.title;

            var by = $('annViewBy');
            clear(by);
            by.appendChild(el('span', 'ann-author', item.author));
            by.appendChild(roleBadge(item.role));
            by.appendChild(el('span', 'ann-time', fmt(item.ts)));
            var exp = expiryPill(item, nowMs);
            if (exp) { by.appendChild(exp); }

            $('annViewBody').textContent = item.body;
            openOverlay(viewOv, viewOv.querySelector('[data-ann-close]'));
        }

        // ---- Create / Edit modal ----
        var form = $('annForm');
        var fTitle, fTag, fBody, fExpiresAt, fPin, fId, expiryClearBtn;
        var titleErr, bodyErr, expiresErr, titleCount, bodyCount, formHeading, formSubmit;

        function updateTitleCount() {
            if (titleCount && fTitle) {
                titleCount.textContent = fTitle.value.length + ' / ' + TITLE_MAX;
            }
        }

        function updateBodyCount() {
            if (bodyCount && fBody) {
                bodyCount.textContent = fBody.value.length + ' / ' + BODY_MAX;
            }
        }

        function syncExpiryClearBtn() {
            if (expiryClearBtn && fExpiresAt) {
                expiryClearBtn.disabled = !fExpiresAt.value.trim();
            }
        }

        function setError(input, errEl, msg) {
            if (errEl) { errEl.textContent = msg; }
            if (!input) { return; }
            if (msg) { input.setAttribute('aria-invalid', 'true'); input.classList.add('ann-input-invalid'); }
            else { input.removeAttribute('aria-invalid'); input.classList.remove('ann-input-invalid'); }
        }

        function validate() {
            var ok = true;
            var firstBad = null;
            var t = fTitle.value.trim();
            var b = fBody.value.trim();
            var expVal = fExpiresAt.value.trim();

            if (!t) { setError(fTitle, titleErr, 'Title is required.'); ok = false; firstBad = firstBad || fTitle; }
            else if (t.length > TITLE_MAX) { setError(fTitle, titleErr, 'Title must be ' + TITLE_MAX + ' characters or fewer.'); ok = false; firstBad = firstBad || fTitle; }
            else { setError(fTitle, titleErr, ''); }

            if (!b) { setError(fBody, bodyErr, 'Content is required.'); ok = false; firstBad = firstBad || fBody; }
            else if (b.length > BODY_MAX) { setError(fBody, bodyErr, 'Content must be ' + BODY_MAX + ' characters or fewer.'); ok = false; firstBad = firstBad || fBody; }
            else { setError(fBody, bodyErr, ''); }

            if (expVal) {
                var parsed = new Date(expVal);
                if (isNaN(parsed.getTime()) || parsed.getTime() <= Date.now()) {
                    setError(fExpiresAt, expiresErr, 'Expiration date and time must be in the future.');
                    ok = false;
                    firstBad = firstBad || fExpiresAt;
                } else {
                    setError(fExpiresAt, expiresErr, '');
                }
            } else {
                setError(fExpiresAt, expiresErr, '');
            }

            if (!ok && firstBad) { firstBad.focus(); }
            return ok;
        }

        function applyExpiryPreset(preset) {
            if (preset === 'clear') {
                fExpiresAt.value = '';
                setError(fExpiresAt, expiresErr, '');
                syncExpiryClearBtn();
                return;
            }
            var now = new Date();
            var target = new Date(now.getFullYear(), now.getMonth(), now.getDate(), 23, 59, 0, 0);
            if (preset === 'tonight') {
                if (target.getTime() <= now.getTime()) {
                    target.setDate(target.getDate() + 1);
                }
            } else if (preset === 'tomorrow') {
                target.setDate(target.getDate() + 1);
            } else if (preset === 'eow') {
                var day = now.getDay();
                var daysUntilSun = day === 0 ? 7 : 7 - day;
                target.setDate(target.getDate() + daysUntilSun);
            }
            fExpiresAt.value = toLocalInputValue(target);
            setError(fExpiresAt, expiresErr, '');
            syncExpiryClearBtn();
        }

        function openForm(item, focusExpiry) {
            if (!form || !formOv) { return; }
            if (item && !canManageItem(item)) { return; }

            editingId = item ? item.id : 0;
            editingWasExpired = item ? isExpired(item, Date.now()) : false;
            form.reset();
            setError(fTitle, titleErr, '');
            setError(fBody, bodyErr, '');
            setError(fExpiresAt, expiresErr, '');
            fId.value = String(editingId);

            fExpiresAt.min = toLocalInputValue(new Date(Date.now() + 60000));

            if (item) {
                formHeading.textContent = editingWasExpired ? 'Extend / Repost Announcement' : 'Edit Announcement';
                formSubmit.textContent = editingWasExpired ? 'Save & Repost' : 'Save Changes';
                fTitle.value = item.title;
                fTag.value = item.tag;
                fBody.value = item.body;
                form.elements['Priority'].value = item.urgent ? 'Urgent' : 'Normal';
                fPin.checked = !!item.pinned;
                fExpiresAt.value = item.expiresAt ? toLocalInputValue(new Date(item.expiresAt)) : '';
            } else {
                formHeading.textContent = 'Post Announcement';
                formSubmit.textContent = 'Post Announcement';
                form.elements['Priority'].value = 'Normal';
                fExpiresAt.value = '';
            }
            updateTitleCount();
            updateBodyCount();
            syncExpiryClearBtn();
            openOverlay(formOv, focusExpiry ? fExpiresAt : fTitle);
        }

        function nextId() {
            var m = 0;
            items.forEach(function (x) { if (x.id > m) { m = x.id; } });
            return m + 1;
        }

        async function onSubmit(e) {
            e.preventDefault();
            if (!validate()) { return; }

            var expRaw = fExpiresAt.value.trim();
            var expIso = expRaw ? new Date(expRaw).toISOString() : '';
            var url = editingId ? '/Announcements/Edit' : '/Announcements/Create';
            var payload = {
                Id: editingId || 0,
                Title: fTitle.value.trim(),
                Tag: fTag.value,
                Body: fBody.value.trim(),
                Priority: form.elements['Priority'].value,
                IsPinned: fPin.checked ? 'true' : 'false',
                ExpiresAt: expIso
            };

            if (formSubmit) { formSubmit.disabled = true; }
            try {
                var res = await postAnnouncementAction(url, payload);
                if (editingId) {
                    var idx = items.findIndex(function (x) { return x.id === editingId; });
                    if (idx >= 0 && res.item) { items[idx] = res.item; }
                    else if (res.item) { items.unshift(res.item); }
                } else if (res.item) {
                    items.unshift(res.item);
                }

                render();
                if (typeof res.activeCount === 'number') { updateSidebarBadge(res.activeCount); }
                closeOverlay();
                toast(res.message || (editingId ? 'Announcement updated.' : 'Announcement posted.'));
            } catch (err) {
                var field = err && err.field;
                if (field === 'Title') { setError(fTitle, titleErr, err.message); fTitle.focus(); }
                else if (field === 'Body') { setError(fBody, bodyErr, err.message); fBody.focus(); }
                else if (field === 'ExpiresAt') { setError(fExpiresAt, expiresErr, err.message); fExpiresAt.focus(); }
                else { toast((err && err.message) || 'Could not save announcement.'); }
            } finally {
                if (formSubmit) { formSubmit.disabled = false; }
            }
        }

        // ---- Delete modal ----
        function openDelete(item) {
            if (!delOv || !canManageItem(item)) { return; }
            deleteId = item.id;
            $('annDeleteName').textContent = '\u201C' + item.title + '\u201D';
            openOverlay(delOv, $('annDeleteCancel'));
        }

        // ---- Filter chips ----
        function syncChips() {
            if (mode === 'dashboard') {
                if (!dashFilters) { return; }
                var dChips = dashFilters.querySelectorAll('.chip');
                for (var j = 0; j < dChips.length; j++) {
                    var dc = dChips[j];
                    var val = dc.getAttribute('data-filter') || 'All';
                    var active = val === state.tag;
                    dc.classList.toggle('is-active', active);
                    dc.setAttribute('aria-pressed', active ? 'true' : 'false');
                }
                return;
            }
            var chips = root.querySelectorAll('.ann-chip');
            for (var i = 0; i < chips.length; i++) {
                var c = chips[i];
                var on = c.hasAttribute('data-priority')
                    ? c.getAttribute('data-priority') === state.priority
                    : c.getAttribute('data-tag') === state.tag;
                c.classList.toggle('ann-chip-active', on);
                c.setAttribute('aria-pressed', on ? 'true' : 'false');
            }
        }

        function clearFilters() {
            state.search = ''; state.priority = 'all'; state.tag = 'All';
            if (elSearch) { elSearch.value = ''; }
            syncChips();
            render();
        }

        async function togglePinItem(item) {
            try {
                var res = await postAnnouncementAction('/Announcements/TogglePin', { id: item.id });
                var idx = items.findIndex(function (x) { return x.id === item.id; });
                if (idx >= 0 && res.item) { items[idx] = res.item; }
                render();
                if (typeof res.activeCount === 'number') { updateSidebarBadge(res.activeCount); }
                focusAction(item.id, 'pin');
                toast(res.message || (item.pinned ? 'Announcement unpinned.' : 'Announcement pinned.'));
            } catch (err) {
                toast((err && err.message) || 'Could not update pin state.');
            }
        }

        function handleAction(action, item) {
            if (action === 'view' && item) { openView(item); }
            else if (action === 'post' && CAN_MANAGE) { openForm(null, false); }
            else if (action === 'clear') { clearFilters(); }
            else if (!CAN_MANAGE || !item || !canManageItem(item)) { return; }
            else if (action === 'edit') { openForm(item, false); }
            else if (action === 'extend') { openForm(item, true); }
            else if (action === 'delete') { openDelete(item); }
            else if (action === 'pin') { togglePinItem(item); }
        }

        // ---- Wire events ----
        root.addEventListener('click', function (e) {
            var t = e.target;
            if (!t || !t.closest) { return; }

            var btn = t.closest('[data-action]');
            if (btn && root.contains(btn) && !btn.closest('.ann-overlay')) {
                var act = btn.getAttribute('data-action') || '';
                if (btn.tagName === 'A' && act === 'post') {
                    e.preventDefault();
                }
                var ownerCard = btn.closest('.ann-card');
                var ownerItem = ownerCard ? find(parseInt(ownerCard.getAttribute('data-id') || '0', 10)) : null;
                handleAction(act, ownerItem);
                return;
            }

            if (mode === 'dashboard') {
                var dashChip = t.closest('#annFilters .chip');
                if (dashChip) {
                    state.tag = dashChip.getAttribute('data-filter') || 'All';
                    syncChips();
                    render();
                    return;
                }
            } else {
                var boardChip = t.closest('.ann-chip');
                if (boardChip) {
                    if (boardChip.hasAttribute('data-priority')) { state.priority = boardChip.getAttribute('data-priority') || 'all'; }
                    else { state.tag = boardChip.getAttribute('data-tag') || 'All'; }
                    syncChips();
                    render();
                    return;
                }
            }

            var card = t.closest('.ann-card');
            if (card && root.contains(card) && !t.closest('button') && !t.closest('a')) {
                var item = find(parseInt(card.getAttribute('data-id') || '0', 10));
                if (item) { openView(item); }
            }
        });

        if (elSearch) {
            elSearch.addEventListener('input', function () {
                state.search = elSearch.value;
                render();
            });
        }

        if (elSort) {
            elSort.addEventListener('change', function () {
                state.sort = elSort.value || 'newest';
                render();
            });
        }

        window.addEventListener('resize', function () {
            if (resizeTimer) { clearTimeout(resizeTimer); }
            resizeTimer = setTimeout(syncReadMore, 100);
        });

        wireOverlay(viewOv);

        if (CAN_MANAGE && formOv && delOv && form) {
            fTitle = $('annFieldTitle');
            fTag = $('annFieldTag');
            fBody = $('annFieldBody');
            fExpiresAt = $('annFieldExpiresAt');
            fPin = $('annFieldPin');
            fId = $('annFieldId');
            expiryClearBtn = $('annExpiryClearBtn');
            titleErr = $('annTitleErr');
            bodyErr = $('annBodyErr');
            expiresErr = $('annExpiresErr');
            titleCount = $('annTitleCount');
            bodyCount = $('annBodyCount');
            formHeading = $('annFormTitle');
            formSubmit = $('annFormSubmit');

            wireOverlay(formOv);
            wireOverlay(delOv);

            form.addEventListener('submit', onSubmit);
            fTitle.addEventListener('input', function () {
                updateTitleCount();
                if (fTitle.value.trim()) { setError(fTitle, titleErr, ''); }
            });
            fBody.addEventListener('input', function () {
                updateBodyCount();
                if (fBody.value.trim()) { setError(fBody, bodyErr, ''); }
            });
            fExpiresAt.addEventListener('input', function () {
                setError(fExpiresAt, expiresErr, '');
                syncExpiryClearBtn();
            });
            fExpiresAt.addEventListener('change', syncExpiryClearBtn);

            form.addEventListener('click', function (e) {
                var t = e.target;
                if (!t || !t.closest) { return; }
                var presetBtn = t.closest('[data-expiry-preset]');
                if (presetBtn && !presetBtn.disabled) {
                    applyExpiryPreset(presetBtn.getAttribute('data-expiry-preset') || '');
                }
            });

            var deleteConfirmBtn = $('annDeleteConfirm');
            if (deleteConfirmBtn) {
                deleteConfirmBtn.addEventListener('click', async function () {
                    var target = find(deleteId);
                    if (!target || !canManageItem(target)) {
                        deleteId = 0;
                        closeOverlay();
                        return;
                    }

                    deleteConfirmBtn.disabled = true;
                    try {
                        var res = await postAnnouncementAction('/Announcements/Delete', { id: deleteId });
                        items = items.filter(function (x) { return x.id !== deleteId; });
                        render();
                        if (typeof res.activeCount === 'number') { updateSidebarBadge(res.activeCount); }
                        closeOverlay();
                        toast(res.message || 'Announcement deleted.');
                    } catch (err) {
                        toast((err && err.message) || 'Could not delete announcement.');
                    } finally {
                        deleteConfirmBtn.disabled = false;
                        deleteId = 0;
                    }
                });
            }
        }

        render();
    }

    window.KokuAnnouncements = { init: init };
})(window, document);
