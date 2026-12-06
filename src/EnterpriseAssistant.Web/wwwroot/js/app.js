(() => {
    "use strict";

    // --- State ---
    const state = {
        sessionId: (window.crypto && crypto.randomUUID) ? crypto.randomUUID() : `sess-${Date.now()}`,
        csrfToken: null,
        user: { userId: "", userName: "User", email: "", environment: "DEV" },
        activeView: "chat",
        lastUserMessage: "",
        dirtyFormId: null,
        pendingViewAction: null,
        readiness: {
            didKnowledge: false,
            didWorkflow: false,
            dismissed: localStorage.getItem("ea_readiness_dismissed") === "1"
        },
        pinned: loadJson("ea_pinned_workflows", []),
        activeTab: localStorage.getItem("ea_right_tab") || "work",
        insightsOpen: window.innerWidth > 960 && localStorage.getItem("ea_insights_closed") !== "1"
    };

    const WORKFLOW_META = {
        issueForm: { label: "Raise Issue", title: "Raise Issue" },
        pocForm: { label: "Request POC", title: "Request POC" },
        weekendForm: { label: "Weekend Exclusions", title: "Weekend Exclusion" }
    };

    // --- DOM References ---
    const el = {
        sidebar: document.getElementById("sidebar"),
        sidebarBackdrop: document.getElementById("sidebarBackdrop"),
        btnOpenSidebar: document.getElementById("btnOpenSidebar"),
        btnCloseSidebar: document.getElementById("btnCloseSidebar"),
        workspaceHeading: document.getElementById("workspaceHeading"),
        envBadge: document.getElementById("envBadge"),
        userAvatar: document.getElementById("userAvatar"),
        userName: document.getElementById("userName"),
        btnToggleInsights: document.getElementById("btnToggleInsights"),
        btnClearChat: document.getElementById("btnClearChat"),
        rightPanel: document.getElementById("rightPanel"),

        readinessStrip: document.getElementById("readinessStrip"),
        readinessSummary: document.getElementById("readinessSummary"),
        readinessPercent: document.getElementById("readinessPercent"),
        readinessProgressBar: document.getElementById("readinessProgressBar"),
        readinessProgressFill: document.getElementById("readinessProgressFill"),
        btnDismissReadiness: document.getElementById("btnDismissReadiness"),

        unsavedGuard: document.getElementById("unsavedGuard"),
        unsavedGuardText: document.getElementById("unsavedGuardText"),
        btnKeepEditing: document.getElementById("btnKeepEditing"),
        btnDiscardDraft: document.getElementById("btnDiscardDraft"),

        knowledgePanel: document.getElementById("knowledgePanel"),
        knowledgeQueryInput: document.getElementById("knowledgeQueryInput"),
        btnRunKnowledge: document.getElementById("btnRunKnowledge"),

        workflowContainer: document.getElementById("workflowContainer"),
        issueForm: document.getElementById("issueForm"),
        pocForm: document.getElementById("pocForm"),
        weekendForm: document.getElementById("weekendForm"),

        messages: document.getElementById("messages"),
        messageInput: document.getElementById("messageInput"),
        sendButton: document.getElementById("sendButton"),
        toastRegion: document.getElementById("toastRegion"),

        pinnedGroup: document.getElementById("pinnedGroup"),
        pinnedNavList: document.getElementById("pinnedNavList")
    };

    function loadJson(key, fallback) {
        try {
            const raw = localStorage.getItem(key);
            return raw ? JSON.parse(raw) : fallback;
        } catch {
            return fallback;
        }
    }

    function showToast(text) {
        const toast = document.createElement("div");
        toast.className = "toast-item";
        toast.textContent = text;
        el.toastRegion.appendChild(toast);
        setTimeout(() => toast.remove(), 3200);
    }

    function formatShortId(id) {
        return id && id.length > 8 ? id.slice(0, 8) : (id || "—");
    }

    function getNextSaturdayIso() {
        const d = new Date();
        const diff = (6 - d.getDay() + 7) % 7 || 7;
        d.setDate(d.getDate() + diff);
        return d.toISOString().slice(0, 10);
    }

    async function ensureCsrfToken() {
        if (state.csrfToken) return state.csrfToken;
        try {
            const res = await fetch("/api/antiforgery/token");
            if (res.ok) {
                const data = await res.json();
                state.csrfToken = data.token;
            }
        } catch (err) {
            console.error("Failed to fetch CSRF token", err);
        }
        return state.csrfToken;
    }

    async function loadUserContext() {
        try {
            const res = await fetch("/api/user");
            if (res.ok) {
                const data = await res.json();
                state.user = {
                    userId: data.userId || "",
                    userName: data.userName || "Enterprise User",
                    email: data.email || "",
                    environment: data.environment || "DEV"
                };
            }
        } catch (err) {
            console.error("Failed to load user context", err);
        }

        const initials = state.user.userName
            .split(/\s+/)
            .filter(Boolean)
            .slice(0, 2)
            .map(p => p[0].toUpperCase())
            .join("") || "U";

        el.userAvatar.textContent = initials;
        el.userName.textContent = state.user.userName;
        el.envBadge.textContent = state.user.environment;

        const reqInput = document.getElementById("issueRequester");
        if (reqInput) reqInput.value = state.user.userName;

        renderWelcomeMessage();
    }

    function renderWelcomeMessage() {
        if (el.messages.children.length > 0) return;
        appendMessageBubble(
            "assistant",
            `Welcome, ${state.user.userName}.\nAsk a question, pick a quick action below, or launch a workflow from the sidebar.`
        );
    }

    // --- Goal Gradient Readiness ---
    function updateReadiness() {
        if (state.readiness.dismissed) {
            el.readinessStrip.hidden = true;
            return;
        }
        el.readinessStrip.hidden = false;
        const completed = 2 + (state.readiness.didKnowledge ? 1 : 0) + (state.readiness.didWorkflow ? 1 : 0);
        const pct = Math.round((completed / 4) * 100);
        el.readinessPercent.textContent = `${pct}%`;
        el.readinessProgressFill.style.width = `${pct}%`;
        el.readinessProgressBar.setAttribute("aria-valuenow", String(pct));

        if (completed === 4) {
            el.readinessSummary.textContent = "All 4 onboarding milestones complete!";
        } else if (completed === 3) {
            const next = state.readiness.didKnowledge ? "submit a workflow" : "try Knowledge Search";
            el.readinessSummary.textContent = `3 of 4 complete — ${next} to finish setup`;
        } else {
            el.readinessSummary.textContent = "2 of 4 complete — Identity verified & plugins active";
        }
    }

    // --- Safe DOM Message Rendering (Zero innerHTML) ---
    function appendMessageBubble(role, text) {
        const row = document.createElement("div");
        row.className = `msg-row ${role}`;

        const bubble = document.createElement("div");
        bubble.className = role === "user" ? "user-msg" : "assistant-msg";
        bubble.textContent = text;

        const meta = document.createElement("div");
        meta.className = "msg-meta";
        meta.textContent = new Date().toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" });

        row.append(bubble, meta);
        el.messages.appendChild(row);
        el.messages.scrollTop = el.messages.scrollHeight;
    }

    function appendWorkflowConfirmation(title, id, details) {
        const row = document.createElement("div");
        row.className = "msg-row assistant";

        const bubble = document.createElement("div");
        bubble.className = "assistant-msg";

        const header = document.createElement("div");
        header.className = "msg-card-title";
        header.appendChild(document.createTextNode(title));

        if (id) {
            const idBtn = document.createElement("button");
            idBtn.type = "button";
            idBtn.className = "id-copy-btn";
            idBtn.title = "Copy full request ID";
            idBtn.textContent = `#${formatShortId(id)}`;
            idBtn.addEventListener("click", () => {
                navigator.clipboard?.writeText(id);
                showToast(`Copied ID ${formatShortId(id)}`);
            });
            header.appendChild(idBtn);
        }

        bubble.appendChild(header);

        details.forEach(line => {
            const div = document.createElement("div");
            div.textContent = line;
            bubble.appendChild(div);
        });

        row.appendChild(bubble);
        el.messages.appendChild(row);
        el.messages.scrollTop = el.messages.scrollHeight;
    }

    // --- Navigation & Unsaved Draft Guard (Loss Aversion) ---
    function isCurrentFormDirty() {
        if (!state.dirtyFormId) return false;
        const form = document.getElementById(state.dirtyFormId);
        if (!form || form.hidden) return false;
        const inputs = form.querySelectorAll("input:not([readonly]):not([type='date']), textarea");
        return Array.from(inputs).some(i => i.value.trim().length > 0);
    }

    function requestViewSwitch(targetView) {
        if (targetView !== state.activeView && isCurrentFormDirty()) {
            state.pendingViewAction = () => applyView(targetView);
            const name = WORKFLOW_META[state.dirtyFormId]?.title || "the current form";
            el.unsavedGuardText.textContent = `You have unsaved changes in ${name}. Discard them and switch views?`;
            el.unsavedGuard.hidden = false;
            return;
        }
        applyView(targetView);
    }

    function applyView(view) {
        el.unsavedGuard.hidden = true;
        state.pendingViewAction = null;
        state.activeView = view;

        el.knowledgePanel.hidden = view !== "knowledge";
        const isWorkflow = Boolean(WORKFLOW_META[view]);
        el.workflowContainer.hidden = !isWorkflow;
        el.issueForm.hidden = view !== "issueForm";
        el.pocForm.hidden = view !== "pocForm";
        el.weekendForm.hidden = view !== "weekendForm";
        state.dirtyFormId = isWorkflow ? view : null;

        document.querySelectorAll(".nav-btn").forEach(btn => {
            btn.classList.toggle("active", btn.dataset.view === view);
        });

        const titles = {
            chat: "Chat Assistant",
            knowledge: "Knowledge Search",
            issueForm: "Raise Issue",
            pocForm: "Request POC",
            weekendForm: "Weekend Exclusions"
        };
        el.workspaceHeading.textContent = titles[view] || "Chat Assistant";

        if (view === "knowledge") {
            el.knowledgeQueryInput.focus();
        } else if (view === "issueForm") {
            document.getElementById("issueTitle").focus();
            updateFormProgress();
        } else if (view === "pocForm") {
            document.getElementById("pocName").focus();
            updateFormProgress();
        } else if (view === "weekendForm") {
            const dateInput = document.getElementById("weekendDate");
            if (dateInput && !dateInput.value) dateInput.value = getNextSaturdayIso();
            document.getElementById("applicationName").focus();
            updateFormProgress();
        } else {
            el.messageInput.focus();
        }

        closeMobileSidebar();
    }

    function clearFormFields(formId) {
        const form = document.getElementById(formId);
        if (!form) return;
        form.querySelectorAll("input:not([readonly]), textarea").forEach(i => { i.value = ""; });
        if (formId === "issueForm") document.getElementById("issuePriority").value = "Medium";
        if (formId === "weekendForm") document.getElementById("weekendDate").value = getNextSaturdayIso();
        form.querySelectorAll(".inline-error").forEach(e => { e.hidden = true; e.textContent = ""; });
        updateFormProgress();
    }

    function updateFormProgress() {
        const issueTitleOk = document.getElementById("issueTitle").value.trim().length >= 3;
        document.getElementById("issueProgressPill").textContent = `${issueTitleOk ? 2 : 1} / 2 ready`;

        const pocTitleOk = document.getElementById("pocName").value.trim().length >= 3;
        document.getElementById("pocProgressPill").textContent = `${pocTitleOk ? 1 : 0} / 1 ready`;

        const appOk = document.getElementById("applicationName").value.trim().length >= 2;
        const dateOk = Boolean(document.getElementById("weekendDate").value);
        document.getElementById("weekendProgressPill").textContent = `${(appOk ? 1 : 0) + (dateOk ? 1 : 0)} / 2 ready`;
    }

    // --- IKEA Effect: Pinned Workflows & Panel Preferences ---
    function renderPinnedNav() {
        el.pinnedNavList.textContent = "";
        el.pinnedGroup.hidden = state.pinned.length === 0;

        state.pinned.forEach(viewId => {
            const meta = WORKFLOW_META[viewId];
            if (!meta) return;
            const btn = document.createElement("button");
            btn.type = "button";
            btn.className = `nav-btn${state.activeView === viewId ? " active" : ""}`;
            btn.dataset.view = viewId;
            btn.textContent = `★ ${meta.label}`;
            btn.addEventListener("click", () => requestViewSwitch(viewId));
            el.pinnedNavList.appendChild(btn);
        });

        document.querySelectorAll(".pin-btn").forEach(btn => {
            const isPinned = state.pinned.includes(btn.dataset.pin);
            btn.classList.toggle("pinned", isPinned);
            btn.textContent = isPinned ? "★" : "☆";
        });
    }

    function togglePin(viewId) {
        if (state.pinned.includes(viewId)) {
            state.pinned = state.pinned.filter(id => id !== viewId);
            showToast(`Unpinned ${WORKFLOW_META[viewId]?.label}`);
        } else {
            state.pinned.push(viewId);
            showToast(`Pinned ${WORKFLOW_META[viewId]?.label} to top`);
        }
        localStorage.setItem("ea_pinned_workflows", JSON.stringify(state.pinned));
        renderPinnedNav();
    }

    function applyRightPanelState() {
        el.rightPanel.classList.toggle("collapsed", !state.insightsOpen);
        el.btnToggleInsights.setAttribute("aria-expanded", String(state.insightsOpen));
    }

    function setRightTab(tab) {
        state.activeTab = tab;
        localStorage.setItem("ea_right_tab", tab);
        document.querySelectorAll(".tab-btn").forEach(b => {
            const active = b.dataset.tab === tab;
            b.classList.toggle("active", active);
            b.setAttribute("aria-selected", String(active));
        });
        document.getElementById("panelWork").hidden = tab !== "work";
        document.getElementById("panelSystem").hidden = tab !== "system";
    }

    // --- Chat & API Actions ---
    async function sendMessage(overrideText) {
        const text = (typeof overrideText === "string" ? overrideText : el.messageInput.value).trim();
        if (!text) return;

        state.lastUserMessage = text;
        appendMessageBubble("user", text);
        if (typeof overrideText !== "string") el.messageInput.value = "";

        el.sendButton.disabled = true;
        try {
            const token = await ensureCsrfToken();
            const headers = { "Content-Type": "application/json" };
            if (token) headers["X-CSRF-TOKEN"] = token;

            const response = await fetch("/api/chat", {
                method: "POST",
                headers,
                body: JSON.stringify({ message: text, sessionId: state.sessionId })
            });

            if (!response.ok) throw new Error(`HTTP ${response.status}`);
            const result = await response.json();
            appendMessageBubble("assistant", result.response || "");

            if (text.toLowerCase().includes("search") || text.toLowerCase().includes("knowledge")) {
                state.readiness.didKnowledge = true;
                updateReadiness();
            }
            if (text.toLowerCase().includes("create ")) {
                state.readiness.didWorkflow = true;
                updateReadiness();
            }

            refreshDashboard();
        } catch (error) {
            console.error(error);
            appendMessageBubble("assistant", "Unable to reach the assistant right now. Please try again.");
        } finally {
            el.sendButton.disabled = false;
        }
    }

    async function clearSession() {
        const token = await ensureCsrfToken();
        try {
            await fetch(`/api/chat/session/${encodeURIComponent(state.sessionId)}`, {
                method: "DELETE",
                headers: token ? { "X-CSRF-TOKEN": token } : {}
            });
        } catch (err) {
            console.error(err);
        }
        el.messages.textContent = "";
        appendMessageBubble("assistant", `Session cleared, ${state.user.userName}. Ready for a fresh start.`);
        showToast("Conversation session cleared");
    }

    function showFormError(id, msg) {
        const box = document.getElementById(id);
        box.textContent = msg;
        box.hidden = false;
    }

    async function handleIssueSubmit(event) {
        event.preventDefault();
        const errBox = document.getElementById("issueFormError");
        errBox.hidden = true;

        const title = document.getElementById("issueTitle").value.trim();
        const description = document.getElementById("issueDescription").value.trim();
        const priority = document.getElementById("issuePriority").value;

        if (title.length < 3) {
            showFormError("issueFormError", "Please enter an Issue Title of at least 3 characters.");
            return;
        }

        const btn = document.getElementById("submitIssueBtn");
        btn.disabled = true;
        btn.textContent = "Submitting...";
        try {
            const token = await ensureCsrfToken();
            const headers = { "Content-Type": "application/json" };
            if (token) headers["X-CSRF-TOKEN"] = token;

            const response = await fetch("/api/workflow/issue", {
                method: "POST",
                headers,
                body: JSON.stringify({ title, description, priority })
            });
            if (!response.ok) throw new Error(`HTTP ${response.status}`);
            const result = await response.json();

            appendWorkflowConfirmation("Issue Created", result.id, [
                `Title: ${result.title}`,
                `Priority: ${result.priority}  •  Status: ${result.status}`,
                `Created By: ${result.createdBy}`
            ]);

            clearFormFields("issueForm");
            state.readiness.didWorkflow = true;
            updateReadiness();
            applyView("chat");
            refreshDashboard();
            showToast("Issue created");
        } catch (error) {
            console.error(error);
            showFormError("issueFormError", "Unable to submit issue. Please verify your inputs and try again.");
        } finally {
            btn.disabled = false;
            btn.textContent = "Submit Issue";
        }
    }

    async function handlePocSubmit(event) {
        event.preventDefault();
        const errBox = document.getElementById("pocFormError");
        errBox.hidden = true;

        const title = document.getElementById("pocName").value.trim();
        const customer = document.getElementById("pocCustomer").value.trim();
        const businessJustification = document.getElementById("pocBusinessNeed").value.trim();

        if (title.length < 3) {
            showFormError("pocFormError", "Please enter a POC Title of at least 3 characters.");
            return;
        }

        const btn = document.getElementById("submitPoc");
        btn.disabled = true;
        btn.textContent = "Submitting...";
        try {
            const token = await ensureCsrfToken();
            const headers = { "Content-Type": "application/json" };
            if (token) headers["X-CSRF-TOKEN"] = token;

            const response = await fetch("/api/workflow/poc", {
                method: "POST",
                headers,
                body: JSON.stringify({ title, customer, businessJustification })
            });
            if (!response.ok) throw new Error(`HTTP ${response.status}`);
            const result = await response.json();

            appendWorkflowConfirmation("POC Request Submitted", result.id, [
                `Title: ${result.title}`,
                `Customer: ${result.customer || "—"}  •  Status: ${result.status}`,
                `Requested By: ${result.requestedBy}`
            ]);

            clearFormFields("pocForm");
            state.readiness.didWorkflow = true;
            updateReadiness();
            applyView("chat");
            refreshDashboard();
            showToast("POC request submitted");
        } catch (error) {
            console.error(error);
            showFormError("pocFormError", "Unable to submit POC request. Please try again.");
        } finally {
            btn.disabled = false;
            btn.textContent = "Submit POC";
        }
    }

    async function handleWeekendSubmit(event) {
        event.preventDefault();
        const errBox = document.getElementById("weekendFormError");
        errBox.hidden = true;

        const applicationName = document.getElementById("applicationName").value.trim();
        const changeRequest = document.getElementById("changeRequest").value.trim();
        const weekendDate = document.getElementById("weekendDate").value;
        const justification = document.getElementById("weekendReason").value.trim();

        if (applicationName.length < 2) {
            showFormError("weekendFormError", "Application Name must be at least 2 characters.");
            return;
        }

        const btn = document.getElementById("submitWeekend");
        btn.disabled = true;
        btn.textContent = "Submitting...";
        try {
            const token = await ensureCsrfToken();
            const headers = { "Content-Type": "application/json" };
            if (token) headers["X-CSRF-TOKEN"] = token;

            const response = await fetch("/api/workflow/weekend", {
                method: "POST",
                headers,
                body: JSON.stringify({ applicationName, changeRequest, weekendDate, justification })
            });
            if (!response.ok) throw new Error(`HTTP ${response.status}`);
            const result = await response.json();

            appendWorkflowConfirmation("Weekend Exclusion Submitted", result.id, [
                `Application: ${result.applicationName}`,
                `Change Request: ${result.changeRequest || "—"}  •  Weekend: ${result.weekendDate || "—"}`,
                `Status: ${result.status}  •  Requested By: ${result.requestedBy}`
            ]);

            clearFormFields("weekendForm");
            state.readiness.didWorkflow = true;
            updateReadiness();
            applyView("chat");
            refreshDashboard();
            showToast("Weekend exclusion submitted");
        } catch (error) {
            console.error(error);
            showFormError("weekendFormError", "Unable to submit Weekend Exclusion request. Please try again.");
        } finally {
            btn.disabled = false;
            btn.textContent = "Submit Exclusion";
        }
    }

    // --- Dashboard Loaders (Visibility-Aware) ---
    async function loadDashboardMetrics() {
        const res = await fetch("/api/dashboard/metrics");
        if (!res.ok) return;
        const m = await res.json();
        document.getElementById("issueCount").textContent = String(m.issueCount ?? 0);
        document.getElementById("pocCount").textContent = String(m.pocCount ?? 0);
        document.getElementById("weekendCount").textContent = String(m.weekendExclusionCount ?? 0);
    }

    async function loadWorkflowAnalytics() {
        const res = await fetch("/api/dashboard/workflow-analytics");
        if (!res.ok) return;
        const a = await res.json();
        document.getElementById("analyticsTotal").textContent = `${a.totalRequests ?? 0} total`;

        const container = document.getElementById("workflowAnalytics");
        container.textContent = "";

        const bars = [
            { label: "Issues", pct: a.issuePercentage ?? 0 },
            { label: "POCs", pct: a.pocPercentage ?? 0 },
            { label: "Weekend Exclusions", pct: a.weekendPercentage ?? 0 }
        ];

        bars.forEach(b => {
            const row = document.createElement("div");
            row.className = "bar-row";

            const head = document.createElement("div");
            head.className = "bar-row-head";
            const l = document.createElement("span");
            l.textContent = b.label;
            const v = document.createElement("strong");
            v.textContent = `${b.pct}%`;
            head.append(l, v);

            const track = document.createElement("div");
            track.className = "progress-track";
            const fill = document.createElement("div");
            fill.className = "progress-fill";
            fill.style.width = `${Math.min(100, Math.max(0, b.pct))}%`;
            track.appendChild(fill);

            row.append(head, track);
            container.appendChild(row);
        });
    }

    async function loadRecentRequests() {
        const res = await fetch("/api/dashboard/recent-requests");
        if (!res.ok) return;
        const list = await res.json();
        const container = document.getElementById("recentRequests");
        container.textContent = "";

        if (!list.length) {
            const empty = document.createElement("li");
            empty.className = "empty-state";
            empty.textContent = "No workflow requests yet. Submit an Issue, POC, or Exclusion to see it here.";
            container.appendChild(empty);
            return;
        }

        list.forEach(req => {
            const item = document.createElement("li");
            item.className = "recent-request";

            const top = document.createElement("div");
            top.className = "recent-request-top";

            const typePill = document.createElement("span");
            typePill.className = "type-pill";
            typePill.textContent = req.type || "Workflow";

            const idBtn = document.createElement("button");
            idBtn.type = "button";
            idBtn.className = "id-copy-btn";
            idBtn.textContent = `#${formatShortId(req.id)}`;
            idBtn.title = "Copy full ID";
            idBtn.addEventListener("click", () => {
                navigator.clipboard?.writeText(req.id || "");
                showToast(`Copied ID ${formatShortId(req.id)}`);
            });

            top.append(typePill, idBtn);

            const title = document.createElement("div");
            title.className = "recent-title";
            title.textContent = req.title || "(Untitled)";

            item.append(top, title);
            container.appendChild(item);
        });
    }

    async function loadPluginHealth() {
        const res = await fetch("/api/dashboard/plugin-health");
        if (!res.ok) return;
        const plugins = await res.json();
        const container = document.getElementById("pluginHealth");
        container.textContent = "";

        plugins.forEach(p => {
            const li = document.createElement("li");
            const name = document.createElement("span");
            name.textContent = p.pluginName || "";

            const badge = document.createElement("span");
            const healthy = (p.status || "").toLowerCase() === "healthy";
            badge.className = `status-badge ${healthy ? "status-success" : "status-warn"}`;
            badge.textContent = p.status || "Unknown";

            li.append(name, badge);
            container.appendChild(li);
        });
    }

    async function loadActivityFeed() {
        const res = await fetch("/api/dashboard/activity-feed");
        if (!res.ok) return;
        const items = await res.json();
        const container = document.getElementById("activityLog");
        container.textContent = "";

        if (!items.length) {
            const empty = document.createElement("li");
            empty.className = "empty-state";
            empty.textContent = "No activity recorded yet.";
            container.appendChild(empty);
            return;
        }

        items.forEach(item => {
            const li = document.createElement("li");
            const time = item.timestamp
                ? new Date(item.timestamp).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })
                : "";
            li.textContent = time ? `${time} — ${item.message}` : (item.message || "");
            container.appendChild(li);
        });
    }

    function refreshDashboard() {
        if (document.hidden) return;
        loadDashboardMetrics().catch(console.error);
        loadWorkflowAnalytics().catch(console.error);
        loadRecentRequests().catch(console.error);
        loadPluginHealth().catch(console.error);
        loadActivityFeed().catch(console.error);
    }

    function openMobileSidebar() {
        el.sidebar.classList.add("open");
        el.sidebarBackdrop.hidden = false;
    }

    function closeMobileSidebar() {
        el.sidebar.classList.remove("open");
        el.sidebarBackdrop.hidden = true;
    }

    // --- Event Bindings ---
    document.getElementById("btnChat").addEventListener("click", () => requestViewSwitch("chat"));
    document.getElementById("btnKnowledge").addEventListener("click", () => requestViewSwitch("knowledge"));
    document.getElementById("btnIssue").addEventListener("click", () => requestViewSwitch("issueForm"));
    document.getElementById("btnPoc").addEventListener("click", () => requestViewSwitch("pocForm"));
    document.getElementById("btnWeekend").addEventListener("click", () => requestViewSwitch("weekendForm"));
    document.getElementById("btnAzureVm").addEventListener("click", () => {
        applyView("chat");
        sendMessage("azure vm");
    });
    document.getElementById("btnAriba").addEventListener("click", () => {
        applyView("chat");
        sendMessage("ariba");
    });

    el.btnOpenSidebar.addEventListener("click", openMobileSidebar);
    el.btnCloseSidebar.addEventListener("click", closeMobileSidebar);
    el.sidebarBackdrop.addEventListener("click", closeMobileSidebar);

    el.btnToggleInsights.addEventListener("click", () => {
        state.insightsOpen = !state.insightsOpen;
        localStorage.setItem("ea_insights_closed", state.insightsOpen ? "0" : "1");
        applyRightPanelState();
    });

    el.btnClearChat.addEventListener("click", clearSession);

    el.btnDismissReadiness.addEventListener("click", () => {
        state.readiness.dismissed = true;
        localStorage.setItem("ea_readiness_dismissed", "1");
        updateReadiness();
    });

    el.btnKeepEditing.addEventListener("click", () => {
        el.unsavedGuard.hidden = true;
        state.pendingViewAction = null;
    });

    el.btnDiscardDraft.addEventListener("click", () => {
        if (state.dirtyFormId) clearFormFields(state.dirtyFormId);
        const action = state.pendingViewAction;
        el.unsavedGuard.hidden = true;
        state.pendingViewAction = null;
        if (action) action();
    });

    document.querySelectorAll(".close-panel-btn").forEach(btn => {
        btn.addEventListener("click", () => requestViewSwitch("chat"));
    });

    document.querySelectorAll(".pin-btn").forEach(btn => {
        btn.addEventListener("click", () => togglePin(btn.dataset.pin));
    });

    document.querySelectorAll(".tab-btn").forEach(btn => {
        btn.addEventListener("click", () => setRightTab(btn.dataset.tab));
    });

    document.querySelectorAll("[data-prompt]").forEach(btn => {
        btn.addEventListener("click", () => sendMessage(btn.dataset.prompt));
    });

    document.querySelectorAll("[data-knowledge-topic]").forEach(btn => {
        btn.addEventListener("click", () => {
            const topic = btn.dataset.knowledgeTopic;
            el.knowledgeQueryInput.value = topic;
            state.readiness.didKnowledge = true;
            updateReadiness();
            sendMessage(`search ${topic}`);
        });
    });

    el.btnRunKnowledge.addEventListener("click", () => {
        const q = el.knowledgeQueryInput.value.trim() || "knowledge";
        state.readiness.didKnowledge = true;
        updateReadiness();
        sendMessage(`search ${q}`);
    });

    el.knowledgeQueryInput.addEventListener("keydown", e => {
        if (e.key === "Enter") {
            e.preventDefault();
            el.btnRunKnowledge.click();
        }
    });

    document.querySelectorAll(".prefill-chat-btn").forEach(btn => {
        btn.addEventListener("click", () => {
            if (!state.lastUserMessage) {
                showToast("Send a chat message first to pre-fill from context");
                return;
            }
            const target = document.getElementById(btn.dataset.target);
            if (target) {
                target.value = state.lastUserMessage.slice(0, 150);
                updateFormProgress();
                showToast("Pre-filled from last chat message");
            }
        });
    });

    ["issueTitle", "pocName", "applicationName", "weekendDate"].forEach(id => {
        document.getElementById(id)?.addEventListener("input", updateFormProgress);
    });

    el.issueForm.addEventListener("submit", handleIssueSubmit);
    el.pocForm.addEventListener("submit", handlePocSubmit);
    el.weekendForm.addEventListener("submit", handleWeekendSubmit);

    el.sendButton.addEventListener("click", () => sendMessage());
    el.messageInput.addEventListener("keydown", e => {
        if (e.key === "Enter") {
            e.preventDefault();
            sendMessage();
        }
    });

    document.addEventListener("visibilitychange", () => {
        if (!document.hidden) refreshDashboard();
    });

    window.addEventListener("resize", () => {
        if (window.innerWidth <= 960 && state.insightsOpen) {
            state.insightsOpen = false;
            applyRightPanelState();
        }
    });

    // --- Boot ---
    renderPinnedNav();
    setRightTab(state.activeTab);
    applyRightPanelState();
    updateReadiness();
    ensureCsrfToken();
    loadUserContext();
    refreshDashboard();
    setInterval(refreshDashboard, 20000);
})();
