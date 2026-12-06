const sendButton = document.getElementById("sendButton");
const input = document.getElementById("messageInput");
const messages = document.getElementById("messages");

const btnChat = document.getElementById("btnChat");
const btnClearChat = document.getElementById("btnClearChat");
const submitIssueBtn = document.getElementById("submitIssueBtn");
const submitPocBtn = document.getElementById("submitPoc");
const submitWeekendBtn = document.getElementById("submitWeekend");

const btnKnowledge = document.getElementById("btnKnowledge");
const btnIssue = document.getElementById("btnIssue");
const btnPoc = document.getElementById("btnPoc");
const btnWeekend = document.getElementById("btnWeekend");
const btnAzureVm = document.getElementById("btnAzureVm");
const btnAriba = document.getElementById("btnAriba");

const sessionId = (window.crypto && crypto.randomUUID)
    ? crypto.randomUUID()
    : `sess-${Date.now()}`;

let csrfToken = null;

async function ensureCsrfToken() {
    if (csrfToken) return csrfToken;
    try {
        const res = await fetch("/api/antiforgery/token");
        if (res.ok) {
            const data = await res.json();
            csrfToken = data.token;
        }
    } catch (err) {
        console.error("Failed to fetch CSRF token", err);
    }
    return csrfToken;
}

function appendMessageBubble(className, text) {
    const div = document.createElement("div");
    div.className = className;
    div.textContent = text;
    messages.appendChild(div);
    messages.scrollTop = messages.scrollHeight;
}

function appendStructuredBubble(title, lines) {
    const div = document.createElement("div");
    div.className = "assistant-msg";
    const strong = document.createElement("strong");
    strong.textContent = title;
    div.appendChild(strong);
    for (const line of lines) {
        div.appendChild(document.createElement("br"));
        div.appendChild(document.createTextNode(line));
    }
    messages.appendChild(div);
    messages.scrollTop = messages.scrollHeight;
}

sendButton?.addEventListener("click", sendMessage);

btnKnowledge?.addEventListener("click", () => {
    input.value = input.value.trim() || "search knowledge";
    sendMessage();
});

btnAzureVm?.addEventListener("click", () => {
    input.value = "azure vm";
    sendMessage();
});

btnAriba?.addEventListener("click", () => {
    input.value = "ariba";
    sendMessage();
});

btnClearChat?.addEventListener("click", async () => {
    const token = await ensureCsrfToken();
    try {
        await fetch(`/api/chat/session/${encodeURIComponent(sessionId)}`, {
            method: "DELETE",
            headers: token ? { "X-CSRF-TOKEN": token } : {}
        });
    } catch (err) {
        console.error(err);
    }
    messages.textContent = "";
    appendMessageBubble("assistant-msg", "Session cleared. How can I help you next?");
});

input?.addEventListener("keydown", function (event) {
    if (event.key === "Enter") {
        event.preventDefault();
        sendMessage();
    }
});

async function sendMessage() {
    const text = input.value.trim();
    if (!text) return;

    appendMessageBubble("user-msg", text);
    input.value = "";

    try {
        const token = await ensureCsrfToken();
        const headers = { "Content-Type": "application/json" };
        if (token) headers["X-CSRF-TOKEN"] = token;

        const response = await fetch("/api/chat", {
            method: "POST",
            headers,
            body: JSON.stringify({ message: text, sessionId })
        });

        if (!response.ok) {
            throw new Error(`HTTP ${response.status}`);
        }

        const result = await response.json();
        appendMessageBubble("assistant-msg", result.response ?? "");
        refreshDashboard();
    } catch (error) {
        appendMessageBubble("assistant-msg", "Unable to reach assistant. Please try again.");
        console.error(error);
    }
}

function hideWorkflowForms() {
    document.getElementById("workflowContainer")?.classList.add("d-none");
    document.getElementById("issueForm")?.classList.add("d-none");
    document.getElementById("pocForm")?.classList.add("d-none");
    document.getElementById("weekendForm")?.classList.add("d-none");
}

function resetToChatMode() {
    hideWorkflowForms();
    input.value = "";
    input.focus();
}

function showWorkflow(formId) {
    hideWorkflowForms();
    document.getElementById("workflowContainer")?.classList.remove("d-none");
    document.getElementById(formId)?.classList.remove("d-none");
}

async function submitIssue() {
    const title = document.getElementById("issueTitle").value.trim();
    const description = document.getElementById("issueDescription").value.trim();
    const priority = document.getElementById("issuePriority").value;

    if (!title || title.length < 3) {
        appendMessageBubble("assistant-msg", "Please enter an Issue title (at least 3 characters).");
        return;
    }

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
        appendStructuredBubble("Issue Created", [
            `Id: ${result.id}`,
            `Title: ${result.title}`,
            `Priority: ${result.priority}`,
            `Status: ${result.status}`,
            `Created By: ${result.createdBy}`
        ]);

        document.getElementById("issueTitle").value = "";
        document.getElementById("issueDescription").value = "";
        hideWorkflowForms();
        refreshDashboard();
    } catch (error) {
        console.error(error);
        appendMessageBubble("assistant-msg", "Unable to submit issue. Please check your inputs and try again.");
    }
}

async function submitPoc() {
    const title = document.getElementById("pocName").value.trim();
    const businessJustification = document.getElementById("pocBusinessNeed").value.trim();
    const customer = document.getElementById("pocCustomer").value.trim();

    if (!title || title.length < 3) {
        appendMessageBubble("assistant-msg", "Please enter a POC title (at least 3 characters).");
        return;
    }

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
        appendStructuredBubble("POC Request Created", [
            `Request Id: ${result.id}`,
            `Title: ${result.title}`,
            `Status: ${result.status}`,
            `Customer: ${result.customer}`,
            `Requested By: ${result.requestedBy}`
        ]);

        document.getElementById("pocName").value = "";
        document.getElementById("pocCustomer").value = "";
        document.getElementById("pocBusinessNeed").value = "";
        hideWorkflowForms();
        refreshDashboard();
    } catch (error) {
        console.error(error);
        appendMessageBubble("assistant-msg", "Unable to submit POC request. Please check your inputs and try again.");
    }
}

