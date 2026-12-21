(function (window, document) {
    'use strict';

    var TITLE_MAX = 120;
    var NOTES_MAX = 500;
    var WEEK_START_HOUR = 7;   // 7:00 AM
    var WEEK_END_HOUR = 22;    // 10:00 PM (includes COMP 019 4:00-9:00 PM with margin)
    var HOUR_PX = 52;
    var MAX_CELL_ITEMS = 3;

    var DAY_KEYS = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];
    var DAY_FULL = {
        Mon: 'Monday', Tue: 'Tuesday', Wed: 'Wednesday',
        Thu: 'Thursday', Fri: 'Friday', Sat: 'Saturday', Sun: 'Sunday'
    };
    var MONTHS_LONG = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];
    var MONTHS_SHORT = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

    // Static SVG icons only (all user strings use textContent for XSS safety).
    var ICON = {
        clock: '<svg viewBox="0 0 24 24" focusable="false"><circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/></svg>',
        pin: '<svg viewBox="0 0 24 24" focusable="false"><path d="M12 21s-6-5.2-6-10a6 6 0 1112 0c0 4.8-6 10-6 10z"/><circle cx="12" cy="11" r="2.2"/></svg>',
        user: '<svg viewBox="0 0 24 24" focusable="false"><circle cx="12" cy="8" r="3.5"/><path d="M5 20c.8-3.6 3.5-5.5 7-5.5s6.2 1.9 7 5.5"/></svg>',
        edit: '<svg viewBox="0 0 24 24" focusable="false"><path d="M12 20h9M16.5 3.5a2.1 2.1 0 013 3L7 19l-4 1 1-4 12.5-12.5z"/></svg>',
        trash: '<svg viewBox="0 0 24 24" focusable="false"><path d="M3 6h18M8 6V4h8v2M19 6l-1 14H6L5 6M10 11v6M14 11v6"/></svg>',
        plus: '<svg viewBox="0 0 24 24" focusable="false"><path d="M12 5v14M5 12h14"/></svg>',
        check: '<svg viewBox="0 0 24 24" focusable="false"><path d="M20 6L9 17l-5-5"/></svg>',
        circle: '<svg viewBox="0 0 24 24" focusable="false"><circle cx="12" cy="12" r="8.5"/></svg>',
        checkCircle: '<svg viewBox="0 0 24 24" focusable="false"><circle cx="12" cy="12" r="9"/><path d="M9 12l2 2 4-4"/></svg>',
        exam: '<svg viewBox="0 0 24 24" focusable="false"><path d="M4 19.5A2.5 2.5 0 016.5 17H20"/><path d="M6.5 2H20v20H6.5A2.5 2.5 0 014 19.5v-15A2.5 2.5 0 016.5 2z"/></svg>',
        calendar: '<svg viewBox="0 0 24 24" focusable="false"><rect x="3.5" y="5" width="17" height="15.5" rx="2.5"/><path d="M8 3v4M16 3v4M3.5 10h17"/></svg>',
        checklist: '<svg viewBox="0 0 24 24" focusable="false"><rect x="5" y="4" width="14" height="17" rx="2.5"/><path d="M9 4.5h6M9 11l1.8 1.8L14.5 9M9 17h6"/></svg>',
        search: '<svg viewBox="0 0 24 24" focusable="false"><circle cx="11" cy="11" r="7"/><path d="M21 21l-4.3-4.3"/></svg>',
        restore: '<svg viewBox="0 0 24 24" focusable="false"><path d="M3 12a9 9 0 103-6.7L3 8"/><path d="M3 3v5h5"/></svg>',
        updated: '<svg viewBox="0 0 24 24" focusable="false"><path d="M21 12a9 9 0 11-3-6.7L21 8"/><path d="M21 3v5h-5"/></svg>',
        slash: '<svg viewBox="0 0 24 24" focusable="false"><circle cx="12" cy="12" r="9"/><path d="M5.6 5.6l12.8 12.8"/></svg>',
        info: '<svg viewBox="0 0 24 24" focusable="false"><circle cx="12" cy="12" r="9"/><path d="M12 16v-4M12 8h.01"/></svg>'
    };

    var ymdManilaFmt = new Intl.DateTimeFormat('en-CA', {
        timeZone: 'Asia/Manila', year: 'numeric', month: '2-digit', day: '2-digit'
    });
    var timeManilaFmt = new Intl.DateTimeFormat('en-PH', {
        timeZone: 'Asia/Manila', hour: 'numeric', minute: '2-digit'
    });
    var hm24ManilaFmt = new Intl.DateTimeFormat('en-GB', {
        timeZone: 'Asia/Manila', hour: '2-digit', minute: '2-digit', hour12: false
    });
    var dueDayFmt = new Intl.DateTimeFormat('en-PH', {
        timeZone: 'Asia/Manila', weekday: 'short', month: 'short', day: 'numeric'
    });

    function $(id) { return document.getElementById(id); }

    function el(tag, cls, text) {
        var n = document.createElement(tag);
        if (cls) { n.className = cls; }
        if (text !== undefined && text !== null) { n.textContent = text; }
        return n;
    }

    function ico(name, extra) {
        var s = el('span', 'cal-ico' + (extra ? ' ' + extra : ''));
        s.setAttribute('aria-hidden', 'true');
        s.innerHTML = ICON[name];
        return s;
    }

    function clear(node) { if (node) { node.textContent = ''; } }
    function pad2(n) { return n < 10 ? '0' + n : String(n); }

    // Pure calendar date helpers (zero local/UTC off-by-one drift)
    function fromYmd(ymd) {
        var p = String(ymd || '').split('-');
        if (p.length !== 3) { return new Date(2026, 11, 18); }
        return new Date(parseInt(p[0], 10), parseInt(p[1], 10) - 1, parseInt(p[2], 10));
    }

    function toYmd(d) {
        return d.getFullYear() + '-' + pad2(d.getMonth() + 1) + '-' + pad2(d.getDate());
    }

    function addDays(d, n) {
        return new Date(d.getFullYear(), d.getMonth(), d.getDate() + n);
    }

    function diffYmdDays(ymdA, ymdB) {
        var a = fromYmd(ymdA), b = fromYmd(ymdB);
        var ua = Date.UTC(a.getFullYear(), a.getMonth(), a.getDate());
        var ub = Date.UTC(b.getFullYear(), b.getMonth(), b.getDate());
        return Math.round((ua - ub) / 86400000);
    }

    function dayKeyOf(d) { return DAY_KEYS[(d.getDay() + 6) % 7]; }
    function mondayOfWeek(d) { return addDays(d, -((d.getDay() + 6) % 7)); }

    function parseMinutes(hhmm) {
        var p = String(hhmm || '').split(':');
        if (p.length < 2) { return 0; }
        return (parseInt(p[0], 10) || 0) * 60 + (parseInt(p[1], 10) || 0);
    }

    function fmtClock(hhmm) {
        var mins = parseMinutes(hhmm);
        var h24 = Math.floor(mins / 60) % 24;
        var m = mins % 60;
        var ampm = h24 >= 12 ? 'PM' : 'AM';
        var h12 = h24 % 12 || 12;
        return h12 + ':' + pad2(m) + ' ' + ampm;
    }

    function compactClock(hhmm, omitMeridiemOnMinutes) {
        var mins = parseMinutes(hhmm);
        var h24 = Math.floor(mins / 60) % 24;
        var m = mins % 60;
        var suf = h24 >= 12 ? 'p' : 'a';
        var h12 = h24 % 12 || 12;
        if (m === 0) { return h12 + suf; }
        return omitMeridiemOnMinutes ? (h12 + ':' + pad2(m)) : (h12 + ':' + pad2(m) + suf);
    }

    function modalityFullLabel(mod) {
        if (mod === 'Async') { return 'Asynchronous'; }
        if (mod === 'Online') { return 'Online'; }
        return 'F2F';
    }

    function sessionVariant(mod) {
        if (mod === 'Async') { return 'async'; }
        if (mod === 'Online') { return 'online'; }
        return 'f2f';
    }

    function fmtDateLong(ymd) {
        var d = fromYmd(ymd);
        return DAY_FULL[dayKeyOf(d)] + ', ' + MONTHS_LONG[d.getMonth()] + ' ' + d.getDate() + ', ' + d.getFullYear();
    }

    function fmtDateShort(ymd) {
        var d = fromYmd(ymd);
        return dayKeyOf(d) + ', ' + MONTHS_SHORT[d.getMonth()] + ' ' + d.getDate();
    }

    function fmtMonthDay(ymd) {
        var d = fromYmd(ymd);
        return MONTHS_SHORT[d.getMonth()] + ' ' + d.getDate();
    }

    function isoToYmd(iso) {
        var d = new Date(iso);
        return isNaN(d.getTime()) ? '' : ymdManilaFmt.format(d);
    }

    function isoToHm24(iso) {
        var d = new Date(iso);
        if (isNaN(d.getTime())) { return '23:59'; }
        var s = hm24ManilaFmt.format(d);
        return s === '24:00' ? '00:00' : s;
    }

    function isoToManilaInputValue(iso) {
        if (!iso) { return ''; }
        var ymd = isoToYmd(iso);
        var hm = isoToHm24(iso);
        return (ymd && hm) ? (ymd + 'T' + hm) : '';
    }

    function parseManilaLocalToIso(raw) {
        var s = String(raw || '').trim();
        if (!s) { return ''; }
        // Normalize datetime-local ("YYYY-MM-DDTHH:mm") explicitly as Asia/Manila (+08:00).
        if (/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/.test(s)) {
            return new Date(s + ':00+08:00').toISOString();
        }
        if (/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}$/.test(s)) {
            return new Date(s + '+08:00').toISOString();
        }
        var d = new Date(s);
        return isNaN(d.getTime()) ? '' : d.toISOString();
    }

    function manilaDateTimeToIso(ymd, hhmm) {
        var hm = String(hhmm || '09:00').trim();
        if (hm.length === 5) { hm += ':00'; }
        return new Date(String(ymd) + 'T' + hm + '+08:00').toISOString();
    }

    function toLocalInputValue(date) {
        if (!date || isNaN(date.getTime())) { return ''; }
        return date.getFullYear() + '-' + pad2(date.getMonth() + 1) + '-' + pad2(date.getDate()) +
            'T' + pad2(date.getHours()) + ':' + pad2(date.getMinutes());
    }

    function fmtDueDetail(iso) {
        if (!iso) { return 'No deadline'; }
        var d = new Date(iso);
        if (isNaN(d.getTime())) { return ''; }
        return dueDayFmt.format(d) + ' \u00B7 ' + timeManilaFmt.format(d);
    }

    function computeCountdown(dueIso, nowDate, todayYmd) {
        if (!dueIso) { return { label: '', tone: 'week' }; }
        var due = new Date(dueIso);
        if (isNaN(due.getTime())) { return { label: '', tone: 'week' }; }
        if (due.getTime() <= nowDate.getTime()) { return { label: 'Overdue', tone: 'overdue' }; }
        var diff = diffYmdDays(isoToYmd(dueIso), todayYmd);
        if (diff <= 0) { return { label: 'Due Today', tone: 'soon' }; }
        if (diff === 1) { return { label: 'Due Tomorrow', tone: 'soon' }; }
        if (diff <= 6) { return { label: 'Due ' + dayKeyOf(fromYmd(isoToYmd(dueIso))), tone: 'week' }; }
        var d = fromYmd(isoToYmd(dueIso));
        return { label: 'Due ' + MONTHS_SHORT[d.getMonth()] + ' ' + d.getDate(), tone: 'week' };
    }

    // Side-by-side column layout for overlapping timed events in Week View
    function layoutOverlaps(eventsList) {
        if (!eventsList.length) { return []; }
        var sorted = eventsList.slice().sort(function (a, b) {
            if (a.startMin !== b.startMin) { return a.startMin - b.startMin; }
            return (b.endMin - b.startMin) - (a.endMin - a.startMin);
        });

        var clusters = [];
        var curCluster = [];
        var clusterEnd = -1;

        sorted.forEach(function (ev) {
            if (!curCluster.length || ev.startMin < clusterEnd) {
                curCluster.push(ev);
                if (ev.endMin > clusterEnd) { clusterEnd = ev.endMin; }
            } else {
                clusters.push(curCluster);
                curCluster = [ev];
                clusterEnd = ev.endMin;
            }
        });
        if (curCluster.length) { clusters.push(curCluster); }

        var positioned = [];
        clusters.forEach(function (cluster) {
            var cols = [];
            cluster.forEach(function (ev) {
                var placedCol = -1;
                for (var c = 0; c < cols.length; c++) {
                    if (cols[c] <= ev.startMin) {
                        placedCol = c;
                        cols[c] = ev.endMin;
                        break;
                    }
                }
                if (placedCol === -1) {
                    placedCol = cols.length;
                    cols.push(ev.endMin);
                }
                ev._col = placedCol;
            });
            var totalCols = cols.length || 1;
            cluster.forEach(function (ev) {
                positioned.push({ item: ev, col: ev._col, totalCols: totalCols });
            });
        });

        return positioned;
    }

    function init(cfg) {
        var root = $(cfg.rootId || 'calPage');
        if (!root) { return; }

        var CAN_MANAGE_CLASS = !!cfg.canManageClass;
        var ME = {
            name: (cfg.me && cfg.me.name) || '',
            role: (cfg.me && cfg.me.role) || 'Student'
        };
        var TODAY_YMD = cfg.todayIsoDate || '2026-12-18';
        var TODAY_DATE = fromYmd(TODAY_YMD);
        var refNow = cfg.referenceNowIso ? new Date(cfg.referenceNowIso) : new Date(2026, 11, 18, 9, 0, 0);
        if (isNaN(refNow.getTime())) { refNow = new Date(); }

        var TOKEN_URL = cfg.tokenUrl || '/api/calendar/antiforgery';
        var CALENDAR_API_URL = String(cfg.calendarApiUrl || '/api/calendar').replace(/\/+$/, '');
        var TODOS_API_URL = String(cfg.tasksUrl || '/api/todos/').replace(/\/+$/, '');
        var SCHED_BODY_PREFIX = '<!--KOKU_SCHED_V1:';
        var SCHED_BODY_SUFFIX = '-->';

        var schedule = Array.isArray(cfg.schedule) ? cfg.schedule.slice() : [];
        var exceptions = Array.isArray(cfg.exceptions) ? cfg.exceptions.slice() : [];
        var events = Array.isArray(cfg.events) ? cfg.events.slice() : [];
        var tasks = Array.isArray(cfg.tasks) ? cfg.tasks.slice() : [];

        async function fetchAntiforgery() {
            var res = await fetch(TOKEN_URL, { cache: 'no-store', redirect: 'error' });
            if (!res.ok) { throw new Error('Session verification failed. Please refresh the page.'); }
            return await res.json();
        }

        async function apiPostJson(url, payload) {
            var security = await fetchAntiforgery();
            var headers = {};
            headers[security.headerName] = security.requestToken;
            if (payload !== undefined) { headers['Content-Type'] = 'application/json'; }
            var res = await fetch(url, {
                method: 'POST',
                headers: headers,
                body: payload !== undefined ? JSON.stringify(payload) : undefined,
                redirect: 'error'
            });
            if (!res.ok) {
                var errMsg = 'Could not save changes. Please try again.';
                try {
                    var errBody = await res.json();
                    if (errBody && errBody.message) { errMsg = errBody.message; }
                    else if (errBody && errBody.title) { errMsg = errBody.title; }
                } catch (_) { }
                throw new Error(errMsg);
            }
            if (res.status === 204) { return null; }
            var txt = await res.text();
            return txt ? JSON.parse(txt) : null;
        }

        function anchorYmdForDayKey(dayKey) {
            var mon = mondayOfWeek(TODAY_DATE);
            var idx = DAY_KEYS.indexOf(dayKey);
            return toYmd(addDays(mon, idx >= 0 ? idx : 0));
        }

        function getSessionExceptions(sessionId) {
            return exceptions.filter(function (ex) { return ex.scheduleEntryId === sessionId; });
        }

        function buildSchedulePayload(session, sessionExceptions) {
            var anchorYmd = (session.recurrence === 'OneTime' && session.startDate)
                ? session.startDate
                : anchorYmdForDayKey(session.dayKey);
            var meta = {
                recurrence: session.recurrence || 'Weekly',
                dayKey: session.dayKey || 'Mon',
                startDate: session.recurrence === 'OneTime' ? (session.startDate || anchorYmd) : null,
                startTime: session.startTime || '09:00',
                endTime: session.endTime || '11:00',
                modality: session.modality || 'F2F',
                location: session.location || '',
                instructor: session.instructor || '',
                notes: session.notes || '',
                exceptions: (sessionExceptions || []).map(function (ex) {
                    return {
                        id: ex.id || 0,
                        scheduleEntryId: session.id || 0,
                        originalDate: ex.originalDate,
                        status: ex.status,
                        newDate: ex.newDate || null,
                        newStartTime: ex.newStartTime || null,
                        newEndTime: ex.newEndTime || null,
                        newModality: ex.newModality || null,
                        newLocation: ex.newLocation !== undefined ? ex.newLocation : null,
                        newInstructor: ex.newInstructor !== undefined ? ex.newInstructor : null,
                        newNotes: ex.newNotes !== undefined ? ex.newNotes : null,
                        reason: ex.reason || null,
                        updatedByUserName: ex.updatedBy || ME.name,
                        updatedAt: ex.updatedAt || new Date().toISOString()
                    };
                })
            };
            return {
                title: session.courseTitle,
                courseCode: (!session.courseCode || session.courseCode === 'General') ? null : session.courseCode,
                startTime: manilaDateTimeToIso(anchorYmd, session.startTime || '09:00'),
                endTime: manilaDateTimeToIso(anchorYmd, session.endTime || '11:00'),
                body: SCHED_BODY_PREFIX + JSON.stringify(meta) + SCHED_BODY_SUFFIX
            };
        }

        async function persistSession(session) {
            var payload = buildSchedulePayload(session, getSessionExceptions(session.id));
            return await apiPostJson(CALENDAR_API_URL + '/' + session.id + '/update', payload);
        }

        // RBAC ownership rules (enforced server-side by CalendarService & ToDoService):
        // - Student: read-only on classes; full CRUD on own personal tasks.
        // - Officer: full CRUD on own personal tasks + own non-Admin class deadlines & schedules.
        // - Admin: full control over all Class/Schedule items + own personal tasks.
        function isOwner(item) {
            return String(item.author || '').trim().toLowerCase() === String(ME.name).trim().toLowerCase();
        }

        function canManageTask(task) {
            if (!task) { return false; }
            if (typeof task.canManage === 'boolean') { return task.canManage; }
            if (task.scope === 'Personal') { return true; }
            if (ME.role === 'Admin') { return true; }
            if (ME.role === 'Officer') {
                return String(task.role || '').toLowerCase() !== 'admin' && isOwner(task);
            }
            return false;
        }

        function canManageSeries(session) {
            if (!session || !CAN_MANAGE_CLASS) { return false; }
            if (typeof session.canManage === 'boolean') { return session.canManage; }
            if (ME.role === 'Admin') { return true; }
            if (ME.role === 'Officer') {
                return String(session.role || '').toLowerCase() !== 'admin' && isOwner(session);
            }
            return false;
        }

        function canOverrideSession(session) {
            return canManageSeries(session);
        }

        function canRestoreException(session, ex) {
            return canManageSeries(session);
        }

        var defaultView = window.innerWidth < 768 ? 'agenda' : 'month';

        var state = {
            view: defaultView,
            cursor: new Date(TODAY_DATE.getFullYear(), TODAY_DATE.getMonth(), TODAY_DATE.getDate()),
            highlightYmd: '',
            filterSubject: 'All',
            filterModality: 'All',
            showClasses: true,
            showDeadlines: true,
            showPersonal: true,
            showHolidays: true,
            showCancelled: false,
            railTab: 'pending',
            railScope: 'all',
            railSearch: ''
        };

        var activeOverlay = null;
        var lastFocus = null;
        var editingKind = 'task';
        var editingId = 0;
        var editingOccDate = '';
        var editingOrigDate = '';
        var editingIsRecurring = false;
        var instructorManuallyEdited = false;
        var lastAutoFilledInstructor = '';
        var deleteTarget = null;
        var cancelTarget = null; // { session, occDate, origDate }
        var dayModalYmd = TODAY_YMD;
        var toastTimer = null;

        // DOM references
        var elRangeTitle = $('calRangeTitle');
        var elGridHost = $('calGridHost');
        var elFilterBtn = $('calFilterBtn');
        var elFilterPopover = $('calFilterPopover');
        var elFilterBadge = $('calFilterBadge');
        var elFilterSubject = $('calFilterSubject');
        var elFilterResetBtn = $('calFilterResetBtn');
        var cbClasses = $('calToggleClasses');
        var cbDeadlines = $('calToggleDeadlines');
        var cbPersonal = $('calTogglePersonal');
        var cbHolidays = $('calToggleHolidays');
        var cbCancelled = $('calToggleCancelled');

        var elRailSummary = $('calRailSummary');
        var elTabPending = $('calTabPendingCount');
        var elTabMissing = $('calTabMissingCount');
        var elTabDone = $('calTabDoneCount');
        var elTaskSearch = $('calTaskSearch');
        var elTaskList = $('calTaskList');
        var elTaskEmpty = $('calTaskEmpty');
        var elToasts = $('calToasts');

        var detailOv = $('calDetailOverlay');
        var dayOv = $('calDayOverlay');
        var formOv = $('calFormOverlay');
        var cancelOv = $('calCancelOverlay');
        var delOv = $('calDeleteOverlay');

        var form = $('calForm');
        var fId = $('calFieldId');
        var fOrigDate = $('calFieldOriginalDate');
        var fTitle = $('calFieldTitle');
        var fTitleLabel = $('calTitleLabel');
        var fCourse = $('calFieldCourse');
        var fDueAt = $('calFieldDueAt');
        var fRecurrence = $('calFieldRecurrence');
        var fDay = $('calFieldDay');
        var fStartDate = $('calFieldStartDate');
        var fStartTime = $('calFieldStartTime');
        var fEndTime = $('calFieldEndTime');
        var fLocation = $('calFieldLocation');
        var fLocationLabel = $('calLocationLabel');
        var fInstructor = $('calFieldInstructor');
        var fReason = $('calFieldReason');
        var fNotes = $('calFieldNotes');
        var fUrgent = $('calFieldUrgent');

        var elDueGroup = $('calDueGroup');
        var elSchedWhenGroup = $('calSchedWhenGroup');
        var elSchedFields = $('calScheduleFields');
        var elDaySelectWrap = $('calDaySelectWrap');
        var elOneTimeDateWrap = $('calOneTimeDateWrap');
        var elUrgentWrap = $('calUrgentWrap');
        var elTypeFieldset = $('calTypeFieldset');
        var elEditScopeWrap = $('calEditScopeWrap');
        var elScopeSingleLabel = $('calScopeSingleLabel');
        var elScopeAllOpt = $('calScopeAllOpt');
        var elReasonWrap = $('calReasonWrap');
        var elDueClearBtn = $('calDueClearBtn');

        var titleErr = $('calTitleErr');
        var dueErr = $('calDueErr');
        var dateErr = $('calDateErr');
        var timeErr = $('calTimeErr');
        var locErr = $('calLocErr');
        var notesErr = $('calNotesErr');
        var titleCount = $('calTitleCount');
        var notesCount = $('calNotesCount');
        var formHeading = $('calFormTitle');
        var formSubmit = $('calFormSubmit');

        function currentNow() {
            var live = new Date();
            return Math.abs(live.getTime() - refNow.getTime()) > 12 * 3600000 ? refNow : live;
        }

        function findTask(id) {
            for (var i = 0; i < tasks.length; i++) { if (tasks[i].id === id) { return tasks[i]; } }
            return null;
        }

        function findSession(id) {
            for (var i = 0; i < schedule.length; i++) { if (schedule[i].id === id) { return schedule[i]; } }
            return null;
        }

        function findEvent(id) {
            for (var i = 0; i < events.length; i++) { if (events[i].id === id) { return events[i]; } }
            return null;
        }

        function findException(sessionId, origDate) {
            for (var i = exceptions.length - 1; i >= 0; i--) {
                if (exceptions[i].scheduleEntryId === sessionId && exceptions[i].originalDate === origDate) {
                    return exceptions[i];
                }
            }
            return null;
        }

        function upsertException(data) {
            for (var i = 0; i < exceptions.length; i++) {
                if (exceptions[i].scheduleEntryId === data.scheduleEntryId && exceptions[i].originalDate === data.originalDate) {
                    data.id = exceptions[i].id;
                    exceptions[i] = data;
                    return data;
                }
            }
            data.id = nextId(exceptions);
            exceptions.push(data);
            return data;
        }

        function removeException(sessionId, origDate) {
            var before = exceptions.length;
            exceptions = exceptions.filter(function (ex) {
                return !(ex.scheduleEntryId === sessionId && ex.originalDate === origDate);
            });
            return exceptions.length !== before;
        }

        function nextId(list) {
            var m = 0;
            list.forEach(function (x) { if (x.id > m) { m = x.id; } });
            return m + 1;
        }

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

        function toast(msg, failed) {
            if (!elToasts) { return; }
            clear(elToasts);
            var t = el('div', 'cal-toast');
            if (!failed) { t.appendChild(createToastBadge()); }
            t.appendChild(el('span', null, msg));
            elToasts.appendChild(t);
            if (toastTimer) { clearTimeout(toastTimer); }
            toastTimer = setTimeout(function () { clear(elToasts); }, 2800);
        }

        // ---- Unified item & per-date override projection ----
        function subjectMatches(code) {
            return state.filterSubject === 'All' || code === state.filterSubject;
        }

        function isNoClassDate(ymd) {
            for (var i = 0; i < events.length; i++) {
                var ev = events[i];
                if (ev.isNoClass && ymd >= ev.startDate && ymd <= ev.endDate) { return true; }
            }
            return false;
        }

        function getHiddenCancelledForDate(ymd) {
            if (state.showCancelled || !state.showClasses || isNoClassDate(ymd)) { return []; }
            var dk = dayKeyOf(fromYmd(ymd));
            var out = [];
            schedule.forEach(function (s) {
                if (s.recurrence === 'OneTime' || s.dayKey !== dk) { return; }
                if (!subjectMatches(s.courseCode)) { return; }
                if (state.filterModality !== 'All' && s.modality !== state.filterModality) { return; }
                var ex = findException(s.id, ymd);
                if (!ex) { return; }
                if (ex.status === 'Cancelled') {
                    out.push({ session: s, ex: ex, kind: 'cancelled', origDate: ymd });
                } else if (ex.status === 'Modified' && ex.newDate && ex.newDate !== ymd) {
                    out.push({ session: s, ex: ex, kind: 'moved', origDate: ymd, movedToDate: ex.newDate });
                }
            });
            return out;
        }

        function buildCancelledFooterNote(hiddenList, onRestored) {
            var box = el('div', 'cal-cancelled-note' + (hiddenList.length === 1 ? ' is-single' : ''));
            var count = hiddenList.length;
            var cancelledOnly = hiddenList.filter(function (x) { return x.kind === 'cancelled'; });
            var headingTxt = cancelledOnly.length === count
                ? (count === 1 ? '1 cancelled class' : count + ' cancelled classes')
                : (count === 1 ? '1 moved class' : count + ' cancelled / moved classes');

            function formatSummary(item) {
                var summary = item.session.courseCode;
                if (item.kind === 'moved') {
                    summary += ' (Moved to ' + fmtMonthDay(item.movedToDate) + (item.ex.reason ? ' \u00B7 ' + item.ex.reason : '') + ')';
                } else if (item.ex.reason) {
                    summary += ' (' + item.ex.reason + ')';
                }
                return summary;
            }

            function makeRestoreBtn(item) {
                var btn = el('button', 'cal-cancelled-restore-btn', item.kind === 'cancelled' ? 'Restore' : 'Revert');
                btn.type = 'button';
                btn.addEventListener('click', async function () {
                    btn.disabled = true;
                    var prevExceptions = exceptions.slice();
                    if (!removeException(item.session.id, item.origDate)) { btn.disabled = false; return; }
                    try {
                        await persistSession(item.session);
                        renderAll();
                        toast(item.kind === 'cancelled' ? 'Class session restored.' : 'Reverted to weekly default.');
                        if (typeof onRestored === 'function') { onRestored(); }
                    } catch (err) {
                        exceptions = prevExceptions;
                        renderAll();
                        toast((err && err.message) || 'Could not restore class session.', true);
                    } finally {
                        btn.disabled = false;
                    }
                });
                return btn;
            }

            if (count === 1) {
                var only = hiddenList[0];
                var singleRow = el('div', 'cal-cancelled-note-row');
                var left = el('span', 'cal-cancelled-note-inline');
                left.appendChild(ico('slash', 'cal-cancelled-note-ico'));
                left.appendChild(el('span', 'cal-cancelled-note-txt', headingTxt + ' \u00B7 ' + formatSummary(only)));
                singleRow.appendChild(left);
                if (canRestoreException(only.session, only.ex)) {
                    singleRow.appendChild(makeRestoreBtn(only));
                }
                box.appendChild(singleRow);
                return box;
            }

            var head = el('div', 'cal-cancelled-note-head');
            head.appendChild(ico('slash', 'cal-cancelled-note-ico'));
            head.appendChild(el('span', 'cal-cancelled-note-label', headingTxt));
            box.appendChild(head);

            var rows = el('div', 'cal-cancelled-note-rows');
            hiddenList.forEach(function (item) {
                var r = el('div', 'cal-cancelled-note-row');
                r.appendChild(el('span', 'cal-cancelled-note-txt', formatSummary(item)));
                if (canRestoreException(item.session, item.ex)) {
                    r.appendChild(makeRestoreBtn(item));
                }
                rows.appendChild(r);
            });
            box.appendChild(rows);
            return box;
        }

        function resolveSessionOnDate(s, ymd, ex) {
            var startTime = (ex && ex.status === 'Modified' && ex.newStartTime) ? ex.newStartTime : s.startTime;
            var endTime = (ex && ex.status === 'Modified' && ex.newEndTime) ? ex.newEndTime : s.endTime;
            var modality = (ex && ex.status === 'Modified' && ex.newModality) ? ex.newModality : s.modality;
            var location = (ex && ex.status === 'Modified' && ex.newLocation !== null && ex.newLocation !== undefined) ? ex.newLocation : s.location;
            var instructor = (ex && ex.status === 'Modified' && ex.newInstructor !== null && ex.newInstructor !== undefined) ? ex.newInstructor : s.instructor;
            var notes = (ex && ex.status === 'Modified' && ex.newNotes !== null && ex.newNotes !== undefined) ? ex.newNotes : s.notes;
            return {
                startTime: startTime,
                endTime: endTime,
                modality: modality,
                location: location,
                instructor: instructor,
                notes: notes
            };
        }

        function getDayEntries(ymd, excludeSpanEvents) {
            var list = [];
            var d = fromYmd(ymd);
            var dk = dayKeyOf(d);
            var noRegularClass = isNoClassDate(ymd);

            // 1. Holidays & Special Events
            events.forEach(function (ev) {
                if (ymd < ev.startDate || ymd > ev.endDate) { return; }
                if (ev.kind === 'Holiday') {
                    if (!state.showHolidays || !subjectMatches('General')) { return; }
                } else {
                    if (!state.showDeadlines || !subjectMatches(ev.courseCode || 'General')) { return; }
                }
                var isMulti = ev.startDate !== ev.endDate;
                if (excludeSpanEvents && isMulti) { return; }
                list.push({
                    entryType: 'event',
                    refId: ev.id,
                    variant: ev.kind === 'Holiday' ? 'holiday' : 'exam',
                    sortOrder: ev.kind === 'Holiday' ? 10 : 20,
                    sortMin: -1,
                    isAllDay: true,
                    isMultiDay: isMulti,
                    title: ev.title,
                    compactLabel: ev.title,
                    raw: ev
                });
            });

            // 2. Recurring & One-Time Classes (with per-date ScheduleException resolution)
            if (state.showClasses) {
                schedule.forEach(function (s) {
                    if (!subjectMatches(s.courseCode)) { return; }
                    var isOneTime = s.recurrence === 'OneTime';
                    if (!isOneTime && noRegularClass) { return; }
                    var matchesDate = isOneTime ? (s.startDate === ymd) : (s.dayKey === dk);
                    if (!matchesDate) { return; }

                    var ex = isOneTime ? null : findException(s.id, ymd);

                    if (ex && ex.status === 'Cancelled') {
                        if (!state.showCancelled) { return; }
                        if (state.filterModality !== 'All' && s.modality !== state.filterModality) { return; }
                        var cStart = parseMinutes(s.startTime);
                        var cEnd = parseMinutes(s.endTime);
                        list.push({
                            entryType: 'session',
                            refId: s.id,
                            occDate: ymd,
                            origDate: ymd,
                            exceptionId: ex.id,
                            variant: 'cancelled',
                            isCancelled: true,
                            isMovedOrigin: false,
                            isModified: false,
                            reason: ex.reason || '',
                            sortOrder: 30,
                            sortMin: s.isAllDay ? -1 : cStart,
                            startMin: cStart,
                            endMin: Math.max(cEnd, cStart + 30),
                            isAllDay: !!s.isAllDay,
                            title: s.courseCode + ' — ' + s.courseTitle,
                            compactLabel: (s.isAllDay ? '' : compactClock(s.startTime) + ' ') + s.courseCode,
                            eff: resolveSessionOnDate(s, ymd, null),
                            raw: s
                        });
                        return;
                    }

                    if (ex && ex.status === 'Modified' && ex.newDate && ex.newDate !== ymd) {
                        // Moved away from OriginalDate -> subtle "Moved" marker on OriginalDate
                        if (!state.showCancelled) { return; }
                        if (state.filterModality !== 'All' && s.modality !== state.filterModality) { return; }
                        var mStart = parseMinutes(s.startTime);
                        var mEnd = parseMinutes(s.endTime);
                        list.push({
                            entryType: 'session',
                            refId: s.id,
                            occDate: ymd,
                            origDate: ymd,
                            movedToDate: ex.newDate,
                            exceptionId: ex.id,
                            variant: 'cancelled',
                            isCancelled: false,
                            isMovedOrigin: true,
                            isModified: false,
                            reason: ex.reason || '',
                            sortOrder: 30,
                            sortMin: s.isAllDay ? -1 : mStart,
                            startMin: mStart,
                            endMin: Math.max(mEnd, mStart + 30),
                            isAllDay: !!s.isAllDay,
                            title: s.courseCode + ' — ' + s.courseTitle,
                            compactLabel: (s.isAllDay ? '' : compactClock(s.startTime) + ' ') + s.courseCode,
                            eff: resolveSessionOnDate(s, ymd, null),
                            raw: s
                        });
                        return;
                    }

                    var eff = resolveSessionOnDate(s, ymd, ex);
                    if (state.filterModality !== 'All' && eff.modality !== state.filterModality) { return; }

                    var startMin = parseMinutes(eff.startTime);
                    var endMin = parseMinutes(eff.endTime);
                    list.push({
                        entryType: 'session',
                        refId: s.id,
                        occDate: ymd,
                        origDate: ymd,
                        exceptionId: ex ? ex.id : null,
                        variant: sessionVariant(eff.modality),
                        isCancelled: false,
                        isMovedOrigin: false,
                        isModified: !!(ex && ex.status === 'Modified'),
                        movedFromDate: '',
                        reason: ex ? (ex.reason || '') : '',
                        sortOrder: 30,
                        sortMin: s.isAllDay ? -1 : startMin,
                        startMin: startMin,
                        endMin: Math.max(endMin, startMin + 30),
                        isAllDay: !!s.isAllDay,
                        title: s.courseCode + ' — ' + s.courseTitle,
                        compactLabel: (s.isAllDay ? '' : compactClock(eff.startTime) + ' ') + s.courseCode,
                        eff: eff,
                        raw: s
                    });
                });

                // 2b. Moved-target occurrences whose NewDate lands on ymd
                exceptions.forEach(function (ex) {
                    if (ex.status !== 'Modified' || !ex.newDate || ex.newDate !== ymd || ex.newDate === ex.originalDate) { return; }
                    var s = findSession(ex.scheduleEntryId);
                    if (!s || !subjectMatches(s.courseCode)) { return; }
                    var eff = resolveSessionOnDate(s, ymd, ex);
                    if (state.filterModality !== 'All' && eff.modality !== state.filterModality) { return; }

                    var startMin = parseMinutes(eff.startTime);
                    var endMin = parseMinutes(eff.endTime);
                    list.push({
                        entryType: 'session',
                        refId: s.id,
                        occDate: ymd,
                        origDate: ex.originalDate,
                        exceptionId: ex.id,
                        variant: sessionVariant(eff.modality),
                        isCancelled: false,
                        isMovedOrigin: false,
                        isModified: true,
                        movedFromDate: ex.originalDate,
                        reason: ex.reason || '',
                        sortOrder: 30,
                        sortMin: s.isAllDay ? -1 : startMin,
                        startMin: startMin,
                        endMin: Math.max(endMin, startMin + 30),
                        isAllDay: !!s.isAllDay,
                        title: s.courseCode + ' — ' + s.courseTitle,
                        compactLabel: (s.isAllDay ? '' : compactClock(eff.startTime) + ' ') + s.courseCode,
                        eff: eff,
                        raw: s
                    });
                });
            }

            // 3. Deadlines & Personal Tasks (unified Teal & Neutral palette)
            tasks.forEach(function (t) {
                if (t.scope === 'Class' && !state.showDeadlines) { return; }
                if (t.scope === 'Personal' && !state.showPersonal) { return; }
                if (!subjectMatches(t.courseCode)) { return; }

                if (!t.dueAt) { return; }
                var taskYmd = isoToYmd(t.dueAt);
                if (taskYmd !== ymd) { return; }

                var hm = isoToHm24(t.dueAt);
                var dueMin = parseMinutes(hm);
                var variant = t.scope === 'Personal' ? 'personal' : 'deadline';

                list.push({
                    entryType: 'task',
                    refId: t.id,
                    variant: variant,
                    completed: !!t.completed,
                    sortOrder: t.scope === 'Class' ? 40 : 50,
                    sortMin: t.isAllDay ? -1 : dueMin,
                    startMin: dueMin,
                    endMin: Math.min(dueMin + 45, WEEK_END_HOUR * 60),
                    isAllDay: !!t.isAllDay || dueMin >= WEEK_END_HOUR * 60 || dueMin < WEEK_START_HOUR * 60,
                    title: t.title,
                    compactLabel: t.title,
                    hm24: hm,
                    raw: t
                });
            });

            list.sort(function (a, b) {
                if (a.sortOrder !== b.sortOrder) { return a.sortOrder - b.sortOrder; }
                return a.sortMin - b.sortMin;
            });

            return list;
        }

        function getMultiDaySpansForWeek(weekDates) {
            var weekStart = toYmd(weekDates[0]);
            var weekEnd = toYmd(weekDates[6]);
            var spans = [];

            events.forEach(function (ev) {
                if (ev.startDate === ev.endDate) { return; }
                if (ev.endDate < weekStart || ev.startDate > weekEnd) { return; }
                if (ev.kind === 'Holiday') {
                    if (!state.showHolidays || !subjectMatches('General')) { return; }
                } else {
                    if (!state.showDeadlines || !subjectMatches(ev.courseCode || 'General')) { return; }
                }
                var sYmd = ev.startDate < weekStart ? weekStart : ev.startDate;
                var eYmd = ev.endDate > weekEnd ? weekEnd : ev.endDate;
                var startCol = diffYmdDays(sYmd, weekStart) + 1;
                var endCol = diffYmdDays(eYmd, weekStart) + 1;
                spans.push({
                    event: ev,
                    variant: ev.kind === 'Holiday' ? 'holiday' : 'exam',
                    startCol: startCol,
                    spanLen: endCol - startCol + 1,
                    continuesLeft: ev.startDate < weekStart,
                    continuesRight: ev.endDate > weekEnd
                });
            });
            return spans;
        }

        function setOpenAttrs(btn, entry) {
            btn.setAttribute('data-cal-open', entry.entryType);
            btn.setAttribute('data-cal-id', String(entry.refId));
            if (entry.occDate) { btn.setAttribute('data-cal-occ-date', entry.occDate); }
            if (entry.origDate) { btn.setAttribute('data-cal-orig-date', entry.origDate); }
        }

        function buildCalendarPill(entry) {
            var hasMark = !!(entry.isCancelled || entry.isMovedOrigin || entry.movedFromDate || entry.isModified);
            var btn = el('button', 'cal-pill cal-pill-' + entry.variant + (entry.completed ? ' is-done' : '') + (hasMark ? ' has-mark' : ''));
            btn.type = 'button';
            setOpenAttrs(btn, entry);

            if (entry.entryType === 'session') {
                var dateTxt = entry.occDate ? fmtMonthDay(entry.occDate) : '';
                var timeRangeTxt = entry.raw.isAllDay ? 'All day' : (fmtClock(entry.eff.startTime) + ' – ' + fmtClock(entry.eff.endTime));
                if (entry.isCancelled) {
                    btn.title = entry.raw.courseCode + ' (' + timeRangeTxt + ') — Cancelled for ' + dateTxt + (entry.reason ? ' (' + entry.reason + ')' : '');
                } else if (entry.isMovedOrigin) {
                    btn.title = entry.raw.courseCode + ' (' + timeRangeTxt + ') — Moved to ' + fmtMonthDay(entry.movedToDate) + (entry.reason ? ' (' + entry.reason + ')' : '');
                } else if (entry.movedFromDate) {
                    btn.title = entry.raw.courseCode + ' (' + timeRangeTxt + ') — Moved from ' + fmtMonthDay(entry.movedFromDate) + (entry.reason ? ' (' + entry.reason + ')' : '');
                } else if (entry.isModified) {
                    btn.title = entry.raw.courseCode + ' (' + timeRangeTxt + ') — Updated for ' + dateTxt + (entry.reason ? ' (' + entry.reason + ')' : '');
                } else {
                    btn.title = entry.title + ' · ' + timeRangeTxt + ' (' + modalityFullLabel(entry.eff.modality) + ')';
                }
            } else if (entry.entryType === 'task') {
                var dueTxt = entry.raw.isAllDay ? 'All day' : ('Due ' + timeManilaFmt.format(new Date(entry.raw.dueAt)));
                btn.title = entry.title + ' — ' + dueTxt + (entry.completed ? ' · Completed' : '');
            } else {
                btn.title = entry.title;
            }

            if (entry.entryType === 'task' && entry.variant === 'personal') {
                btn.appendChild(ico(entry.completed ? 'checkCircle' : 'circle', 'cal-pill-ico'));
            } else if (entry.variant === 'exam') {
                btn.appendChild(ico('exam', 'cal-pill-ico'));
            }

            if (entry.entryType === 'session' && !entry.raw.isAllDay) {
                btn.appendChild(el('span', 'cal-pill-time', compactClock(entry.eff.startTime, hasMark)));
                btn.appendChild(el('span', 'cal-pill-txt cal-pill-code', entry.raw.courseCode));
            } else {
                btn.appendChild(el('span', 'cal-pill-txt', entry.compactLabel));
            }

            // Compact corner indicator in narrow Month/All-day cells (full badges stay in Week/Agenda/Detail)
            if (entry.isCancelled) {
                var cMark = ico('slash', 'cal-pill-mark cal-pill-mark-cancelled');
                cMark.removeAttribute('aria-hidden');
                cMark.setAttribute('aria-label', 'Cancelled');
                btn.appendChild(cMark);
            } else if (entry.isMovedOrigin || entry.movedFromDate || entry.isModified) {
                var uMark = ico('updated', 'cal-pill-mark cal-pill-mark-updated');
                uMark.removeAttribute('aria-hidden');
                uMark.setAttribute('aria-label', entry.isMovedOrigin || entry.movedFromDate ? 'Moved' : 'Updated');
                btn.appendChild(uMark);
            }
            return btn;
        }

        function buildSpanBar(sp) {
            var barCls = 'cal-span-bar cal-span-' + sp.variant +
                (sp.continuesLeft ? ' is-cont-left' : '') +
                (sp.continuesRight ? ' is-cont-right' : '');
            var bar = el('button', barCls);
            bar.type = 'button';
            bar.style.gridColumn = sp.startCol + ' / span ' + sp.spanLen;
            bar.setAttribute('data-cal-open', 'event');
            bar.setAttribute('data-cal-id', String(sp.event.id));
            bar.title = sp.event.title;
            if (sp.variant === 'exam') { bar.appendChild(ico('exam', 'cal-span-ico')); }
            bar.appendChild(el('span', 'cal-span-txt', sp.event.title));
            return bar;
        }

        // ---- Month View ----
        function renderMonthView() {
            var year = state.cursor.getFullYear();
            var month = state.cursor.getMonth();
            elRangeTitle.textContent = MONTHS_LONG[month] + ' ' + year;

            var firstOfMonth = new Date(year, month, 1);
            var gridStart = mondayOfWeek(firstOfMonth);
            var lastOfMonth = new Date(year, month + 1, 0);
            var lastWeekEnd = addDays(mondayOfWeek(lastOfMonth), 6);
            var totalDays = Math.round((Date.UTC(lastWeekEnd.getFullYear(), lastWeekEnd.getMonth(), lastWeekEnd.getDate()) -
                Date.UTC(gridStart.getFullYear(), gridStart.getMonth(), gridStart.getDate())) / 86400000) + 1;
            var numWeeks = Math.max(5, Math.ceil(totalDays / 7));

            var wrap = el('div', 'cal-month');
            var head = el('div', 'cal-month-head');
            DAY_KEYS.forEach(function (dk) { head.appendChild(el('div', 'cal-month-dow', dk)); });
            wrap.appendChild(head);

            var body = el('div', 'cal-month-body');

            for (var w = 0; w < numWeeks; w++) {
                var weekDates = [];
                for (var d = 0; d < 7; d++) { weekDates.push(addDays(gridStart, w * 7 + d)); }

                var row = el('div', 'cal-month-row');
                var spans = getMultiDaySpansForWeek(weekDates);

                var spanCoverCount = [0, 0, 0, 0, 0, 0, 0];
                spans.forEach(function (sp) {
                    for (var c = sp.startCol - 1; c < sp.startCol - 1 + sp.spanLen; c++) {
                        spanCoverCount[c]++;
                    }
                });

                var cellsGrid = el('div', 'cal-month-cells');
                for (var col = 0; col < 7; col++) {
                    var dt = weekDates[col];
                    var ymd = toYmd(dt);
                    var isOutside = dt.getMonth() !== month;
                    var isToday = ymd === TODAY_YMD;
                    var isHighlight = ymd === state.highlightYmd;

                    var cellCls = 'cal-month-cell' +
                        (isOutside ? ' is-outside' : '') +
                        (isToday ? ' is-today' : '') +
                        (isHighlight ? ' is-highlight' : '');
                    var cell = el('div', cellCls);
                    cell.setAttribute('data-cal-date', ymd);

                    var cellTop = el('div', 'cal-cell-top');
                    var numBtn = el('button', 'cal-date-num' + (isToday ? ' is-today-badge' : ''), String(dt.getDate()));
                    numBtn.type = 'button';
                    numBtn.setAttribute('data-cal-day-open', ymd);
                    numBtn.setAttribute('aria-label', fmtDateLong(ymd));
                    if (dt.getDate() === 1) {
                        numBtn.textContent = MONTHS_SHORT[dt.getMonth()] + ' 1';
                        numBtn.classList.add('is-first-day');
                    }
                    cellTop.appendChild(numBtn);
                    cell.appendChild(cellTop);

                    if (spans.length > 0) {
                        var spacer = el('div', 'cal-span-spacer');
                        spacer.style.height = (spans.length * 24) + 'px';
                        cell.appendChild(spacer);
                    }

                    var allEntries = getDayEntries(ymd, true);
                    var maxVisible = Math.max(1, MAX_CELL_ITEMS - spanCoverCount[col]);
                    var itemsBox = el('div', 'cal-cell-items');

                    var shownCount = Math.min(allEntries.length, maxVisible);
                    for (var k = 0; k < shownCount; k++) {
                        itemsBox.appendChild(buildCalendarPill(allEntries[k]));
                    }

                    if (allEntries.length > maxVisible) {
                        var moreBtn = el('button', 'cal-more-btn', '+' + (allEntries.length - maxVisible) + ' more');
                        moreBtn.type = 'button';
                        moreBtn.setAttribute('data-cal-day-open', ymd);
                        itemsBox.appendChild(moreBtn);
                    }

                    cell.appendChild(itemsBox);
                    cellsGrid.appendChild(cell);
                }
                row.appendChild(cellsGrid);

                if (spans.length > 0) {
                    var spanLayer = el('div', 'cal-span-layer');
                    spans.forEach(function (sp) { spanLayer.appendChild(buildSpanBar(sp)); });
                    row.appendChild(spanLayer);
                }

                body.appendChild(row);
            }

            wrap.appendChild(body);
            elGridHost.appendChild(wrap);
        }

        // ---- Week View (Hourly 7 AM – 10 PM) ----
        function renderWeekView() {
            var weekStart = mondayOfWeek(state.cursor);
            var weekDates = [];
            for (var i = 0; i < 7; i++) { weekDates.push(addDays(weekStart, i)); }

            var first = weekDates[0], last = weekDates[6];
            if (first.getMonth() === last.getMonth()) {
                elRangeTitle.textContent = MONTHS_SHORT[first.getMonth()] + ' ' + first.getDate() + ' – ' + last.getDate() + ', ' + last.getFullYear();
            } else {
                elRangeTitle.textContent = MONTHS_SHORT[first.getMonth()] + ' ' + first.getDate() + ' – ' + MONTHS_SHORT[last.getMonth()] + ' ' + last.getDate() + ', ' + last.getFullYear();
            }

            var wrap = el('div', 'cal-week');

            var header = el('div', 'cal-week-head');
            header.appendChild(el('div', 'cal-week-tz', 'GMT+8'));
            weekDates.forEach(function (dt) {
                var ymd = toYmd(dt);
                var isToday = ymd === TODAY_YMD;
                var colHead = el('button', 'cal-week-dayhead' + (isToday ? ' is-today' : ''));
                colHead.type = 'button';
                colHead.setAttribute('data-cal-day-open', ymd);
                colHead.appendChild(el('span', 'cal-week-dow', dayKeyOf(dt)));
                colHead.appendChild(el('span', 'cal-week-num' + (isToday ? ' is-today-badge' : ''), String(dt.getDate())));
                header.appendChild(colHead);
            });
            wrap.appendChild(header);

            var alldayRow = el('div', 'cal-week-allday');
            alldayRow.appendChild(el('div', 'cal-week-allday-label', 'All day'));
            var alldayCols = el('div', 'cal-week-allday-cols');
            var weekSpans = getMultiDaySpansForWeek(weekDates);

            if (weekSpans.length > 0) {
                var spWrap = el('div', 'cal-week-spans');
                weekSpans.forEach(function (sp) { spWrap.appendChild(buildSpanBar(sp)); });
                alldayCols.appendChild(spWrap);
            }

            var alldayCells = el('div', 'cal-week-allday-grid');
            weekDates.forEach(function (dt) {
                var ymd = toYmd(dt);
                var cell = el('div', 'cal-week-allday-cell' + (ymd === TODAY_YMD ? ' is-today' : ''));
                // Keep all due-date tasks & deadlines consistently in the All day strip (zero clipping, preserves check icon)
                var entries = getDayEntries(ymd, true).filter(function (en) {
                    return en.isAllDay || en.entryType === 'task';
                });
                entries.forEach(function (en) { cell.appendChild(buildCalendarPill(en)); });
                alldayCells.appendChild(cell);
            });
            alldayCols.appendChild(alldayCells);
            alldayRow.appendChild(alldayCols);
            wrap.appendChild(alldayRow);

            var totalHours = WEEK_END_HOUR - WEEK_START_HOUR;
            var gridHeight = totalHours * HOUR_PX;

            var scroll = el('div', 'cal-week-scroll');
            var body = el('div', 'cal-week-body');
            body.style.height = gridHeight + 'px';

            var gutter = el('div', 'cal-week-gutter');
            for (var h = WEEK_START_HOUR; h < WEEK_END_HOUR; h++) {
                var slot = el('div', 'cal-week-hour-label');
                slot.style.height = HOUR_PX + 'px';
                var h12 = h % 12 || 12;
                slot.textContent = h12 + ' ' + (h >= 12 ? 'PM' : 'AM');
                gutter.appendChild(slot);
            }
            body.appendChild(gutter);

            var colsWrap = el('div', 'cal-week-cols');
            var nowDate = currentNow();
            var nowMins = parseMinutes(isoToHm24(nowDate.toISOString()));

            weekDates.forEach(function (dt) {
                var ymd = toYmd(dt);
                var isToday = ymd === TODAY_YMD;
                var colEl = el('div', 'cal-week-col' + (isToday ? ' is-today' : '') + (ymd === state.highlightYmd ? ' is-highlight' : ''));
                colEl.setAttribute('data-cal-week-date', ymd);

                for (var hr = WEEK_START_HOUR; hr < WEEK_END_HOUR; hr++) {
                    var hrCell = el('div', 'cal-week-slot');
                    hrCell.style.height = HOUR_PX + 'px';
                    hrCell.setAttribute('data-cal-slot-date', ymd);
                    hrCell.setAttribute('data-cal-slot-hour', pad2(hr) + ':00');
                    colEl.appendChild(hrCell);
                }

                if (isToday && nowMins >= WEEK_START_HOUR * 60 && nowMins <= WEEK_END_HOUR * 60) {
                    var nowLine = el('div', 'cal-now-line');
                    nowLine.style.top = (((nowMins - WEEK_START_HOUR * 60) / 60) * HOUR_PX) + 'px';
                    nowLine.appendChild(el('span', 'cal-now-dot'));
                    colEl.appendChild(nowLine);
                }

                var timed = getDayEntries(ymd, true).filter(function (en) {
                    return !en.isAllDay && en.entryType !== 'task' && en.startMin >= WEEK_START_HOUR * 60 && en.startMin < WEEK_END_HOUR * 60;
                });

                var positioned = layoutOverlaps(timed);
                positioned.forEach(function (pos) {
                    var en = pos.item;
                    var clampedEnd = Math.min(en.endMin, WEEK_END_HOUR * 60);
                    var topPx = ((en.startMin - WEEK_START_HOUR * 60) / 60) * HOUR_PX;
                    var heightPx = Math.max(28, ((clampedEnd - en.startMin) / 60) * HOUR_PX - 2);
                    var widthPct = 100 / pos.totalCols;
                    var leftPct = pos.col * widthPct;

                    var block = el('button', 'cal-event-block cal-ev-' + en.variant + (en.completed ? ' is-done' : ''));
                    block.type = 'button';
                    block.style.top = topPx + 'px';
                    block.style.height = heightPx + 'px';
                    block.style.left = 'calc(' + leftPct + '% + 2px)';
                    block.style.width = 'calc(' + widthPct + '% - 4px)';
                    setOpenAttrs(block, en);

                    if (en.entryType === 'session') {
                        var s = en.raw;
                        var eff = en.eff;
                        // Keep course code on its own full-width line so COMP 006 / COMP 009 never truncate.
                        block.appendChild(el('strong', 'cal-ev-code', s.courseCode));
                        var subRow = el('span', 'cal-ev-subhead');
                        var badgeRow = el('span', 'cal-ev-badges');
                        if (en.isCancelled) {
                            badgeRow.appendChild(el('span', 'cal-ev-status', 'Cancelled'));
                            subRow.appendChild(badgeRow);
                        } else if (en.isMovedOrigin) {
                            badgeRow.appendChild(el('span', 'cal-ev-status', 'Moved \u2192 ' + fmtMonthDay(en.movedToDate)));
                            subRow.appendChild(badgeRow);
                        } else {
                            badgeRow.appendChild(el('span', 'cal-ev-mod', eff.modality));
                            if (en.movedFromDate) {
                                badgeRow.appendChild(el('span', 'cal-ev-status-mod', 'Moved'));
                            } else if (en.isModified) {
                                badgeRow.appendChild(el('span', 'cal-ev-status-mod', 'Resched.'));
                            }
                            subRow.appendChild(badgeRow);
                            subRow.appendChild(el('span', 'cal-ev-meta', compactClock(eff.startTime) + '–' + compactClock(eff.endTime)));
                        }
                        block.appendChild(subRow);
                        if (heightPx >= 64) {
                            block.appendChild(el('span', 'cal-ev-title', s.courseTitle));
                        }
                        if (heightPx >= 92) {
                            var locOrReason = en.isCancelled && en.reason ? en.reason : eff.location;
                            if (locOrReason) { block.appendChild(el('span', 'cal-ev-loc', locOrReason)); }
                        }
                    } else {
                        var t = en.raw;
                        block.appendChild(el('strong', 'cal-ev-code', t.courseCode));
                        block.appendChild(el('span', 'cal-ev-title', t.title));
                    }

                    colEl.appendChild(block);
                });

                colsWrap.appendChild(colEl);
            });

            body.appendChild(colsWrap);
            scroll.appendChild(body);
            wrap.appendChild(scroll);
            elGridHost.appendChild(wrap);

            // Scroll Week View to 9:30 AM so 10:00 AM, COMP 005 (10:30 AM), and PATHFIT 003 (11:00 AM) render unclipped
            var targetScroll = (9.5 - WEEK_START_HOUR) * HOUR_PX;
            scroll.scrollTop = targetScroll;
            if (typeof window.requestAnimationFrame === 'function') {
                window.requestAnimationFrame(function () { scroll.scrollTop = targetScroll; });
            }
        }

        // ---- Agenda View ----
        function renderAgendaView() {
            var start = new Date(state.cursor.getFullYear(), state.cursor.getMonth(), state.cursor.getDate());
            var end = addDays(start, 13);
            elRangeTitle.textContent = MONTHS_SHORT[start.getMonth()] + ' ' + start.getDate() + ' – ' + MONTHS_SHORT[end.getMonth()] + ' ' + end.getDate() + ', ' + end.getFullYear();

            var wrap = el('div', 'cal-agenda');
            var foundAny = false;

            for (var i = 0; i < 14; i++) {
                var dt = addDays(start, i);
                var ymd = toYmd(dt);
                var entries = getDayEntries(ymd, false);
                var hiddenCancelled = getHiddenCancelledForDate(ymd);
                if (!entries.length && !hiddenCancelled.length) { continue; }
                foundAny = true;

                var isToday = ymd === TODAY_YMD;
                var group = el('div', 'cal-agenda-day' + (isToday ? ' is-today' : ''));
                var gHead = el('div', 'cal-agenda-head');
                gHead.appendChild(el('span', 'cal-agenda-date' + (isToday ? ' is-today-badge' : ''), String(dt.getDate())));
                var gText = el('div', 'cal-agenda-head-text');
                gText.appendChild(el('h3', 'cal-agenda-dayname', DAY_FULL[dayKeyOf(dt)] + ', ' + MONTHS_SHORT[dt.getMonth()] + ' ' + dt.getDate()));
                if (isToday) { gText.appendChild(el('span', 'cal-today-tag', 'Today')); }
                gHead.appendChild(gText);
                group.appendChild(gHead);

                var list = el('div', 'cal-agenda-items');
                entries.forEach(function (en) {
                    var rowWrap = el('div', 'cal-agenda-row');
                    var row = el('button', 'cal-agenda-card cal-ag-' + en.variant + (en.completed ? ' is-done' : ''));
                    row.type = 'button';
                    setOpenAttrs(row, en);

                    var timeCol = el('span', 'cal-agenda-time');
                    if (en.entryType === 'session') {
                        timeCol.textContent = en.raw.isAllDay ? 'All day' : fmtClock(en.eff.startTime) + ' – ' + fmtClock(en.eff.endTime);
                    } else if (en.entryType === 'task') {
                        timeCol.textContent = en.raw.isAllDay ? 'All day' : 'Due ' + timeManilaFmt.format(new Date(en.raw.dueAt));
                    } else {
                        timeCol.textContent = 'All day';
                    }
                    row.appendChild(timeCol);

                    var info = el('span', 'cal-agenda-info');
                    var titleLine = el('span', 'cal-agenda-title-line');
                    titleLine.appendChild(el('strong', 'cal-agenda-title', en.title));
                    if (en.isCancelled) { titleLine.appendChild(el('span', 'cal-status-pill cal-status-cancelled', 'Cancelled')); }
                    else if (en.isMovedOrigin) { titleLine.appendChild(el('span', 'cal-status-pill cal-status-cancelled', 'Moved to ' + fmtMonthDay(en.movedToDate))); }
                    else if (en.movedFromDate) { titleLine.appendChild(el('span', 'cal-status-pill cal-status-modified', 'Moved from ' + fmtMonthDay(en.movedFromDate))); }
                    else if (en.isModified) { titleLine.appendChild(el('span', 'cal-status-pill cal-status-modified', 'Rescheduled')); }
                    info.appendChild(titleLine);

                    if (en.entryType === 'session') {
                        var parts = [];
                        if (en.isCancelled) {
                            parts.push(en.reason || 'Cancelled for this date');
                        } else if (en.isMovedOrigin) {
                            parts.push('Rescheduled to ' + fmtDateShort(en.movedToDate) + (en.reason ? ' \u00B7 ' + en.reason : ''));
                        } else {
                            var locTxt = en.eff.location || (en.eff.modality === 'Async' ? 'Self-paced module' : '');
                            if (locTxt) { parts.push(locTxt); }
                            parts.push(modalityFullLabel(en.eff.modality));
                            if (en.eff.instructor) { parts.push(en.eff.instructor); }
                            if (en.reason) { parts.push(en.reason); }
                        }
                        info.appendChild(el('span', 'cal-agenda-sub', parts.join(' \u00B7 ')));
                    } else if (en.entryType === 'task') {
                        info.appendChild(el('span', 'cal-agenda-sub', en.raw.courseCode + ' \u00B7 ' + en.raw.scope + (en.completed ? ' \u00B7 Completed' : '')));
                    } else if (en.raw.isNoClass) {
                        info.appendChild(el('span', 'cal-agenda-sub', 'No regular classes' + (en.raw.notes ? ' \u00B7 ' + en.raw.notes : '')));
                    } else if (en.raw.notes) {
                        info.appendChild(el('span', 'cal-agenda-sub', en.raw.notes));
                    }
                    row.appendChild(info);
                    rowWrap.appendChild(row);

                    // 1-click Restore / Revert button directly on Agenda rows when allowed by RBAC
                    var agEx = en.entryType === 'session' ? findException(en.refId, en.origDate) : null;
                    if (en.entryType === 'session' && (en.isCancelled || en.isMovedOrigin || en.isModified) && canRestoreException(en.raw, agEx)) {
                        var rBtn = el('button', 'cal-agenda-restore');
                        rBtn.type = 'button';
                        rBtn.setAttribute('data-cal-restore-session', String(en.refId));
                        rBtn.setAttribute('data-cal-restore-orig', en.origDate);
                        rBtn.setAttribute('data-cal-restore-kind', en.isCancelled ? 'cancelled' : 'modified');
                        rBtn.appendChild(ico('restore'));
                        rBtn.appendChild(el('span', null, en.isCancelled ? 'Restore' : 'Revert'));
                        rowWrap.appendChild(rBtn);
                    }

                    list.appendChild(rowWrap);
                });

                if (entries.length) { group.appendChild(list); }
                if (hiddenCancelled.length) {
                    group.appendChild(buildCancelledFooterNote(hiddenCancelled, null));
                }
                wrap.appendChild(group);
            }

            if (!foundAny) {
                var empty = el('div', 'cal-agenda-empty');
                var b = el('span', 'cal-empty-ico');
                b.setAttribute('aria-hidden', 'true');
                b.innerHTML = ICON.calendar;
                empty.appendChild(b);
                empty.appendChild(el('h3', 'cal-empty-title', 'Nothing scheduled in this range'));
                empty.appendChild(el('p', 'cal-empty-text', 'Use + Add to create a personal task or deadline, or navigate to another week.'));
                var addBtn = el('button', 'cal-btn cal-btn-primary');
                addBtn.type = 'button';
                addBtn.setAttribute('data-cal-action', 'add');
                addBtn.appendChild(ico('plus'));
                addBtn.appendChild(el('span', null, 'Add'));
                empty.appendChild(addBtn);
                wrap.appendChild(empty);
            }

            elGridHost.appendChild(wrap);
        }

        function renderCalendar() {
            clear(elGridHost);
            if (state.view === 'week') { renderWeekView(); }
            else if (state.view === 'agenda') { renderAgendaView(); }
            else { renderMonthView(); }
        }

        // ---- Docked Right-Side To-Do List Rail ----
        function isMissing(task, now) {
            return !task.completed && (task.missing || (task.dueAt && Date.parse(task.dueAt) <= now.getTime()));
        }

        async function setCompletion(task, completed) {
            if (task.saving) { return; }
            // A locally added preview can share a numeric ID with an unrelated database row.
            // Only the server-provided ToDo ID identifies a task that can be persisted.
            var persisted = task.toDoId != null;
            task.saving = true;
            try {
                if (persisted) {
                    renderRail();
                    var token = await fetch(cfg.tokenUrl, { cache: 'no-store', redirect: 'error' });
                    if (!token.ok) { throw new Error(); }
                    var security = await token.json();
                    var action = completed ? 'complete' : 'reopen';
                    var response = await fetch(cfg.tasksUrl + task.toDoId + '/' + action, {
                        method: 'POST',
                        headers: { [security.headerName]: security.requestToken },
                        redirect: 'error'
                    });
                    if (response.status !== 204) { throw new Error(); }
                }
                task.completed = completed;
                task.missing = false;
                toast(persisted ? (completed ? 'Marked complete.' : 'Reopened.') : 'Preview updated for this page only.');
            } catch {
                toast('Could not confirm the change. Refresh to check your task status.', true);
            } finally {
                task.saving = false;
                renderAll();
            }
        }

        function renderRail() {
            var nowDate = currentNow();
            var pendingN = 0, missingN = 0, doneN = 0;

            tasks.forEach(function (t) {
                if (t.completed) { doneN++; }
                else if (isMissing(t, nowDate)) { missingN++; }
                else { pendingN++; }
            });

            if (elRailSummary) {
                elRailSummary.textContent = pendingN + ' pending \u00B7 ' + missingN + ' missing \u00B7 ' + doneN + ' done';
            }
            if (elTabPending) { elTabPending.textContent = String(pendingN); }
            if (elTabMissing) {
                elTabMissing.textContent = String(missingN);
                elTabMissing.classList.toggle('has-items', missingN > 0);
            }
            if (elTabDone) { elTabDone.textContent = String(doneN); }

            clear(elTaskList);

            if (tasks.length === 0) {
                elTaskList.hidden = true;
                clear(elTaskEmpty);
                var wrap = el('div', 'cal-empty-inner');
                var bi = el('span', 'cal-empty-ico');
                bi.setAttribute('aria-hidden', 'true');
                bi.innerHTML = ICON.checklist;
                wrap.appendChild(bi);
                wrap.appendChild(el('h3', 'cal-empty-title', 'No tasks yet'));
                wrap.appendChild(el('p', 'cal-empty-text', 'Add a personal task or deadline to start tracking your progress.'));
                var addB = el('button', 'cal-btn cal-btn-primary');
                addB.type = 'button';
                addB.setAttribute('data-cal-action', 'add');
                addB.appendChild(ico('plus'));
                addB.appendChild(el('span', null, 'Add'));
                wrap.appendChild(addB);
                elTaskEmpty.appendChild(wrap);
                elTaskEmpty.hidden = false;
                return;
            }

            var q = state.railSearch.trim().toLowerCase();
            var filtered = tasks.filter(function (t) {
                var isOverdue = !t.completed && isMissing(t, nowDate);
                if (state.railTab === 'pending' && (t.completed || isOverdue)) { return false; }
                if (state.railTab === 'missing' && !isOverdue) { return false; }
                if (state.railTab === 'done' && !t.completed) { return false; }
                if (state.railScope !== 'all' && t.scope !== state.railScope) { return false; }
                if (q) {
                    var hay = (t.title + ' ' + t.courseCode + ' ' + t.scope + ' ' + (t.notes || '')).toLowerCase();
                    if (hay.indexOf(q) === -1) { return false; }
                }
                return true;
            }).sort(function (a, b) {
                if (!a.dueAt || !b.dueAt) { return Number(!!b.dueAt) - Number(!!a.dueAt); }
                return Date.parse(a.dueAt) - Date.parse(b.dueAt);
            });

            if (filtered.length === 0) {
                elTaskList.hidden = true;
                clear(elTaskEmpty);
                var eWrap = el('div', 'cal-empty-inner');
                var eIco = el('span', 'cal-empty-ico');
                eIco.setAttribute('aria-hidden', 'true');
                eIco.innerHTML = q ? ICON.search : ICON.checkCircle;
                eWrap.appendChild(eIco);
                if (q || state.railScope !== 'all') {
                    eWrap.appendChild(el('h3', 'cal-empty-title', 'No tasks match'));
                    eWrap.appendChild(el('p', 'cal-empty-text', 'Try another keyword or reset your scope filter.'));
                    var clrBtn = el('button', 'cal-btn cal-btn-ghost', 'Clear search');
                    clrBtn.type = 'button';
                    clrBtn.setAttribute('data-cal-action', 'clear-rail');
                    eWrap.appendChild(clrBtn);
                } else if (state.railTab === 'missing') {
                    eWrap.appendChild(el('h3', 'cal-empty-title', 'No missing tasks'));
                    eWrap.appendChild(el('p', 'cal-empty-text', 'You have zero overdue items right now. Nice work!'));
                } else if (state.railTab === 'done') {
                    eWrap.appendChild(el('h3', 'cal-empty-title', 'No completed tasks yet'));
                    eWrap.appendChild(el('p', 'cal-empty-text', 'Tick any checkbox in Pending to mark it done.'));
                } else {
                    eWrap.appendChild(el('h3', 'cal-empty-title', 'All caught up'));
                    eWrap.appendChild(el('p', 'cal-empty-text', 'No pending tasks remaining.'));
                }
                elTaskEmpty.appendChild(eWrap);
                elTaskEmpty.hidden = false;
                return;
            }

            elTaskList.hidden = false;
            elTaskEmpty.hidden = true;

            filtered.forEach(function (t) {
                var li = el('li', 'cal-task' + (t.completed ? ' is-done' : ''));
                li.setAttribute('data-task-id', String(t.id));

                var row = el('div', 'cal-task-row');

                var checkWrap = el('label', 'cal-task-check-wrap');
                var cb = document.createElement('input');
                cb.type = 'checkbox';
                cb.className = 'cal-check';
                cb.checked = !!t.completed;
                cb.disabled = !!t.saving;
                cb.setAttribute('data-cal-toggle', String(t.id));
                cb.setAttribute('aria-label', (t.completed ? 'Reopen ' : 'Mark complete: ') + t.title);
                checkWrap.appendChild(cb);
                var box = el('span', 'cal-check-box');
                box.setAttribute('aria-hidden', 'true');
                checkWrap.appendChild(box);
                row.appendChild(checkWrap);

                var body = el('div', 'cal-task-body');
                var titleBtn = el('button', 'cal-task-title-btn', t.title);
                titleBtn.type = 'button';
                titleBtn.setAttribute('data-cal-jump-task', String(t.id));
                titleBtn.title = t.dueAt ? 'Jump calendar to ' + fmtDueDetail(t.dueAt) : 'View task';
                body.appendChild(titleBtn);

                var pills = el('div', 'cal-task-pills');
                pills.appendChild(el('span', 'cal-tag', t.courseCode));
                pills.appendChild(el('span', 'cal-scope-badge ' + (t.scope === 'Class' ? 'cal-scope-class' : 'cal-scope-personal'), t.scope));

                if (t.completed) {
                    pills.appendChild(el('span', 'cal-due cal-due-done', 'Done'));
                } else {
                    var cd = computeCountdown(t.dueAt, nowDate, TODAY_YMD);
                    if (cd.label) { pills.appendChild(el('span', 'cal-due cal-due-' + cd.tone, cd.label)); }
                }
                body.appendChild(pills);

                var foot = el('div', 'cal-task-foot');
                var when = el('span', 'cal-task-when');
                when.appendChild(ico('clock'));
                when.appendChild(el('span', null, fmtDueDetail(t.dueAt)));
                foot.appendChild(when);

                if (canManageTask(t)) {
                    var acts = el('div', 'cal-task-acts');
                    var eBtn = el('button', 'cal-mini-ico-btn');
                    eBtn.type = 'button';
                    eBtn.setAttribute('data-cal-action', 'edit-task');
                    eBtn.setAttribute('data-id', String(t.id));
                    eBtn.setAttribute('aria-label', 'Edit ' + t.title);
                    eBtn.title = 'Edit';
                    eBtn.appendChild(ico('edit'));
                    acts.appendChild(eBtn);

                    var dBtn = el('button', 'cal-mini-ico-btn cal-mini-ico-danger');
                    dBtn.type = 'button';
                    dBtn.setAttribute('data-cal-action', 'delete-task');
                    dBtn.setAttribute('data-id', String(t.id));
                    dBtn.setAttribute('aria-label', 'Delete ' + t.title);
                    dBtn.title = 'Delete';
                    dBtn.appendChild(ico('trash'));
                    acts.appendChild(dBtn);

                    foot.appendChild(acts);
                }

                body.appendChild(foot);
                row.appendChild(body);
                li.appendChild(row);
                elTaskList.appendChild(li);
            });
        }

        function renderAll() {
            syncViewButtons();
            syncFilterUI();
            syncRailUI();
            renderCalendar();
            renderRail();
        }

        // ---- Sync toolbar & rail UI ----
        function syncViewButtons() {
            var btns = root.querySelectorAll('[data-cal-view]');
            for (var i = 0; i < btns.length; i++) {
                var on = btns[i].getAttribute('data-cal-view') === state.view;
                btns[i].classList.toggle('is-active', on);
                btns[i].setAttribute('aria-pressed', on ? 'true' : 'false');
            }
        }

        function syncFilterUI() {
            if (elFilterSubject) { elFilterSubject.value = state.filterSubject; }
            var modBtns = root.querySelectorAll('[data-cal-mod]');
            for (var i = 0; i < modBtns.length; i++) {
                var on = modBtns[i].getAttribute('data-cal-mod') === state.filterModality;
                modBtns[i].classList.toggle('is-active', on);
                modBtns[i].setAttribute('aria-pressed', on ? 'true' : 'false');
            }
            if (cbClasses) { cbClasses.checked = state.showClasses; }
            if (cbDeadlines) { cbDeadlines.checked = state.showDeadlines; }
            if (cbPersonal) { cbPersonal.checked = state.showPersonal; }
            if (cbHolidays) { cbHolidays.checked = state.showHolidays; }
            if (cbCancelled) { cbCancelled.checked = state.showCancelled; }

            var activeN = 0;
            if (state.filterSubject !== 'All') { activeN++; }
            if (state.filterModality !== 'All') { activeN++; }
            if (!state.showClasses) { activeN++; }
            if (!state.showDeadlines) { activeN++; }
            if (!state.showPersonal) { activeN++; }
            if (!state.showHolidays) { activeN++; }
            if (state.showCancelled) { activeN++; }

            if (elFilterBadge) {
                elFilterBadge.textContent = String(activeN);
                elFilterBadge.hidden = activeN === 0;
            }
            if (elFilterBtn) {
                elFilterBtn.classList.toggle('has-filters', activeN > 0);
            }
        }

        function syncRailUI() {
            var tabs = root.querySelectorAll('[data-cal-tab]');
            for (var i = 0; i < tabs.length; i++) {
                var on = tabs[i].getAttribute('data-cal-tab') === state.railTab;
                tabs[i].classList.toggle('is-active', on);
                tabs[i].setAttribute('aria-selected', on ? 'true' : 'false');
            }
            var scopes = root.querySelectorAll('[data-cal-scope]');
            for (var j = 0; j < scopes.length; j++) {
                var onS = scopes[j].getAttribute('data-cal-scope') === state.railScope;
                scopes[j].classList.toggle('is-active', onS);
                scopes[j].setAttribute('aria-pressed', onS ? 'true' : 'false');
            }
        }

        function closeFilterPopover() {
            if (elFilterPopover && !elFilterPopover.hidden) {
                elFilterPopover.hidden = true;
                if (elFilterBtn) { elFilterBtn.setAttribute('aria-expanded', 'false'); }
            }
        }

        // ---- Overlays ----
        function openOverlay(ov, focusEl) {
            if (!ov) { return; }
            closeFilterPopover();
            lastFocus = document.activeElement;
            ov.hidden = false;
            activeOverlay = ov;
            document.body.classList.add('cal-lock');
            if (focusEl) { setTimeout(function () { focusEl.focus(); }, 0); }
        }

        function closeOverlay() {
            if (!activeOverlay) { return; }
            activeOverlay.hidden = true;
            activeOverlay = null;
            document.body.classList.remove('cal-lock');
            if (lastFocus && document.body.contains(lastFocus)) {
                lastFocus.focus();
            } else {
                var h = $('calHeading');
                if (h) { h.focus(); }
            }
            lastFocus = null;
        }

        function wireOverlay(ov) {
            if (!ov) { return; }
            ov.addEventListener('mousedown', function (e) { if (e.target === ov) { closeOverlay(); } });
            ov.addEventListener('click', function (e) {
                var t = e.target;
                if (t && t.closest && t.closest('[data-cal-close]')) { closeOverlay(); }
            });
        }

        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape') {
                if (activeOverlay) { e.preventDefault(); closeOverlay(); return; }
                if (elFilterPopover && !elFilterPopover.hidden) { e.preventDefault(); closeFilterPopover(); elFilterBtn.focus(); return; }
            }
            if (!activeOverlay || e.key !== 'Tab') { return; }
            var nodes = activeOverlay.querySelectorAll('button:not([disabled]), input:not([disabled]), select, textarea, [href]');
            var f = [];
            for (var i = 0; i < nodes.length; i++) {
                if (nodes[i].offsetParent !== null) { f.push(nodes[i]); }
            }
            if (!f.length) { return; }
            var first = f[0], last = f[f.length - 1];
            if (e.shiftKey && document.activeElement === first) { e.preventDefault(); last.focus(); }
            else if (!e.shiftKey && document.activeElement === last) { e.preventDefault(); first.focus(); }
        });

        // ---- Detail Popover Modal ----
        function addDetailMetaRow(parent, iconName, text) {
            var row = el('div', 'cal-detail-row');
            row.appendChild(ico(iconName));
            row.appendChild(el('span', null, text));
            parent.appendChild(row);
        }

        function openDetail(entryType, id, occDate, origDate) {
            var badges = $('calDetailBadges');
            var titleEl = $('calDetailTitle');
            var metaEl = $('calDetailMeta');
            var notesEl = $('calDetailNotes');
            var footEl = $('calDetailFoot');
            clear(badges); clear(metaEl); clear(footEl);
            notesEl.hidden = true;

            if (entryType === 'session') {
                var s = findSession(id);
                if (!s) { return; }
                var useOrig = origDate || occDate || TODAY_YMD;
                var useOcc = occDate || useOrig;
                var isRecurring = s.recurrence !== 'OneTime';
                var ex = isRecurring ? findException(s.id, useOrig) : null;
                var isCancelled = !!(ex && ex.status === 'Cancelled');
                var isMovedOrigin = !!(ex && ex.status === 'Modified' && ex.newDate && ex.newDate !== useOrig && useOcc === useOrig);
                var isMovedTarget = !!(ex && ex.status === 'Modified' && ex.newDate && ex.newDate !== useOrig && useOcc === ex.newDate);
                var isModified = !!(ex && ex.status === 'Modified' && !isMovedOrigin);
                var eff = (isCancelled || isMovedOrigin) ? resolveSessionOnDate(s, useOcc, null) : resolveSessionOnDate(s, useOcc, ex);

                badges.appendChild(el('span', 'cal-tag', s.courseCode));
                if (isCancelled) {
                    badges.appendChild(el('span', 'cal-status-pill cal-status-cancelled', 'Cancelled'));
                } else if (isMovedOrigin) {
                    badges.appendChild(el('span', 'cal-status-pill cal-status-cancelled', 'Moved'));
                } else {
                    badges.appendChild(el('span', 'cal-mod cal-mod-' + sessionVariant(eff.modality), modalityFullLabel(eff.modality)));
                    if (isMovedTarget) {
                        badges.appendChild(el('span', 'cal-status-pill cal-status-modified', 'Moved'));
                    } else if (isModified) {
                        badges.appendChild(el('span', 'cal-status-pill cal-status-modified', 'Rescheduled'));
                    }
                }

                titleEl.textContent = s.courseTitle;

                if (isMovedOrigin && ex && ex.newDate) {
                    addDetailMetaRow(metaEl, 'calendar', 'Rescheduled to ' + fmtDateLong(ex.newDate));
                } else if (isMovedTarget) {
                    addDetailMetaRow(metaEl, 'calendar', fmtDateLong(useOcc) + ' (Moved from ' + fmtMonthDay(useOrig) + ')');
                } else {
                    addDetailMetaRow(metaEl, 'calendar', fmtDateLong(useOcc) + (isRecurring ? ' \u00B7 Weekly ' + s.dayLabel : ''));
                }

                addDetailMetaRow(metaEl, 'clock', fmtClock(eff.startTime) + ' – ' + fmtClock(eff.endTime));
                if (eff.location) { addDetailMetaRow(metaEl, 'pin', eff.location); }
                else if (eff.modality === 'Async') { addDetailMetaRow(metaEl, 'pin', 'Self-paced / Asynchronous'); }
                if (eff.instructor) { addDetailMetaRow(metaEl, 'user', eff.instructor); }
                if (ex && ex.reason) { addDetailMetaRow(metaEl, 'info', 'Reason: ' + ex.reason); }
                if (eff.notes) { notesEl.textContent = eff.notes; notesEl.hidden = false; }

                // 1-Click Restore / Revert for Cancelled or Modified occurrences (RBAC-checked)
                if (ex && canRestoreException(s, ex)) {
                    var restBtn = el('button', 'cal-btn cal-btn-primary');
                    restBtn.type = 'button';
                    restBtn.appendChild(ico('restore'));
                    restBtn.appendChild(el('span', null, isCancelled ? 'Restore Class' : 'Revert to Weekly Default'));
                    restBtn.addEventListener('click', async function () {
                        restBtn.disabled = true;
                        var prevExceptions = exceptions.slice();
                        removeException(s.id, useOrig);
                        try {
                            await persistSession(s);
                            renderAll();
                            closeOverlay();
                            toast(isCancelled ? 'Class session restored.' : 'Reverted to weekly default.');
                        } catch (err) {
                            exceptions = prevExceptions;
                            renderAll();
                            toast((err && err.message) || 'Could not restore class session.', true);
                        } finally {
                            restBtn.disabled = false;
                        }
                    });
                    footEl.appendChild(restBtn);
                }

                if (canOverrideSession(s) && !isCancelled && !isMovedOrigin) {
                    var eBtn = el('button', 'cal-btn cal-btn-ghost', 'Edit');
                    eBtn.type = 'button';
                    eBtn.addEventListener('click', function () { closeOverlay(); openEditSession(s, useOcc, useOrig); });
                    footEl.appendChild(eBtn);

                    var cBtn = el('button', 'cal-btn cal-btn-danger-outline', isRecurring ? 'Cancel / Delete' : 'Delete');
                    cBtn.type = 'button';
                    cBtn.addEventListener('click', function () {
                        closeOverlay();
                        if (isRecurring) { openCancelModal(s, useOcc, useOrig); }
                        else { openDeleteModal('schedule', s); }
                    });
                    footEl.appendChild(cBtn);
                } else if (isCancelled && canManageSeries(s)) {
                    var delSBtn = el('button', 'cal-btn cal-btn-danger-outline', 'Delete Series');
                    delSBtn.type = 'button';
                    delSBtn.addEventListener('click', function () { closeOverlay(); openDeleteModal('schedule', s); });
                    footEl.appendChild(delSBtn);
                }

                if (!ex || !canRestoreException(s, ex)) {
                    var closeB = el('button', 'cal-btn cal-btn-primary', 'Close');
                    closeB.type = 'button';
                    closeB.setAttribute('data-cal-close', '');
                    footEl.appendChild(closeB);
                }
            } else if (entryType === 'task') {
                var t = findTask(id);
                if (t && t.saving) { return; }
                if (!t) { return; }
                badges.appendChild(el('span', 'cal-tag', t.courseCode));
                badges.appendChild(el('span', 'cal-scope-badge ' + (t.scope === 'Class' ? 'cal-scope-class' : 'cal-scope-personal'), t.scope));
                if (t.completed) { badges.appendChild(el('span', 'cal-due cal-due-done', 'Done')); }
                else {
                    var cd = computeCountdown(t.dueAt, currentNow(), TODAY_YMD);
                    if (cd.label) { badges.appendChild(el('span', 'cal-due cal-due-' + cd.tone, cd.label)); }
                }
                titleEl.textContent = t.title;
                addDetailMetaRow(metaEl, 'clock', (t.dueAt ? 'Due ' : '') + fmtDueDetail(t.dueAt));
                if (t.author) { addDetailMetaRow(metaEl, 'user', t.author + ' (' + t.role + ')'); }
                if (t.notes) { notesEl.textContent = t.notes; notesEl.hidden = false; }

                var doneBtn = el('button', 'cal-btn cal-btn-primary', t.completed ? 'Reopen Task' : 'Mark Done');
                doneBtn.type = 'button';
                doneBtn.addEventListener('click', function () {
                    closeOverlay();
                    setCompletion(t, !t.completed);
                });
                footEl.appendChild(doneBtn);

                if (canManageTask(t)) {
                    var teBtn = el('button', 'cal-btn cal-btn-ghost', 'Edit');
                    teBtn.type = 'button';
                    teBtn.addEventListener('click', function () { closeOverlay(); openEditTask(t); });
                    footEl.appendChild(teBtn);

                    var tdBtn = el('button', 'cal-btn cal-btn-danger-outline', 'Delete');
                    tdBtn.type = 'button';
                    tdBtn.addEventListener('click', function () { closeOverlay(); openDeleteModal('task', t); });
                    footEl.appendChild(tdBtn);
                }
            } else if (entryType === 'event') {
                var ev = findEvent(id);
                if (!ev) { return; }
                badges.appendChild(el('span', 'cal-ev-badge cal-ev-badge-' + (ev.kind === 'Holiday' ? 'holiday' : 'exam'), ev.kind === 'Holiday' ? 'PH Holiday' : 'Academic Event'));
                if (ev.isNoClass) { badges.appendChild(el('span', 'cal-noclass-badge', 'No regular classes')); }
                titleEl.textContent = ev.title;
                var rangeTxt = ev.startDate === ev.endDate
                    ? fmtDateLong(ev.startDate) + ' (All day)'
                    : fmtDateShort(ev.startDate) + ' – ' + fmtDateShort(ev.endDate) + ' (All day)';
                addDetailMetaRow(metaEl, 'calendar', rangeTxt);
                if (ev.notes) { notesEl.textContent = ev.notes; notesEl.hidden = false; }

                var ecBtn = el('button', 'cal-btn cal-btn-primary', 'Close');
                ecBtn.type = 'button';
                ecBtn.setAttribute('data-cal-close', '');
                footEl.appendChild(ecBtn);
            }

            openOverlay(detailOv, detailOv.querySelector('[data-cal-close]'));
        }

        // ---- Day Overflow Popover Modal ----
        function renderDayModalContent(ymd) {
            $('calDayModalTitle').textContent = fmtDateLong(ymd);
            var all = getDayEntries(ymd, false);
            var hiddenCancelled = getHiddenCancelledForDate(ymd);
            var subParts = [all.length + (all.length === 1 ? ' item scheduled' : ' items scheduled')];
            if (hiddenCancelled.length) {
                subParts.push(hiddenCancelled.length + ' cancelled');
            }
            $('calDayModalSub').textContent = subParts.join(' \u00B7 ');

            var list = $('calDayModalList');
            clear(list);

            if (!all.length && !hiddenCancelled.length) {
                list.appendChild(el('p', 'cal-day-modal-empty', 'No classes, deadlines, or holidays on this day.'));
            } else {
                all.forEach(function (en) {
                    var row = el('button', 'cal-day-modal-item cal-ag-' + en.variant + (en.completed ? ' is-done' : ''));
                    row.type = 'button';
                    row.addEventListener('click', function () {
                        closeOverlay();
                        openDetail(en.entryType, en.refId, en.occDate, en.origDate);
                    });

                    var tTxt = en.entryType === 'session'
                        ? fmtClock(en.eff.startTime) + ' – ' + fmtClock(en.eff.endTime) + (en.isCancelled ? ' \u00B7 Cancelled' : (en.isMovedOrigin ? ' \u00B7 Moved' : (en.isModified ? ' \u00B7 Rescheduled' : '')))
                        : (en.entryType === 'task' ? 'Due ' + timeManilaFmt.format(new Date(en.raw.dueAt)) : 'All day');

                    row.appendChild(el('span', 'cal-day-modal-time', tTxt));
                    row.appendChild(el('strong', 'cal-day-modal-name', en.title));
                    list.appendChild(row);
                });

                if (hiddenCancelled.length) {
                    list.appendChild(buildCancelledFooterNote(hiddenCancelled, function () {
                        renderDayModalContent(ymd);
                    }));
                }
            }
        }

        function openDayModal(ymd) {
            dayModalYmd = ymd;
            renderDayModalContent(ymd);
            openOverlay(dayOv, dayOv.querySelector('[data-cal-close]'));
        }

        function jumpToTask(taskId) {
            var t = findTask(taskId);
            if (t && !t.dueAt) { openDetail('task', t.id); return; }
            if (!t) { return; }
            var ymd = isoToYmd(t.dueAt);
            if (!ymd) { return; }
            state.cursor = fromYmd(ymd);
            state.highlightYmd = ymd;
            renderCalendar();
            openDetail('task', t.id, ymd, ymd);
        }

        // ---- Add / Edit Modal ----
        function selectedItemType() {
            if (!CAN_MANAGE_CLASS) { return 'Personal'; }
            var checked = form.querySelector('input[name="ItemType"]:checked');
            return checked ? checked.value : 'Personal';
        }

        function selectedEditScope() {
            if (!editingId || editingKind !== 'schedule' || !editingIsRecurring) { return 'All'; }
            var checked = form.querySelector('input[name="EditScope"]:checked');
            return checked ? checked.value : 'Single';
        }

        function selectedModality() {
            var checked = form ? form.querySelector('input[name="Modality"]:checked') : null;
            return checked ? checked.value : 'F2F';
        }

        function setItemType(val) {
            if (!CAN_MANAGE_CLASS) { return; }
            var radio = form.querySelector('input[name="ItemType"][value="' + val + '"]');
            if (radio) { radio.checked = true; }
            syncFormTypeFields();
        }

        function syncModalityLocation() {
            if (!fLocation || !fLocationLabel) { return; }
            var mod = selectedModality();
            clear(fLocationLabel);
            if (mod === 'Online') {
                fLocationLabel.appendChild(document.createTextNode('Platform / Meeting Link '));
                var r1 = el('span', 'cal-req', '*');
                r1.setAttribute('aria-hidden', 'true');
                fLocationLabel.appendChild(r1);
                fLocation.placeholder = 'e.g. Google Meet / MS Teams';
            } else if (mod === 'Async') {
                fLocationLabel.appendChild(document.createTextNode('Platform / Notes '));
                fLocationLabel.appendChild(el('span', 'cal-opt', '(optional)'));
                fLocation.placeholder = 'e.g. Canvas / Self-paced module';
                setError(fLocation, locErr, '');
            } else {
                fLocationLabel.appendChild(document.createTextNode('Room / Location '));
                var r2 = el('span', 'cal-req', '*');
                r2.setAttribute('aria-hidden', 'true');
                fLocationLabel.appendChild(r2);
                fLocation.placeholder = 'e.g. Room E414';
            }
        }

        function syncRecurrenceFields() {
            var isSingleEdit = editingId && editingKind === 'schedule' && editingIsRecurring && selectedEditScope() === 'Single';
            var isOneTime = isSingleEdit || (fRecurrence && fRecurrence.value === 'OneTime');
            if (elDaySelectWrap) { elDaySelectWrap.hidden = isOneTime; }
            if (elOneTimeDateWrap) { elOneTimeDateWrap.hidden = !isOneTime; }
            if (elSchedWhenGroup) {
                elSchedWhenGroup.hidden = selectedItemType() !== 'Schedule' || isSingleEdit;
            }
            if (elReasonWrap) {
                elReasonWrap.hidden = !isSingleEdit;
            }
            if (editingId && editingKind === 'schedule' && formSubmit) {
                formSubmit.textContent = isSingleEdit ? 'Save This Session' : 'Save Weekly Series';
            }
        }

        function getSelectedCourseInstructor() {
            if (!fCourse || fCourse.selectedIndex < 0) { return ''; }
            var opt = fCourse.options[fCourse.selectedIndex];
            return opt ? (opt.getAttribute('data-instructor') || '').trim() : '';
        }

        function syncInstructorFromCourse(forceOnSubjectSwitch) {
            if (!fInstructor || !fCourse) { return; }
            var mapped = getSelectedCourseInstructor();
            if (forceOnSubjectSwitch) {
                instructorManuallyEdited = false;
                fInstructor.value = mapped;
                lastAutoFilledInstructor = mapped;
                return;
            }
            var cur = fInstructor.value.trim();
            if (!instructorManuallyEdited && (!cur || cur === lastAutoFilledInstructor)) {
                fInstructor.value = mapped;
                lastAutoFilledInstructor = mapped;
            }
        }

        function syncFormTypeFields() {
            var type = selectedItemType();
            var isSched = type === 'Schedule';
            var isClass = type === 'Class';

            if (elDueGroup) { elDueGroup.hidden = isSched; }
            if (elSchedFields) { elSchedFields.hidden = !isSched; }
            if (elUrgentWrap) { elUrgentWrap.hidden = !isClass; }

            if (fTitleLabel) {
                clear(fTitleLabel);
                fTitleLabel.appendChild(document.createTextNode(isSched ? 'Course Title ' : 'Title '));
                var req = el('span', 'cal-req', '*');
                req.setAttribute('aria-hidden', 'true');
                fTitleLabel.appendChild(req);
            }

            var generalOpt = fCourse ? fCourse.querySelector('option[value="General"]') : null;
            var firstCourseOpt = fCourse
                ? Array.prototype.find.call(fCourse.options, function (o) { return o.value && o.value !== 'General'; })
                : null;
            if (generalOpt) {
                generalOpt.disabled = isSched && !!firstCourseOpt;
                if (isSched && fCourse.value === 'General' && firstCourseOpt) {
                    fCourse.value = (state.filterSubject !== 'All' && state.filterSubject !== 'General')
                        ? state.filterSubject
                        : firstCourseOpt.value;
                }
            }

            if (!editingId) {
                if (isSched) {
                    formHeading.textContent = 'Add Schedule Entry';
                    formSubmit.textContent = 'Add Schedule Entry';
                    syncInstructorFromCourse(false);
                } else if (isClass) {
                    formHeading.textContent = 'Add Class Deadline';
                    formSubmit.textContent = 'Add Class Deadline';
                } else {
                    formHeading.textContent = 'Add Task';
                    formSubmit.textContent = 'Add Task';
                }
            }

            syncRecurrenceFields();
            syncModalityLocation();
        }

        function updateCounters() {
            if (titleCount && fTitle) { titleCount.textContent = fTitle.value.length + ' / ' + TITLE_MAX; }
            if (notesCount && fNotes) { notesCount.textContent = fNotes.value.length + ' / ' + NOTES_MAX; }
        }

        function syncDueClearBtn() {
            if (elDueClearBtn && fDueAt) {
                elDueClearBtn.disabled = !fDueAt.value.trim();
            }
        }

        function setError(input, errEl, msg) {
            if (errEl) { errEl.textContent = msg; }
            if (!input) { return; }
            if (msg) { input.setAttribute('aria-invalid', 'true'); input.classList.add('cal-input-invalid'); }
            else { input.removeAttribute('aria-invalid'); input.classList.remove('cal-input-invalid'); }
        }

        function clearAllErrors() {
            setError(fTitle, titleErr, '');
            setError(fDueAt, dueErr, '');
            setError(fStartDate, dateErr, '');
            setError(fStartTime, timeErr, '');
            setError(fEndTime, timeErr, '');
            setError(fLocation, locErr, '');
            setError(fNotes, notesErr, '');
        }

        function setTypeRadiosDisabled(disabled) {
            if (!elTypeFieldset) { return; }
            var radios = elTypeFieldset.querySelectorAll('input[name="ItemType"]');
            for (var i = 0; i < radios.length; i++) { radios[i].disabled = disabled; }
        }

        function applyDuePreset(preset) {
            if (preset === 'clear') {
                fDueAt.value = '';
                setError(fDueAt, dueErr, '');
                syncDueClearBtn();
                return;
            }
            var now = currentNow();
            var target = new Date(now.getFullYear(), now.getMonth(), now.getDate(), 23, 59, 0, 0);
            if (preset === 'tonight') {
                if (target.getTime() <= now.getTime()) { target.setDate(target.getDate() + 1); }
            } else if (preset === 'tomorrow') {
                target.setDate(target.getDate() + 1);
            } else if (preset === 'nextweek') {
                target.setDate(target.getDate() + 7);
            }
            fDueAt.value = toLocalInputValue(target);
            setError(fDueAt, dueErr, '');
            syncDueClearBtn();
        }

        function openAddModal(defaultType, prefillYmd, prefillHour) {
            editingKind = defaultType === 'Schedule' ? 'schedule' : 'task';
            editingId = 0;
            editingOccDate = '';
            editingOrigDate = '';
            editingIsRecurring = false;
            instructorManuallyEdited = false;
            lastAutoFilledInstructor = '';
            form.reset();
            clearAllErrors();
            setTypeRadiosDisabled(false);
            if (elTypeFieldset) { elTypeFieldset.hidden = false; }
            if (elEditScopeWrap) { elEditScopeWrap.hidden = true; }
            fId.value = '0';
            if (fOrigDate) { fOrigDate.value = ''; }

            var defaultSubj = state.filterSubject !== 'All' ? state.filterSubject : 'General';
            if (fCourse) { fCourse.value = defaultSubj; }

            if (CAN_MANAGE_CLASS) { setItemType(defaultType || 'Personal'); }
            else { syncFormTypeFields(); }

            var targetYmd = prefillYmd || TODAY_YMD;
            if (fDay) { fDay.value = dayKeyOf(fromYmd(targetYmd)); }
            if (fStartDate) { fStartDate.value = targetYmd; }

            if (prefillHour) {
                fStartTime.value = prefillHour;
                var endHr = Math.min(22, parseInt(prefillHour.split(':')[0], 10) + 1);
                fEndTime.value = pad2(endHr) + ':00';
                fDueAt.value = targetYmd + 'T' + prefillHour;
            } else if (prefillYmd) {
                fDueAt.value = targetYmd + 'T23:59';
            } else {
                fDueAt.value = toYmd(addDays(TODAY_DATE, 1)) + 'T23:59';
            }

            updateCounters();
            syncDueClearBtn();
            openOverlay(formOv, fTitle);
        }

        function openEditTask(task) {
            if (!task || !canManageTask(task)) { return; }
            editingKind = 'task';
            editingId = task.id;
            editingIsRecurring = false;
            instructorManuallyEdited = false;
            lastAutoFilledInstructor = '';
            form.reset();
            clearAllErrors();
            if (elTypeFieldset) { elTypeFieldset.hidden = false; }
            if (elEditScopeWrap) { elEditScopeWrap.hidden = true; }
            fId.value = String(task.id);
            formHeading.textContent = task.scope === 'Class' ? 'Edit Class Deadline' : 'Edit Personal Task';
            formSubmit.textContent = 'Save Changes';
            if (CAN_MANAGE_CLASS) {
                setItemType(task.scope === 'Class' ? 'Class' : 'Personal');
                setTypeRadiosDisabled(true);
            } else {
                syncFormTypeFields();
            }
            fTitle.value = task.title;
            fCourse.value = task.courseCode;
            fDueAt.value = task.dueAt ? isoToManilaInputValue(task.dueAt) : '';
            if (fUrgent) { fUrgent.checked = !!task.urgent; }
            fNotes.value = task.notes || '';
            updateCounters();
            syncDueClearBtn();
            openOverlay(formOv, fTitle);
        }

        function populateSessionFieldsForScope(session, scope) {
            var ex = scope === 'Single' ? findException(session.id, editingOrigDate) : null;
            var eff = resolveSessionOnDate(session, editingOccDate, ex);
            fTitle.value = session.courseTitle;
            fCourse.value = session.courseCode;
            fDay.value = session.dayKey;
            fStartDate.value = (ex && ex.newDate) ? ex.newDate : editingOccDate;
            fStartTime.value = eff.startTime || '13:30';
            fEndTime.value = eff.endTime || '15:30';
            fLocation.value = eff.location || '';
            fInstructor.value = eff.instructor || '';
            lastAutoFilledInstructor = getSelectedCourseInstructor();
            instructorManuallyEdited = !!(eff.instructor && eff.instructor.trim() !== lastAutoFilledInstructor);
            fNotes.value = eff.notes || '';
            if (fReason) { fReason.value = ex ? (ex.reason || '') : ''; }
            var modRadio = form.querySelector('input[name="Modality"][value="' + eff.modality + '"]');
            if (modRadio) { modRadio.checked = true; }
            syncRecurrenceFields();
            syncModalityLocation();
            updateCounters();
        }

        function openEditSession(session, occDate, origDate) {
            if (!session || !canOverrideSession(session)) { return; }
            editingKind = 'schedule';
            editingId = session.id;
            editingOccDate = occDate || session.startDate || TODAY_YMD;
            editingOrigDate = origDate || editingOccDate;
            editingIsRecurring = session.recurrence !== 'OneTime';
            form.reset();
            clearAllErrors();
            fId.value = String(session.id);
            if (fOrigDate) { fOrigDate.value = editingOrigDate; }

            formHeading.textContent = 'Edit Schedule Entry';
            setItemType('Schedule');
            setTypeRadiosDisabled(true);

            // Hide ItemType switcher while editing recurring class so the Apply Changes To toggle sits cleanly at top.
            if (elTypeFieldset) { elTypeFieldset.hidden = editingIsRecurring; }

            if (elEditScopeWrap) {
                elEditScopeWrap.hidden = !editingIsRecurring;
                if (editingIsRecurring) {
                    if (elScopeSingleLabel) {
                        elScopeSingleLabel.textContent = 'This session only (' + fmtMonthDay(editingOccDate) + ')';
                    }
                    var singleRadio = form.querySelector('input[name="EditScope"][value="Single"]');
                    if (singleRadio) { singleRadio.checked = true; }
                    if (elScopeAllOpt) {
                        var allowAll = canManageSeries(session);
                        elScopeAllOpt.hidden = !allowAll;
                        var allRadio = elScopeAllOpt.querySelector('input');
                        if (allRadio) { allRadio.disabled = !allowAll; }
                    }
                }
            }

            fRecurrence.value = session.recurrence || 'Weekly';
            populateSessionFieldsForScope(session, editingIsRecurring ? 'Single' : 'All');
            openOverlay(formOv, fTitle);
        }

        function validateForm() {
            var ok = true;
            var firstBad = null;
            var type = selectedItemType();
            var title = fTitle.value.trim();
            var notes = fNotes.value.trim();

            if (!title) { setError(fTitle, titleErr, 'Title is required.'); ok = false; firstBad = firstBad || fTitle; }
            else if (title.length > TITLE_MAX) { setError(fTitle, titleErr, 'Title must be ' + TITLE_MAX + ' characters or fewer.'); ok = false; firstBad = firstBad || fTitle; }
            else { setError(fTitle, titleErr, ''); }

            if (notes.length > NOTES_MAX) { setError(fNotes, notesErr, 'Notes must be ' + NOTES_MAX + ' characters or fewer.'); ok = false; firstBad = firstBad || fNotes; }
            else { setError(fNotes, notesErr, ''); }

            if (type === 'Schedule') {
                var st = fStartTime.value.trim();
                var et = fEndTime.value.trim();
                var loc = fLocation.value.trim();
                var mod = selectedModality();
                var needsDate = (editingId && editingKind === 'schedule' && editingIsRecurring && selectedEditScope() === 'Single')
                    || fRecurrence.value === 'OneTime';

                if (needsDate && !fStartDate.value.trim()) {
                    setError(fStartDate, dateErr, 'Date is required.'); ok = false; firstBad = firstBad || fStartDate;
                } else { setError(fStartDate, dateErr, ''); }

                if (!st || !et || parseMinutes(et) <= parseMinutes(st)) {
                    setError(fEndTime, timeErr, 'End time must be later than start time.');
                    ok = false; firstBad = firstBad || fEndTime;
                } else {
                    setError(fStartTime, timeErr, '');
                    setError(fEndTime, timeErr, '');
                }
                if (mod !== 'Async' && !loc) {
                    setError(fLocation, locErr, mod === 'Online' ? 'Platform or meeting link is required.' : 'Room or location is required.');
                    ok = false; firstBad = firstBad || fLocation;
                } else {
                    setError(fLocation, locErr, '');
                }
                setError(fDueAt, dueErr, '');
            } else {
                var dueRaw = fDueAt.value.trim();
                if (!dueRaw || isNaN(new Date(dueRaw).getTime())) {
                    setError(fDueAt, dueErr, 'Due date and time are required.');
                    ok = false; firstBad = firstBad || fDueAt;
                } else {
                    setError(fDueAt, dueErr, '');
                }
                setError(fStartTime, timeErr, '');
                setError(fLocation, locErr, '');
            }

            if (!ok && firstBad) { firstBad.focus(); }
            return ok;
        }

        async function onFormSubmit(e) {
            e.preventDefault();
            if (!validateForm()) { return; }
            if (formSubmit && formSubmit.disabled) { return; }

            var type = selectedItemType();
            if ((type === 'Class' || type === 'Schedule') && !CAN_MANAGE_CLASS) { type = 'Personal'; }

            var title = fTitle.value.trim();
            var course = fCourse.value;
            var notes = fNotes.value.trim();

            if (formSubmit) { formSubmit.disabled = true; }

            try {
                if (type === 'Schedule') {
                    var startTime = fStartTime.value.trim();
                    var endTime = fEndTime.value.trim();
                    var location = fLocation.value.trim();
                    var instructor = fInstructor.value.trim();
                    var modality = selectedModality();

                    if (editingId && editingKind === 'schedule') {
                        var exS = findSession(editingId);
                        if (!exS || !canOverrideSession(exS)) { closeOverlay(); return; }

                        if (editingIsRecurring && selectedEditScope() === 'Single') {
                            var newDate = fStartDate.value.trim() || editingOrigDate;
                            var reason = fReason ? fReason.value.trim() : '';
                            var prevExceptions = exceptions.slice();
                            upsertException({
                                scheduleEntryId: exS.id,
                                originalDate: editingOrigDate,
                                status: 'Modified',
                                newDate: newDate,
                                newStartTime: startTime,
                                newEndTime: endTime,
                                newModality: modality,
                                newLocation: location,
                                newInstructor: instructor,
                                newNotes: notes,
                                reason: reason,
                                updatedBy: ME.name,
                                updatedAt: new Date().toISOString()
                            });
                            try {
                                await persistSession(exS);
                            } catch (err) {
                                exceptions = prevExceptions;
                                throw err;
                            }
                            toast(newDate !== editingOrigDate
                                ? 'Class moved to ' + fmtMonthDay(newDate) + '.'
                                : 'Session updated for ' + fmtMonthDay(editingOrigDate) + '.');
                        } else {
                            if (!canManageSeries(exS)) { closeOverlay(); return; }
                            var recurrence = fRecurrence.value || 'Weekly';
                            var startDate = recurrence === 'OneTime' ? fStartDate.value.trim() : null;
                            var dayKey = recurrence === 'OneTime' && startDate ? dayKeyOf(fromYmd(startDate)) : fDay.value;
                            var updatedSession = {
                                id: exS.id,
                                courseCode: course,
                                courseTitle: title,
                                recurrence: recurrence,
                                startDate: startDate,
                                endDate: startDate,
                                dayKey: dayKey,
                                dayLabel: DAY_FULL[dayKey] || dayKey,
                                startTime: startTime,
                                endTime: endTime,
                                isAllDay: false,
                                location: location,
                                modality: modality,
                                instructor: instructor,
                                author: exS.author,
                                role: exS.role,
                                canManage: exS.canManage,
                                notes: notes
                            };
                            await persistSession(updatedSession);
                            Object.assign(exS, updatedSession);
                            toast(recurrence === 'OneTime' ? 'Schedule entry updated.' : 'Weekly schedule updated.');
                        }
                    } else {
                        var newRec = fRecurrence.value || 'Weekly';
                        var newStartDate = newRec === 'OneTime' ? fStartDate.value.trim() : null;
                        var newDayKey = newRec === 'OneTime' && newStartDate ? dayKeyOf(fromYmd(newStartDate)) : fDay.value;
                        var draftSession = {
                            id: 0,
                            courseCode: course,
                            courseTitle: title,
                            dayKey: newDayKey,
                            dayLabel: DAY_FULL[newDayKey] || newDayKey,
                            startTime: startTime,
                            endTime: endTime,
                            recurrence: newRec,
                            startDate: newStartDate,
                            endDate: newStartDate,
                            isAllDay: false,
                            location: location,
                            modality: modality,
                            instructor: instructor,
                            author: ME.name,
                            role: ME.role,
                            canManage: true,
                            notes: notes
                        };
                        var createdSched = await apiPostJson(CALENDAR_API_URL, buildSchedulePayload(draftSession, []));
                        draftSession.id = createdSched.calendarID;
                        draftSession.courseCode = createdSched.courseCode || 'General';
                        schedule.push(draftSession);
                        toast('Schedule entry saved.');
                    }
                } else {
                    var dueIso = parseManilaLocalToIso(fDueAt.value.trim());
                    var scope = type === 'Class' ? 'Class' : 'Personal';
                    var urgent = scope === 'Class' && fUrgent ? !!fUrgent.checked : false;
                    var apiCourse = (!course || course === 'General') ? null : course;

                    if (editingId && editingKind === 'task') {
                        var exT = findTask(editingId);
                        if (!exT || !canManageTask(exT)) { closeOverlay(); return; }

                        if (exT.scope === 'Personal') {
                            var updatedPersonal = await apiPostJson(TODOS_API_URL + '/' + exT.toDoId + '/update', {
                                title: title,
                                courseCode: apiCourse,
                                dueAt: dueIso,
                                notes: notes || null
                            });
                            exT.title = updatedPersonal.title || title;
                            exT.courseCode = updatedPersonal.courseCode || 'General';
                            exT.dueAt = updatedPersonal.deadline || dueIso;
                            exT.notes = updatedPersonal.notes || notes;
                            exT.completed = updatedPersonal.status === 'Completed';
                            exT.missing = updatedPersonal.status === 'Missing';
                            toast('Personal task updated.');
                        } else if (exT.calendarId) {
                            var updatedCal = await apiPostJson(CALENDAR_API_URL + '/' + exT.calendarId + '/update', {
                                title: title,
                                courseCode: apiCourse,
                                deadline: dueIso,
                                body: notes || null
                            });
                            exT.title = updatedCal.title || title;
                            exT.courseCode = updatedCal.courseCode || 'General';
                            exT.dueAt = updatedCal.deadline || dueIso;
                            exT.urgent = urgent;
                            exT.notes = updatedCal.body || notes;
                            exT.missing = !exT.completed && Date.parse(exT.dueAt) <= currentNow().getTime();
                            toast('Class deadline updated.');
                        }
                    } else if (scope === 'Class') {
                        var createdCal = await apiPostJson(CALENDAR_API_URL, {
                            title: title,
                            courseCode: apiCourse,
                            deadline: dueIso,
                            body: notes || null
                        });
                        await apiPostJson(CALENDAR_API_URL + '/' + createdCal.calendarID + '/assign-tasks');

                        var matchedToDo = null;
                        var freshRes = await fetch(TODOS_API_URL, { cache: 'no-store', redirect: 'error' });
                        if (freshRes.ok) {
                            var freshTasks = await freshRes.json();
                            if (Array.isArray(freshTasks)) {
                                for (var fi = 0; fi < freshTasks.length; fi++) {
                                    if (freshTasks[fi].calendarID === createdCal.calendarID) {
                                        matchedToDo = freshTasks[fi];
                                        break;
                                    }
                                }
                            }
                        }

                        if (matchedToDo) {
                            tasks.push({
                                id: matchedToDo.toDoID,
                                toDoId: matchedToDo.toDoID,
                                calendarId: createdCal.calendarID,
                                title: matchedToDo.title || title,
                                courseCode: matchedToDo.courseCode || 'General',
                                scope: 'Class',
                                dueAt: matchedToDo.deadline || dueIso,
                                endDate: null,
                                isAllDay: false,
                                urgent: urgent,
                                completed: matchedToDo.status === 'Completed',
                                missing: matchedToDo.status === 'Missing',
                                notes: matchedToDo.notes || notes,
                                author: ME.name,
                                role: ME.role,
                                canManage: true
                            });
                        }
                        toast('Class deadline saved and synced.');
                    } else {
                        var createdPersonal = await apiPostJson(TODOS_API_URL, {
                            title: title,
                            courseCode: apiCourse,
                            dueAt: dueIso,
                            notes: notes || null
                        });
                        tasks.push({
                            id: createdPersonal.toDoID,
                            toDoId: createdPersonal.toDoID,
                            calendarId: createdPersonal.calendarID || null,
                            title: createdPersonal.title || title,
                            courseCode: createdPersonal.courseCode || 'General',
                            scope: 'Personal',
                            dueAt: createdPersonal.deadline || dueIso,
                            endDate: null,
                            isAllDay: false,
                            urgent: false,
                            completed: createdPersonal.status === 'Completed',
                            missing: createdPersonal.status === 'Missing',
                            notes: createdPersonal.notes || notes,
                            author: ME.name,
                            role: ME.role,
                            canManage: true
                        });
                        toast('Personal task saved.');
                    }
                }

                renderAll();
                closeOverlay();
            } catch (err) {
                toast((err && err.message) || 'Could not save changes. Please try again.', true);
            } finally {
                if (formSubmit) { formSubmit.disabled = false; }
            }
        }

        // ---- 2-Choice Cancel / Remove Recurring Class Modal ----
        function syncCancelChoiceUI() {
            var checked = cancelOv ? cancelOv.querySelector('input[name="CancelScope"]:checked') : null;
            var isAll = checked && checked.value === 'All';
            var singleCard = $('calCancelSingleCard');
            var allCard = $('calCancelAllCard');
            var reasonWrap = $('calCancelReasonWrap');
            var confirmBtn = $('calCancelConfirmBtn');

            if (singleCard) { singleCard.classList.toggle('is-checked', !isAll); }
            if (allCard) { allCard.classList.toggle('is-checked', !!isAll); }
            if (reasonWrap) { reasonWrap.hidden = !!isAll; }
            if (confirmBtn) {
                confirmBtn.textContent = isAll ? 'Delete Entire Series' : 'Cancel This Session';
                confirmBtn.classList.toggle('cal-btn-danger', !!isAll);
                confirmBtn.classList.toggle('cal-btn-primary', !isAll);
            }
        }

        function openCancelModal(session, occDate, origDate) {
            if (!session || !canOverrideSession(session) || !cancelOv) { return; }
            cancelTarget = { session: session, occDate: occDate, origDate: origDate };
            $('calCancelSub').textContent = session.courseCode + ' — ' + fmtDateShort(occDate);
            $('calCancelSingleTitle').textContent = 'This session only (' + fmtMonthDay(occDate) + ')';
            var reasonIn = $('calCancelReason');
            if (reasonIn) { reasonIn.value = ''; }

            var singleRadio = cancelOv.querySelector('input[name="CancelScope"][value="Single"]');
            if (singleRadio) { singleRadio.checked = true; }

            var allCard = $('calCancelAllCard');
            if (allCard) {
                var allowSeries = canManageSeries(session);
                allCard.hidden = !allowSeries;
                var allRadio = allCard.querySelector('input');
                if (allRadio) { allRadio.disabled = !allowSeries; }
            }

            syncCancelChoiceUI();
            openOverlay(cancelOv, $('calCancelReason') || $('calCancelKeepBtn'));
        }

        // ---- Simple Delete Modal (Tasks & One-Time Sessions) ----
        function openDeleteModal(kind, item) {
            if (!item) { return; }
            if (kind === 'task' && !canManageTask(item)) { return; }
            if (kind === 'schedule' && !canManageSeries(item)) { return; }
            deleteTarget = { kind: kind, id: item.id };
            $('calDeleteTitle').textContent = kind === 'schedule' ? 'Delete this class series?' : 'Delete this task?';
            var label = kind === 'schedule' ? (item.courseCode + ' — ' + item.courseTitle) : item.title;
            $('calDeleteName').textContent = '\u201C' + label + '\u201D';
            openOverlay(delOv, $('calDeleteCancel'));
        }

        // ---- Event Listeners ----
        document.addEventListener('click', function (e) {
            if (elFilterPopover && !elFilterPopover.hidden) {
                var wrap = elFilterBtn ? elFilterBtn.closest('.cal-filter-wrap') : null;
                if (wrap && !wrap.contains(e.target)) { closeFilterPopover(); }
            }
        });

        if (elFilterBtn && elFilterPopover) {
            elFilterBtn.addEventListener('click', function () {
                var nextHidden = !elFilterPopover.hidden;
                elFilterPopover.hidden = nextHidden;
                elFilterBtn.setAttribute('aria-expanded', nextHidden ? 'false' : 'true');
            });
        }

        if (elFilterSubject) {
            elFilterSubject.addEventListener('change', function () { state.filterSubject = elFilterSubject.value || 'All'; renderAll(); });
        }
        if (cbClasses) { cbClasses.addEventListener('change', function () { state.showClasses = cbClasses.checked; renderAll(); }); }
        if (cbDeadlines) { cbDeadlines.addEventListener('change', function () { state.showDeadlines = cbDeadlines.checked; renderAll(); }); }
        if (cbPersonal) { cbPersonal.addEventListener('change', function () { state.showPersonal = cbPersonal.checked; renderAll(); }); }
        if (cbHolidays) { cbHolidays.addEventListener('change', function () { state.showHolidays = cbHolidays.checked; renderAll(); }); }
        if (cbCancelled) { cbCancelled.addEventListener('change', function () { state.showCancelled = cbCancelled.checked; renderAll(); }); }

        if (elFilterResetBtn) {
            elFilterResetBtn.addEventListener('click', function () {
                state.filterSubject = 'All';
                state.filterModality = 'All';
                state.showClasses = true;
                state.showDeadlines = true;
                state.showPersonal = true;
                state.showHolidays = true;
                state.showCancelled = false;
                renderAll();
            });
        }

        root.addEventListener('click', function (e) {
            var t = e.target;
            if (!t || !t.closest) { return; }

            // 1-click Restore / Revert button in Agenda
            var restBtn = t.closest('[data-cal-restore-session]');
            if (restBtn) {
                var sId = parseInt(restBtn.getAttribute('data-cal-restore-session') || '0', 10);
                var orig = restBtn.getAttribute('data-cal-restore-orig') || '';
                var kind = restBtn.getAttribute('data-cal-restore-kind') || 'cancelled';
                var sObj = findSession(sId);
                var exObj = findException(sId, orig);
                if (sObj && canRestoreException(sObj, exObj)) {
                    restBtn.disabled = true;
                    var prevEx = exceptions.slice();
                    if (removeException(sId, orig)) {
                        persistSession(sObj).then(function () {
                            renderAll();
                            toast(kind === 'cancelled' ? 'Class session restored.' : 'Reverted to weekly default.');
                        }).catch(function (err) {
                            exceptions = prevEx;
                            renderAll();
                            toast((err && err.message) || 'Could not restore class session.', true);
                        });
                    } else {
                        restBtn.disabled = false;
                    }
                }
                return;
            }

            var openEl = t.closest('[data-cal-open]');
            if (openEl) {
                openDetail(
                    openEl.getAttribute('data-cal-open'),
                    parseInt(openEl.getAttribute('data-cal-id') || '0', 10),
                    openEl.getAttribute('data-cal-occ-date') || '',
                    openEl.getAttribute('data-cal-orig-date') || ''
                );
                return;
            }

            var dayOpen = t.closest('[data-cal-day-open]');
            if (dayOpen) { openDayModal(dayOpen.getAttribute('data-cal-day-open')); return; }

            var jumpBtn = t.closest('[data-cal-jump-task]');
            if (jumpBtn) { jumpToTask(parseInt(jumpBtn.getAttribute('data-cal-jump-task') || '0', 10)); return; }

            var navBtn = t.closest('[data-cal-nav]');
            if (navBtn) {
                var nav = navBtn.getAttribute('data-cal-nav');
                state.highlightYmd = '';
                if (nav === 'today') {
                    state.cursor = new Date(TODAY_DATE.getFullYear(), TODAY_DATE.getMonth(), TODAY_DATE.getDate());
                } else if (state.view === 'month') {
                    state.cursor = new Date(state.cursor.getFullYear(), state.cursor.getMonth() + (nav === 'next' ? 1 : -1), 1);
                } else if (state.view === 'week') {
                    state.cursor = addDays(state.cursor, nav === 'next' ? 7 : -7);
                } else {
                    state.cursor = addDays(state.cursor, nav === 'next' ? 14 : -14);
                }
                renderCalendar();
                return;
            }

            var viewBtn = t.closest('[data-cal-view]');
            if (viewBtn) { state.view = viewBtn.getAttribute('data-cal-view') || 'month'; renderAll(); return; }

            var modBtn = t.closest('[data-cal-mod]');
            if (modBtn) { state.filterModality = modBtn.getAttribute('data-cal-mod') || 'All'; renderAll(); return; }

            var tabBtn = t.closest('[data-cal-tab]');
            if (tabBtn) { state.railTab = tabBtn.getAttribute('data-cal-tab') || 'pending'; syncRailUI(); renderRail(); return; }

            var scBtn = t.closest('[data-cal-scope]');
            if (scBtn) { state.railScope = scBtn.getAttribute('data-cal-scope') || 'all'; syncRailUI(); renderRail(); return; }

            var actBtn = t.closest('[data-cal-action]');
            if (actBtn) {
                var act = actBtn.getAttribute('data-cal-action');
                var id = parseInt(actBtn.getAttribute('data-id') || '0', 10);
                if (act === 'add') { openAddModal('Personal', null, null); }
                else if (act === 'edit-task') { openEditTask(findTask(id)); }
                else if (act === 'delete-task') { openDeleteModal('task', findTask(id)); }
                else if (act === 'clear-rail') {
                    state.railSearch = '';
                    state.railScope = 'all';
                    if (elTaskSearch) { elTaskSearch.value = ''; }
                    syncRailUI();
                    renderRail();
                }
                return;
            }

            var monthCell = t.closest('.cal-month-cell');
            if (monthCell && !t.closest('button')) {
                openAddModal('Personal', monthCell.getAttribute('data-cal-date'), null);
                return;
            }

            var wkSlot = t.closest('.cal-week-slot');
            if (wkSlot) {
                openAddModal('Personal', wkSlot.getAttribute('data-cal-slot-date'), wkSlot.getAttribute('data-cal-slot-hour'));
            }
        });

        root.addEventListener('change', function (e) {
            var t = e.target;
            if (!t || !t.hasAttribute || !t.hasAttribute('data-cal-toggle')) { return; }
            var id = parseInt(t.getAttribute('data-cal-toggle') || '0', 10);
            var item = findTask(id);
            if (!item) { return; }
            setCompletion(item, t.checked);
        });

        if (elTaskSearch) {
            elTaskSearch.addEventListener('input', function () { state.railSearch = elTaskSearch.value; renderRail(); });
        }

        var dayModalAddBtn = $('calDayModalAddBtn');
        if (dayModalAddBtn) {
            dayModalAddBtn.addEventListener('click', function () {
                var ymd = dayModalYmd;
                closeOverlay();
                openAddModal('Personal', ymd, null);
            });
        }

        wireOverlay(detailOv);
        wireOverlay(dayOv);
        wireOverlay(formOv);
        wireOverlay(cancelOv);
        wireOverlay(delOv);

        if (form) {
            form.addEventListener('submit', onFormSubmit);
            form.addEventListener('change', function (e) {
                if (e.target && e.target.name === 'ItemType') { syncFormTypeFields(); }
                else if (e.target && e.target.name === 'EditScope') {
                    var s = findSession(editingId);
                    if (s) { populateSessionFieldsForScope(s, selectedEditScope()); }
                }
                else if (e.target && e.target.name === 'Modality') { syncModalityLocation(); }
                else if (e.target === fCourse) { syncInstructorFromCourse(true); }
                else if (e.target === fRecurrence) { syncRecurrenceFields(); }
                else if (e.target === fDueAt) { setError(fDueAt, dueErr, ''); syncDueClearBtn(); }
            });
            form.addEventListener('click', function (e) {
                var t = e.target;
                if (!t || !t.closest) { return; }
                var presetBtn = t.closest('[data-cal-preset]');
                if (presetBtn && !presetBtn.disabled) { applyDuePreset(presetBtn.getAttribute('data-cal-preset') || ''); }
            });

            fTitle.addEventListener('input', function () { updateCounters(); if (fTitle.value.trim()) { setError(fTitle, titleErr, ''); } });
            fNotes.addEventListener('input', updateCounters);
            fDueAt.addEventListener('input', function () { setError(fDueAt, dueErr, ''); syncDueClearBtn(); });
            if (fStartTime) { fStartTime.addEventListener('input', function () { setError(fStartTime, timeErr, ''); setError(fEndTime, timeErr, ''); }); }
            if (fEndTime) { fEndTime.addEventListener('input', function () { setError(fStartTime, timeErr, ''); setError(fEndTime, timeErr, ''); }); }
            if (fLocation) { fLocation.addEventListener('input', function () { if (fLocation.value.trim()) { setError(fLocation, locErr, ''); } }); }
            if (fInstructor) { fInstructor.addEventListener('input', function () { instructorManuallyEdited = true; }); }
        }

        if (cancelOv) {
            cancelOv.addEventListener('change', function (e) {
                if (e.target && e.target.name === 'CancelScope') { syncCancelChoiceUI(); }
            });
            var cancelConfirm = $('calCancelConfirmBtn');
            if (cancelConfirm) {
                cancelConfirm.addEventListener('click', async function () {
                    if (!cancelTarget || cancelConfirm.disabled) { closeOverlay(); return; }
                    var checked = cancelOv.querySelector('input[name="CancelScope"]:checked');
                    var isAll = checked && checked.value === 'All';
                    var s = cancelTarget.session;
                    var orig = cancelTarget.origDate;

                    cancelConfirm.disabled = true;
                    try {
                        if (isAll) {
                            if (canManageSeries(s)) {
                                await apiPostJson(CALENDAR_API_URL + '/' + s.id + '/archive');
                                schedule = schedule.filter(function (x) { return x.id !== s.id; });
                                exceptions = exceptions.filter(function (ex) { return ex.scheduleEntryId !== s.id; });
                                toast('Weekly class series deleted.');
                            }
                        } else if (canOverrideSession(s)) {
                            var reasonEl = $('calCancelReason');
                            var reason = reasonEl ? reasonEl.value.trim() : '';
                            var prevExceptions = exceptions.slice();
                            upsertException({
                                scheduleEntryId: s.id,
                                originalDate: orig,
                                status: 'Cancelled',
                                newDate: null,
                                newStartTime: null,
                                newEndTime: null,
                                newModality: null,
                                newLocation: null,
                                newInstructor: null,
                                newNotes: null,
                                reason: reason,
                                updatedBy: ME.name,
                                updatedAt: new Date().toISOString()
                            });
                            try {
                                await persistSession(s);
                            } catch (err) {
                                exceptions = prevExceptions;
                                throw err;
                            }
                            toast('Class cancelled for ' + fmtMonthDay(orig) + '.');
                        }

                        cancelTarget = null;
                        renderAll();
                        closeOverlay();
                    } catch (err) {
                        toast((err && err.message) || 'Could not update class schedule.', true);
                    } finally {
                        cancelConfirm.disabled = false;
                    }
                });
            }
        }

        var delConfirm = $('calDeleteConfirm');
        if (delConfirm) {
            delConfirm.addEventListener('click', async function () {
                if (!deleteTarget || delConfirm.disabled) { closeOverlay(); return; }
                delConfirm.disabled = true;
                try {
                    if (deleteTarget.kind === 'task') {
                        var t = findTask(deleteTarget.id);
                        if (t && canManageTask(t)) {
                            if (t.scope === 'Personal') {
                                await apiPostJson(TODOS_API_URL + '/' + t.toDoId + '/delete');
                            } else if (t.calendarId) {
                                await apiPostJson(CALENDAR_API_URL + '/' + t.calendarId + '/archive');
                            }
                            tasks = tasks.filter(function (x) { return x.id !== deleteTarget.id; });
                            toast('Task deleted.');
                        }
                    } else if (deleteTarget.kind === 'schedule') {
                        var s = findSession(deleteTarget.id);
                        if (s && canManageSeries(s)) {
                            await apiPostJson(CALENDAR_API_URL + '/' + s.id + '/archive');
                            schedule = schedule.filter(function (x) { return x.id !== deleteTarget.id; });
                            exceptions = exceptions.filter(function (ex) { return ex.scheduleEntryId !== deleteTarget.id; });
                            toast('Schedule entry deleted.');
                        }
                    }
                    deleteTarget = null;
                    renderAll();
                    closeOverlay();
                } catch (err) {
                    toast((err && err.message) || 'Could not delete item.', true);
                } finally {
                    delConfirm.disabled = false;
                }
            });
        }

        renderAll();

        if (cfg.openCreateOnLoad) {
            openAddModal(CAN_MANAGE_CLASS ? 'Class' : 'Personal', TODAY_YMD, null);
        }
    }

    window.KokuCalendar = { init: init };
})(window, document);