async function submitWeekendExclusion() {
    const applicationName = document.getElementById("applicationName").value.trim();
    const changeRequest = document.getElementById("changeRequest").value.trim();
    const weekendDate = document.getElementById("weekendDate").value;
    const justification = document.getElementById("weekendReason").value.trim();

    if (!applicationName || applicationName.length < 2) {
        appendMessageBubble("assistant-msg", "Application Name is required (at least 2 characters).");
        return;
    }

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
        appendStructuredBubble("Weekend Exclusion Submitted", [
            `Request Id: ${result.id}`,
            `Application: ${result.applicationName}`,
            `Change Request: ${result.changeRequest}`,
            `Weekend Date: ${result.weekendDate}`,
            `Status: ${result.status}`,
            `Requested By: ${result.requestedBy}`
        ]);

        document.getElementById("applicationName").value = "";
        document.getElementById("changeRequest").value = "";
        document.getElementById("weekendDate").value = "";
        document.getElementById("weekendReason").value = "";
        hideWorkflowForms();
        refreshDashboard();
    } catch (error) {
        console.error(error);
        appendMessageBubble("assistant-msg", "Unable to submit Weekend Exclusion request. Please try again.");
    }
}

async function loadDashboardMetrics() {
    const response = await fetch("/api/dashboard/metrics");
    if (!response.ok) return;
    const metrics = await response.json();
    document.getElementById("issueCount").textContent = String(metrics.issueCount ?? 0);
    document.getElementById("pocCount").textContent = String(metrics.pocCount ?? 0);
    document.getElementById("weekendCount").textContent = String(metrics.weekendExclusionCount ?? 0);
}

async function loadRecentRequests() {
    try {
        const response = await fetch("/api/dashboard/recent-requests");
        if (!response.ok) return;
        const requests = await response.json();
        const container = document.getElementById("recentRequests");
        if (!container) return;
        container.textContent = "";

        requests.forEach(request => {
            const item = document.createElement("li");
            item.className = "recent-request";

            const typeDiv = document.createElement("div");
            typeDiv.className = "request-type";
            typeDiv.textContent = request.type ?? "";

            const titleDiv = document.createElement("div");
            titleDiv.textContent = request.title ?? "";

            const idSmall = document.createElement("small");
            idSmall.textContent = request.id ?? "";

            item.append(typeDiv, titleDiv, idSmall);
            container.appendChild(item);
        });
    } catch (error) {
        console.error("Failed to load recent requests", error);
    }
}

async function loadActivityFeed() {
    try {
        const response = await fetch("/api/dashboard/activity-feed");
        if (!response.ok) return;
        const activities = await response.json();
        const activityLog = document.getElementById("activityLog");
        if (!activityLog) return;
        activityLog.textContent = "";

        activities.forEach(activity => {
            const li = document.createElement("li");
            li.textContent = activity.message ?? "";
            activityLog.appendChild(li);
        });
    } catch (error) {
        console.error("Failed to load activity feed", error);
    }
}

async function loadPluginHealth() {
    try {
        const response = await fetch("/api/dashboard/plugin-health");
        if (!response.ok) return;
        const plugins = await response.json();
        const container = document.getElementById("pluginHealth");
        if (!container) return;
        container.textContent = "";

        plugins.forEach(plugin => {
            const item = document.createElement("li");
            item.appendChild(document.createTextNode(`${plugin.pluginName ?? ""} `));

            const badge = document.createElement("span");
            badge.className = "status-badge status-success";
            badge.textContent = plugin.status ?? "";
            item.appendChild(badge);

            container.appendChild(item);
        });
    } catch (error) {
        console.error("Failed to load plugin health", error);
    }
}

async function loadWorkflowAnalytics() {
    try {
        const response = await fetch("/api/dashboard/workflow-analytics");
        if (!response.ok) return;
        const analytics = await response.json();
        const container = document.getElementById("workflowAnalytics");
        if (!container) return;
        container.textContent = "";

        const rows = [
            `Total Requests: ${analytics.totalRequests ?? 0}`,
            `Most Used Workflow: ${analytics.mostUsedWorkflow ?? "None"}`,
            `Issue Share: ${analytics.issuePercentage ?? 0}%`,
            `POC Share: ${analytics.pocPercentage ?? 0}%`,
            `Weekend Share: ${analytics.weekendPercentage ?? 0}%`
        ];
        rows.forEach(text => {
            const div = document.createElement("div");
            div.textContent = text;
            container.appendChild(div);
        });
    } catch (error) {
        console.error("Failed to load workflow analytics", error);
    }
}

btnChat?.addEventListener("click", resetToChatMode);
btnIssue?.addEventListener("click", () => showWorkflow("issueForm"));
btnPoc?.addEventListener("click", () => showWorkflow("pocForm"));
btnWeekend?.addEventListener("click", () => showWorkflow("weekendForm"));
submitIssueBtn?.addEventListener("click", submitIssue);
submitPocBtn?.addEventListener("click", submitPoc);
submitWeekendBtn?.addEventListener("click", submitWeekendExclusion);

function refreshDashboard() {
    loadDashboardMetrics();
    loadRecentRequests();
    loadActivityFeed();
    loadPluginHealth();
    loadWorkflowAnalytics();
}

ensureCsrfToken();
refreshDashboard();
setInterval(refreshDashboard, 15000);
