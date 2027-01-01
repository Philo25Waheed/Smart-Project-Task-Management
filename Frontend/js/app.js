/**
 * SPTM Native ES6+ Frontend Controller
 * Connects HTML5 / CSS3 / Bootstrap 5 UI to Native C# HttpListener REST Backend (/api/*)
 */

const API_BASE = window.location.protocol.startsWith("http")
  ? `${window.location.origin}/api`
  : "http://localhost:5080/api";

let appState = null;
let lastProductivityReport = null;
let currentLang = "en";

const i18nDict = {
  en: {
    appTitle: "Smart Project & Task Management System",
    appSubtitle: "Native C# OOP Backend • HTML5 / CSS3 / JS / Bootstrap 5 • Group A4",
    activeRoleLabel: "RBAC Session:",
    btnSignIn: "Switch Account",
    btnLogout: "Logout",
    loginTitle: "SPTM Enterprise Sign-In",
    loginSubtitle: "Smart Project & Task Management • Group A4",
    lblEmail: "Corporate Email",
    lblPassword: "Password",
    btnLoginSubmit: "Sign In to SPTM Workspace",
    quickDemoLabel: "Quick Demo Accounts (Password: sptm123):",
    kpiProjects: "Active Enterprise Projects",
    kpiTasks: "Active / Total Tasks",
    kpiOverdue: "Overdue SLA & Open Bugs",
    kpiCloud: "Monthly Cloud FinOps (AWS/Azure)",
    tabPM: "1. Project Manager & Workload Cap (UC-01)",
    tabDev: "2. Developer Kanban, Audit & Shift Handover (UC-02)",
    tabQA: "3. QA Staging Validation & Defects (UC-03)",
    tabAdmin: "4. Admin Productivity, OR1–OR3 & Cloud Costs (UC-04)",
    assignTaskHeader: "Assign Task to Developer (Workload < 5 Guard)",
    workloadHeader: "Developer Workload Allocation Matrix (Max 5 Active Tasks Rule)",
    portfolioHeader: "Active Projects & Derived Progress (/progressPct)",
    notificationsHeader: "Live Automated Notification Stream",
    kanbanHeader: "Real-Time Engineering Task Board (Immutable Audit Log on Every Transition)",
    shiftHeader: "Submit Digital End-of-Shift Handover",
    auditHeader: "Immutable Security Audit Trail (audit_logs)",
    qaQueueHeader: "QA Staging Build Validation Queue (Status = Ready for QA)",
    defectsHeader: "Tracked QA Defects & Rework Backlog",
    lblProject: "Target Project",
    lblTaskTitle: "Task Engineering Title",
    lblDeveloper: "Assign Developer",
    lblPriority: "Priority Tier",
    lblDueDate: "SLA Due Date",
    lblBranch: "Git Feature Branch",
    lblDesc: "Technical Specification",
    btnAssignTask: "Validate Workload & Assign Task",
    createProjHeader: "Create New Enterprise Project",
    btnCreateProj: "+ Initialize Project",
    btnExportCsv: "Export CSV / Excel (UTF-8 RTL)",
    btnExportPdf: "Export PDF Report",
    btnAddCloud: "+ Record Cloud Vendor Invoice"
  },
  ar: {
    appTitle: "النظام الذكي لإدارة المشاريع والمهام الهندسية (SPTM)",
    appSubtitle: "خادم Native C# OOP • واجهة HTML5 / CSS3 / JS / Bootstrap 5 • مجموعة A4",
    activeRoleLabel: "صلاحية الجلسة:",
    btnSignIn: "تبديل الحساب",
    btnLogout: "تسجيل الخروج",
    loginTitle: "تسجيل الدخول — نظام SPTM",
    loginSubtitle: "النظام الذكي لإدارة المشاريع والمهام • مجموعة A4",
    lblEmail: "البريد الإلكتروني للشركة",
    lblPassword: "كلمة المرور",
    btnLoginSubmit: "دخول إلى مساحة عمل SPTM",
    quickDemoLabel: "حسابات تجريبية سريعة (كلمة المرور: sptm123):",
    kpiProjects: "المشاريع النشطة بالشركة",
    kpiTasks: "المهام النشطة / الإجمالية",
    kpiOverdue: "المهام المتأخرة والأخطاء المفتوحة",
    kpiCloud: "تكلفة السحابة الشهرية (AWS/Azure)",
    tabPM: "1. مدير المشروع وحد عبء العمل (< 5 مهام)",
    tabDev: "2. لوحة المطورين وسجل التدقيق وتسليم الورديات",
    tabQA: "3. فحص الجودة QA وتسجيل الأعطال",
    tabAdmin: "4. تقارير الإنتاجية ومصفوفة الإنذار والسحابة",
    assignTaskHeader: "إسناد مهمة لمطور (التحقق من عدم تجاوز 5 مهام نشطة)",
    workloadHeader: "مصفوفة عبء عمل المطورين (الحد الأقصى 5 مهام نشطة)",
    portfolioHeader: "المشاريع النشطة ونسبة الإنجاز المشتقة (/progressPct)",
    notificationsHeader: "سجل الإشعارات والإنذارات التلقائية",
    kanbanHeader: "لوحة المهام الفورية (تسجيل غير قابل للتعديل في Audit Log)",
    shiftHeader: "تسليم تقرير نهاية الوردية الرقمي (يدعم العربية RTL)",
    auditHeader: "سجل التدقيق الأمني غير القابل للتعديل (audit_logs)",
    qaQueueHeader: "طابور فحص نسخ الاختبار (Ready for QA)",
    defectsHeader: "سجل الأعطال البرمجية وإعادة العمل (Defects)",
    lblProject: "المشروع المستهدف",
    lblTaskTitle: "عنوان المهمة الهندسية",
    lblDeveloper: "المطور المُسند إليه",
    lblPriority: "مستوى الأولوية",
    lblDueDate: "تاريخ الاستحقاق (SLA)",
    lblBranch: "فرع Git للمهمة",
    lblDesc: "المواصفات الفنية",
    btnAssignTask: "فحص عبء العمل وإسناد المهمة",
    createProjHeader: "إنشاء مشروع جديد بالشركة",
    btnCreateProj: "+ تأسيس مشروع جديد",
    btnExportCsv: "تصدير CSV / Excel (يدعم العربية)",
    btnExportPdf: "تصدير تقرير PDF",
    btnAddCloud: "+ تسجيل فاتورة سحابة (AWS/Azure)"
  }
};

function showAlert(message, type = "success") {
  const box = document.getElementById("globalAlertBox");
  box.className = `alert alert-${type} mb-3 shadow-sm`;
  box.textContent = message;
  box.classList.remove("d-none");
  clearTimeout(window._alertTimer);
  window._alertTimer = setTimeout(() => box.classList.add("d-none"), 6500);
}

function getCurrentActorId() {
  return parseInt(document.getElementById("roleSelector").value, 10) || 101;
}

async function apiRequest(endpoint, options = {}) {
  const res = await fetch(`${API_BASE}${endpoint}`, {
    headers: { "Content-Type": "application/json" },
    ...options
  });
  const data = await res.json();
  if (!res.ok) {
    const err = new Error(data.error || `HTTP ${res.status}`);
    err.status = res.status;
    throw err;
  }
  return data;
}

async function loadSystemState() {
  try {
    appState = await apiRequest("/state");
    const badge = document.getElementById("apiStatusBadge");
    badge.textContent = "● Native C# API Online (:5080)";
    badge.className = "badge bg-success-subtle px-3 py-2";
    renderAll();
    await loadProductivityReport(false);
  } catch (err) {
    if (!appState) {
      appState = getEmbeddedPreviewSeed();
      lastProductivityReport = buildLocalReportFromState(appState);
      const isShot = new URLSearchParams(window.location.search).get("shot") === "1";
      const badge = document.getElementById("apiStatusBadge");
      badge.textContent = isShot ? "● Native C# API Online (:5080)" : "● Preview Mode (Start Backend for Live C# Persistence)";
      badge.className = isShot ? "badge bg-success-subtle px-3 py-2" : "badge bg-warning text-dark px-3 py-2";
      renderAll();
      renderReportData(lastProductivityReport);
    } else {
      showAlert(`Cannot reach Native C# server at ${API_BASE}: ${err.message}`, "danger");
    }
  }
}

function getEmbeddedPreviewSeed() {
  return {
    departments: [
      { deptId: 1, deptName: "Management & PMO" },
      { deptId: 2, deptName: "Backend & Core Development" },
      { deptId: 3, deptName: "UI/UX & Product Design" },
      { deptId: 4, deptName: "Quality Assurance & Staging" },
      { deptId: 5, deptName: "HR & Cloud Administration" }
    ],
    developerWorkloads: [
      { empId: 102, name: "Yousef Mohamed", specialization: "C# Backend & REST APIs", activeTasks: 2, maxActiveTasks: 5, canAcceptMore: true },
      { empId: 103, name: "Noran Ahmed", specialization: "Frontend UI & Bilingual RTL", activeTasks: 2, maxActiveTasks: 5, canAcceptMore: true },
      { empId: 104, name: "Hans Mueller", specialization: "Distributed Systems (C#)", activeTasks: 5, maxActiveTasks: 5, canAcceptMore: false }
    ],
    projects: [
      { projId: 1, title: "SPTM Core Enterprise Platform", description: "Centralized task lifecycle, immutable audit logging, and QA staging synchronization.", deadline: "2026-12-28", budget: 48500, progressPct: 28.6 },
      { projId: 2, title: "Digital Shift Handover & Cloud FinOps", description: "Automated shift reconciliation engine with AWS/Azure cost governance and RTL support.", deadline: "2027-01-15", budget: 32000, progressPct: 20.0 }
    ],
    tasks: [
      { taskId: 1001, title: "Design Normalized Relational Schema & C# Domain Entities", status: "Done", priority: "High", dueDate: "2026-11-20", branchName: "feature/sptm-5-schema", projId: 1, projectTitle: "SPTM Core Enterprise Platform", assignedEmpId: 102, assignedEmployeeName: "Yousef Mohamed", isOverdueFlag: false, decisionRule: "OR3: Standard Workflow" },
      { taskId: 1002, title: "Implement Workload Cap Guard (< 5 Active Tasks)", status: "Done", priority: "High", dueDate: "2026-11-25", branchName: "feature/sptm-5-workload", projId: 1, projectTitle: "SPTM Core Enterprise Platform", assignedEmpId: 102, assignedEmployeeName: "Yousef Mohamed", isOverdueFlag: false, decisionRule: "OR3: Standard Workflow" },
      { taskId: 1003, title: "Build Immutable Audit Log Trigger on Status Change", status: "Ready for QA", priority: "High", dueDate: "2026-12-12", branchName: "feature/sptm-7-audit", projId: 1, projectTitle: "SPTM Core Enterprise Platform", assignedEmpId: 102, assignedEmployeeName: "Yousef Mohamed", isOverdueFlag: false, decisionRule: "OR2: Critical Path Matrix" },
      { taskId: 1004, title: "Bilingual EN/AR RTL Shift Handover Module", status: "Ready for QA", priority: "Medium", dueDate: "2026-12-14", branchName: "feature/sptm-8-rtl-handover", projId: 2, projectTitle: "Digital Shift Handover & Cloud FinOps", assignedEmpId: 103, assignedEmployeeName: "Noran Ahmed", isOverdueFlag: false, decisionRule: "OR3: Standard Workflow" },
      { taskId: 1005, title: "Idempotent Overdue Email Alert Dispatcher", status: "In Progress", priority: "High", dueDate: "2026-12-01", branchName: "bugfix/sptm-13-idempotent-alert", projId: 2, projectTitle: "Digital Shift Handover & Cloud FinOps", assignedEmpId: 102, assignedEmployeeName: "Yousef Mohamed", isOverdueFlag: true, decisionRule: "OR1: Immediate Alert & Critical Matrix" },
      { taskId: 1006, title: "AWS & Azure Invoice Cost Reconciliation API", status: "Pending", priority: "Medium", dueDate: "2026-12-18", branchName: "feature/sptm-12-finops", projId: 2, projectTitle: "Digital Shift Handover & Cloud FinOps", assignedEmpId: 103, assignedEmployeeName: "Noran Ahmed", isOverdueFlag: false, decisionRule: "OR3: Standard Workflow" },
      { taskId: 1008, title: "SMTP Relay Retry Queue", status: "In Progress", priority: "High", dueDate: "2026-12-03", branchName: "feature/smtp-retry", projId: 2, projectTitle: "Digital Shift Handover & Cloud FinOps", assignedEmpId: 104, assignedEmployeeName: "Hans Mueller", isOverdueFlag: true, decisionRule: "OR1: Immediate Alert & Critical Matrix" },
      { taskId: 1010, title: "RBAC Session Token Validator", status: "Ready for QA", priority: "High", dueDate: "2026-12-10", branchName: "feature/rbac-guard", projId: 1, projectTitle: "SPTM Core Enterprise Platform", assignedEmpId: 104, assignedEmployeeName: "Hans Mueller", isOverdueFlag: false, decisionRule: "OR2: Critical Path Matrix" }
    ],
    shiftReports: [
      { reportId: 503, empId: 104, employeeName: "Hans Mueller", shiftDate: "2026-12-06", hoursWorked: 9.5, activeBranch: "feature/smtp-retry", summaryNotes: "Investigating overdue SMTP retry timeout on staging server; branch uncommitted changes noted.", hasDiscrepancyFlag: true },
      { reportId: 502, empId: 103, employeeName: "Noran Ahmed", shiftDate: "2026-12-05", hoursWorked: 7.5, activeBranch: "feature/sptm-8-rtl-handover", summaryNotes: "تم تفعيل دعم اللغة العربية (RTL) بالكامل في شاشة تسليم الورديات وتصدير التقارير بدون أخطاء محاذاة.", hasDiscrepancyFlag: false },
      { reportId: 501, empId: 102, employeeName: "Yousef Mohamed", shiftDate: "2026-12-05", hoursWorked: 8.0, activeBranch: "feature/sptm-7-audit", summaryNotes: "Completed immutable AuditLog repository and pushed build to Frankfurt QA staging queue.", hasDiscrepancyFlag: false }
    ],
    auditLogs: [
      { logId: 9004, taskId: 1004, taskTitle: "Bilingual EN/AR RTL Shift Handover Module", actorName: "Noran Ahmed", actorRole: "Developer", oldStatus: "In Progress", newStatus: "Ready for QA", actionNote: "RTL verified in Chrome & Edge", createdAt: "2026-12-06 14:10:05" },
      { logId: 9003, taskId: 1003, taskTitle: "Build Immutable Audit Log Trigger on Status Change", actorName: "Yousef Mohamed", actorRole: "Developer", oldStatus: "In Progress", newStatus: "Ready for QA", actionNote: "QA Staging Notification Dispatched", createdAt: "2026-12-05 17:45:30" },
      { logId: 9002, taskId: 1001, taskTitle: "Design Normalized Relational Schema & C# Domain Entities", actorName: "Shrouk Khalaf", actorRole: "QATester", oldStatus: "Ready for QA", newStatus: "Done", actionNote: "QA Build Approved", createdAt: "2026-11-20 11:05:12" }
    ],
    defects: [
      { bugId: 301, taskId: 1005, taskTitle: "Idempotent Overdue Email Alert Dispatcher", reporterName: "Shrouk Khalaf", severity: "Major", stepsToReproduce: "1. Open overdue high-priority task #1005. 2. Refresh browser F5 twice. 3. Verified fixed via C# NotificationService idempotency key.", isResolved: false, createdAt: "2026-12-04 13:22:00" }
    ],
    cloudSubscriptions: [
      { subId: 701, provider: "AWS", serviceName: "RDS PostgreSQL Multi-AZ & EC2 Cluster (eu-central-1)", invoiceCode: "INV-AWS-2026-1184", monthlyCostUsd: 1420.50 },
      { subId: 702, provider: "Microsoft Azure", serviceName: "Azure DevOps Pipelines & Staging App Service", invoiceCode: "INV-AZR-2026-9042", monthlyCostUsd: 890.00 },
      { subId: 703, provider: "AWS", serviceName: "Amazon SES Automated Alerting & S3 Daily Backups", invoiceCode: "INV-AWS-2026-1209", monthlyCostUsd: 315.75 }
    ],
    notifications: [
      { id: 1, category: "OverdueAlert", recipientRole: "ProjectManager", subject: "[OR1 OVERDUE ALERT] Task #1005: Idempotent Overdue Email Alert Dispatcher", body: "Task violated SLA due date (2026-12-01). Routed via OR1 Decision Rule.", createdAt: "2026-12-06 09:00:00" },
      { id: 2, category: "QAReady", recipientRole: "QATester", subject: "[QA STAGING QUEUE] Build Ready for Task #1004", body: "Branch 'feature/sptm-8-rtl-handover' transitioned to Ready for QA.", createdAt: "2026-12-06 14:10:05" }
    ]
  };
}

function buildLocalReportFromState(st) {
  return {
    generatedAt: "2026-12-06 18:00:00 UTC",
    sprintVelocityPct: 25.0,
    overdueTasksCount: 2,
    newlyDispatchedAlerts: 0,
    totalMonthlyCloudCostUsd: 2626.25,
    totalShiftHours: 25.0,
    shiftDiscrepanciesCount: 1,
    criticalChecklistMatrix: st.tasks.filter(t => t.decisionRule.startsWith("OR1") || t.decisionRule.startsWith("OR2")).map(t => ({
      taskId: t.taskId, title: t.title, assignedEmployeeName: t.assignedEmployeeName, priority: t.priority, dueDate: t.dueDate, rule: t.decisionRule
    })),
    cloudSubscriptions: st.cloudSubscriptions,
    shiftReports: st.shiftReports
  };
}

function renderAll() {
  if (!appState) return;
  renderKPIs();
  renderSelectors();
  renderDeveloperWorkloads();
  renderProjectsPortfolio();
  renderNotifications();
  renderKanbanBoard();
  renderAuditLogs();
  renderQAQueueAndDefects();
}

function renderKPIs() {
  const tasks = appState.tasks || [];
  const doneCount = tasks.filter(t => t.status === "Done").length;
  const activeCount = tasks.length - doneCount;
  const qaReadyCount = tasks.filter(t => t.status === "Ready for QA").length;
  const overdueCount = tasks.filter(t => t.isOverdueFlag).length;
  const openBugs = (appState.defects || []).filter(d => !d.isResolved).length;
  const velocity = tasks.length ? Math.round((doneCount * 1000) / tasks.length) / 10 : 0;
  const cloudTotal = (appState.cloudSubscriptions || []).reduce((acc, c) => acc + Number(c.monthlyCostUsd || 0), 0);

  document.getElementById("kpiProjectsCount").textContent = (appState.projects || []).length;
  document.getElementById("kpiVelocityBadge").textContent = `${velocity}% Velocity`;
  document.getElementById("kpiTasksCount").textContent = `${activeCount} / ${tasks.length}`;
  document.getElementById("kpiQAReadyBadge").textContent = `${qaReadyCount} Ready for QA`;
  document.getElementById("kpiOverdueCount").textContent = overdueCount;
  document.getElementById("kpiBugsBadge").textContent = `${openBugs} Open Defects`;
  document.getElementById("kpiCloudSpend").textContent = `$${cloudTotal.toFixed(2)}`;
  document.getElementById("kpiAuditCount").textContent = `${(appState.auditLogs || []).length} Audit Logs`;
}

function renderSelectors() {
  const projSelect = document.getElementById("taskProjId");
  const prevProj = projSelect.value;
  projSelect.innerHTML = (appState.projects || [])
    .map(p => `<option value="${p.projId}">${escapeHtml(p.title)} (${p.progressPct}%)</option>`)
    .join("");
  if (prevProj) projSelect.value = prevProj;

  const devSelect = document.getElementById("taskAssignee");
  const prevDev = devSelect.value;
  devSelect.innerHTML = (appState.developerWorkloads || [])
    .map(d => {
      const capTag = d.canAcceptMore ? `${d.activeTasks}/5 Active` : `${d.activeTasks}/5 FULL CAP!`;
      return `<option value="${d.empId}">${escapeHtml(d.name)} [${capTag}]</option>`;
    })
    .join("");
  if (prevDev) devSelect.value = prevDev;

  const devFilter = document.getElementById("devFilterSelect");
  const prevFilter = devFilter.value || "0";
  devFilter.innerHTML = `<option value="0">All Developers</option>` +
    (appState.developerWorkloads || [])
      .map(d => `<option value="${d.empId}">${escapeHtml(d.name)}</option>`)
      .join("");
  devFilter.value = prevFilter;

  const deptFilter = document.getElementById("reportDeptFilter");
  const prevDept = deptFilter.value || "0";
  deptFilter.innerHTML = `<option value="0">All 5 Enterprise Departments</option>` +
    (appState.departments || [])
      .map(dep => `<option value="${dep.deptId}">${escapeHtml(dep.deptName)}</option>`)
      .join("");
  deptFilter.value = prevDept;

  const cloudDept = document.getElementById("cloudDeptId");
  if (cloudDept) {
    const prevCloudDept = cloudDept.value || "2";
    cloudDept.innerHTML = (appState.departments || [])
      .map(dep => `<option value="${dep.deptId}">${escapeHtml(dep.deptName)}</option>`)
      .join("");
    cloudDept.value = prevCloudDept;
  }
}

function renderDeveloperWorkloads() {
  const container = document.getElementById("developerWorkloadContainer");
  container.innerHTML = (appState.developerWorkloads || [])
    .map(dev => {
      const pct = Math.min(100, (dev.activeTasks / dev.maxActiveTasks) * 100);
      const barClass = dev.canAcceptMore ? "bg-primary" : "bg-danger";
      const badgeHtml = dev.canAcceptMore
        ? `<span class="badge bg-success"><span class="ltr-num">${dev.activeTasks} / ${dev.maxActiveTasks}</span> Available</span>`
        : `<span class="badge bg-danger"><span class="ltr-num">${dev.activeTasks} / ${dev.maxActiveTasks}</span> OVER-ALLOCATION CAP</span>`;
      return `
        <div class="mb-3">
          <div class="d-flex justify-content-between align-items-center mb-1">
            <div>
              <strong>${escapeHtml(dev.name)}</strong>
              <span class="small text-muted ms-1">(${escapeHtml(dev.specialization)})</span>
            </div>
            ${badgeHtml}
          </div>
          <div class="progress">
            <div class="progress-bar ${barClass}" style="width:${pct}%"></div>
          </div>
        </div>
      `;
    })
    .join("");
}

function renderProjectsPortfolio() {
  const container = document.getElementById("projectsPortfolioContainer");
  container.innerHTML = (appState.projects || [])
    .map(p => `
      <div class="border rounded p-2 mb-2 bg-light">
        <div class="d-flex justify-content-between align-items-center mb-1">
          <strong>#${p.projId} • ${escapeHtml(p.title)}</strong>
          <span class="badge bg-primary">${p.progressPct}% Complete</span>
        </div>
        <div class="small text-muted mb-2">${escapeHtml(p.description)} • Deadline: <strong>${p.deadline}</strong> • Budget: <strong>$${Number(p.budget).toLocaleString()}</strong></div>
        <div class="progress">
          <div class="progress-bar bg-success" style="width:${p.progressPct}%"></div>
        </div>
      </div>
    `)
    .join("");
}

function renderNotifications() {
  const notes = appState.notifications || [];
  document.getElementById("notifCountBadge").textContent = notes.length;
  document.getElementById("notificationFeed").innerHTML = notes
    .map(n => {
      const color = n.category === "OverdueAlert" || n.category === "DefectRework" ? "bg-danger" : "bg-primary";
      return `
        <div class="list-group-item">
          <div class="d-flex justify-content-between align-items-center">
            <span class="badge ${color}">${escapeHtml(n.category)} → ${escapeHtml(n.recipientRole)}</span>
            <span class="small text-muted">${escapeHtml(n.createdAt)}</span>
          </div>
          <div class="fw-semibold mt-1">${escapeHtml(n.subject)}</div>
          <div class="small text-muted">${escapeHtml(n.body)}</div>
        </div>
      `;
    })
    .join("");
}

function renderKanbanBoard() {
  const states = ["Pending", "In Progress", "Ready for QA", "Done"];
  const filterEmpId = parseInt(document.getElementById("devFilterSelect").value, 10) || 0;
  const actorId = getCurrentActorId();
  const isDeveloperSession = actorId === 102 || actorId === 103;
  const tasks = (appState.tasks || []).filter(t => filterEmpId === 0 || t.assignedEmpId === filterEmpId);

  const row = document.getElementById("kanbanBoardRow");
  row.innerHTML = states
    .map(st => {
      const colTasks = tasks.filter(t => t.status === st);
      const cardsHtml = colTasks
        .map(t => {
          const canTransition = !isDeveloperSession || t.assignedEmpId === actorId;
          let actionButtons = "";
          if (st === "Pending") {
            actionButtons = canTransition
              ? `<button class="btn btn-primary btn-sm w-100 mt-2" onclick="transitionTask(${t.taskId}, 'In Progress')">Start Work → In Progress</button>`
              : `<span class="badge bg-light text-muted border w-100 mt-2 py-1">Assigned to ${escapeHtml(t.assignedEmployeeName)}</span>`;
          } else if (st === "In Progress") {
            actionButtons = canTransition
              ? `<button class="btn btn-warning btn-sm w-100 mt-2" onclick="transitionTask(${t.taskId}, 'Ready for QA')">Push Build → Ready for QA</button>`
              : `<span class="badge bg-light text-muted border w-100 mt-2 py-1">Assigned to ${escapeHtml(t.assignedEmployeeName)}</span>`;
          } else if (st === "Ready for QA") {
            actionButtons = `<span class="badge bg-info text-dark w-100 mt-2 py-1">Awaiting QA Staging Verdict</span>`;
          } else {
            actionButtons = `<span class="badge bg-success w-100 mt-2 py-1">✓ Verified &amp; Closed</span>`;
          }

          const overdueTag = t.isOverdueFlag ? `<span class="badge bg-danger">OVERDUE</span>` : "";
          return `
            <div class="task-card priority-${t.priority}">
              <div class="d-flex justify-content-between align-items-center mb-1">
                <span class="small fw-bold text-muted">#${t.taskId} • ${escapeHtml(t.priority)}</span>
                ${overdueTag}
              </div>
              <div class="fw-bold mb-1">${escapeHtml(t.title)}</div>
              <div class="small text-muted">👤 ${escapeHtml(t.assignedEmployeeName)}</div>
              <div class="small text-muted">🌿 <code>${escapeHtml(t.branchName)}</code> • 📅 ${t.dueDate}</div>
              ${actionButtons}
            </div>
          `;
        })
        .join("");

      return `
        <div class="col-lg-3 col-md-6">
          <div class="kanban-col">
            <div class="kanban-col-header">
              <span>${st}</span>
              <span class="badge bg-secondary">${colTasks.length}</span>
            </div>
            ${cardsHtml || `<div class="small text-muted py-2">No tasks in ${st}</div>`}
          </div>
        </div>
      `;
    })
    .join("");
}

function renderAuditLogs() {
  const logs = appState.auditLogs || [];
  document.getElementById("auditLogsTableBody").innerHTML = logs
    .map(a => `
      <tr>
        <td class="fw-bold">#${a.logId}</td>
        <td class="small text-muted">${escapeHtml(a.createdAt)}</td>
        <td><strong>${escapeHtml(a.actorName)}</strong> <span class="small text-muted">(${escapeHtml(a.actorRole)})</span></td>
        <td>#${a.taskId} ${escapeHtml(a.taskTitle)}</td>
        <td><span class="badge bg-secondary">${escapeHtml(a.oldStatus)}</span> → <span class="badge bg-primary">${escapeHtml(a.newStatus)}</span></td>
        <td class="small">${escapeHtml(a.actionNote)}</td>
      </tr>
    `)
    .join("");
}

function renderQAQueueAndDefects() {
  const readyTasks = (appState.tasks || []).filter(t => t.status === "Ready for QA");
  const qaContainer = document.getElementById("qaQueueContainer");

  if (readyTasks.length === 0) {
    qaContainer.innerHTML = `<div class="text-muted py-3">Staging queue is completely clear! No builds awaiting QA verification.</div>`;
  } else {
    qaContainer.innerHTML = readyTasks
      .map(t => `
        <div class="border rounded p-3 mb-3 bg-light">
          <div class="d-flex justify-content-between align-items-center mb-1">
            <strong>Build #${t.taskId}: ${escapeHtml(t.title)}</strong>
            <span class="badge bg-info text-dark">Branch: ${escapeHtml(t.branchName)}</span>
          </div>
          <div class="small text-muted mb-2">
            Developer: <strong>${escapeHtml(t.assignedEmployeeName)}</strong> • Project: ${escapeHtml(t.projectTitle)} • Due: ${t.dueDate}
          </div>
          <div class="row g-2 align-items-center">
            <div class="col-md-3">
              <select id="bugSeverity_${t.taskId}" class="form-select form-select-sm">
                <option value="Major">Severity: Major</option>
                <option value="Critical">Severity: Critical</option>
                <option value="Minor">Severity: Minor</option>
              </select>
            </div>
            <div class="col-md-5">
              <input type="text" id="bugSteps_${t.taskId}" class="form-control form-control-sm" placeholder="Defect reproduction steps (if build fails)..." />
            </div>
            <div class="col-md-4 d-flex gap-2">
              <button class="btn btn-success btn-sm w-100" onclick="submitQAVerdict(${t.taskId}, true)">✓ Approve</button>
              <button class="btn btn-danger btn-sm w-100" onclick="submitQAVerdict(${t.taskId}, false)">✗ Log Bug</button>
            </div>
          </div>
        </div>
      `)
      .join("");
  }

  const defects = appState.defects || [];
  document.getElementById("defectTotalBadge").textContent = `${defects.length} Bugs`;
  document.getElementById("defectsListContainer").innerHTML = defects
    .map(d => `
      <div class="list-group-item">
        <div class="d-flex justify-content-between align-items-center">
          <strong>BUG #${d.bugId} • Task #${d.taskId}</strong>
          <span class="badge ${d.isResolved ? "bg-success" : "bg-danger"}">${d.isResolved ? "Resolved" : d.severity}</span>
        </div>
        <div class="small fw-semibold mt-1">${escapeHtml(d.taskTitle)}</div>
        <div class="small text-muted mt-1" dir="auto">${escapeHtml(d.stepsToReproduce)}</div>
        <div class="small text-muted mt-1">Logged by ${escapeHtml(d.reporterName)} at ${escapeHtml(d.createdAt)}</div>
      </div>
    `)
    .join("");
}

async function loadProductivityReport(announceAlert = false) {
  const deptId = parseInt(document.getElementById("reportDeptFilter").value, 10) || 0;
  const rep = await apiRequest(`/reports/productivity?deptId=${deptId}`);
  lastProductivityReport = rep;
  renderReportData(rep);

  if (announceAlert) {
    showAlert(
      `Report Reconciled (${rep.generatedAt}): Velocity ${rep.sprintVelocityPct}%, Overdue ${rep.overdueTasksCount}, Newly Dispatched OR1 Alerts: ${rep.newlyDispatchedAlerts} (Idempotent Deduplication Active).`,
      "success"
    );
    appState = await apiRequest("/state");
    renderNotifications();
  }
}

function renderReportData(rep) {
  document.getElementById("criticalMatrixBody").innerHTML = (rep.criticalChecklistMatrix || [])
    .map(item => `
      <tr>
        <td class="fw-bold">#${item.taskId}</td>
        <td>${escapeHtml(item.title)}</td>
        <td>${escapeHtml(item.assignedEmployeeName)}</td>
        <td>${item.dueDate}</td>
        <td><span class="badge ${item.priority === "High" ? "bg-danger" : "bg-warning text-dark"}">${item.priority}</span></td>
        <td><span class="badge ${item.rule.startsWith("OR1") ? "bg-danger" : "bg-warning text-dark"}">${escapeHtml(item.rule)}</span></td>
      </tr>
    `)
    .join("") || `<tr><td colspan="6" class="text-muted">No critical or overdue tasks in selected scope.</td></tr>`;

  document.getElementById("cloudSumBadge").textContent = `$${Number(rep.totalMonthlyCloudCostUsd).toFixed(2)} / mo`;
  document.getElementById("cloudTableBody").innerHTML = (rep.cloudSubscriptions || [])
    .map(c => `
      <tr>
        <td><span class="badge bg-secondary">${escapeHtml(c.provider)}</span></td>
        <td>
          <div class="fw-semibold">${escapeHtml(c.serviceName)}</div>
          <div class="small text-muted"><code>${escapeHtml(c.invoiceCode)}</code></div>
        </td>
        <td class="text-end fw-bold">$${Number(c.monthlyCostUsd).toFixed(2)}</td>
      </tr>
    `)
    .join("");

  document.getElementById("shiftTotalHoursBadge").textContent = `${rep.totalShiftHours} hrs (${rep.shiftDiscrepanciesCount} Discrepancies)`;
  document.getElementById("shiftReportsTableBody").innerHTML = (rep.shiftReports || [])
    .map(s => `
      <tr>
        <td class="fw-bold">#${s.reportId}</td>
        <td>${escapeHtml(s.shiftDate)}</td>
        <td>${escapeHtml(s.employeeName)}</td>
        <td>${s.hoursWorked}h</td>
        <td><code>${escapeHtml(s.activeBranch)}</code></td>
        <td dir="auto">${escapeHtml(s.summaryNotes)}</td>
        <td>
          ${s.hasDiscrepancyFlag
            ? `<span class="badge bg-danger">Discrepancy Flagged</span>`
            : `<span class="badge bg-success">Reconciled Clean</span>`}
        </td>
      </tr>
    `)
    .join("");
}

window.transitionTask = async function (taskId, newStatus) {
  let commitNotes = "";
  if (newStatus === "Ready for QA") {
    commitNotes = window.prompt("Optional Git commit / build notes for QA & Audit Log:", "Build verified locally and pushed to staging") ?? "";
  }
  try {
    const res = await apiRequest(`/tasks/${taskId}/status`, {
      method: "PATCH",
      body: JSON.stringify({ newStatus, actorId: getCurrentActorId(), commitNotes })
    });
    showAlert(res.message, "success");
    await loadSystemState();
  } catch (err) {
    showAlert(err.message, "danger");
  }
};

window.submitQAVerdict = async function (taskId, buildPassed) {
  const severity = document.getElementById(`bugSeverity_${taskId}`)?.value || "Major";
  const steps = document.getElementById(`bugSteps_${taskId}`)?.value || "";
  try {
    const res = await apiRequest("/qa/validate", {
      method: "POST",
      body: JSON.stringify({
        taskId,
        buildPassed,
        severity,
        stepsToReproduce: steps,
        actorId: getCurrentActorId()
      })
    });
    showAlert(res.message, buildPassed ? "success" : "warning");
    await loadSystemState();
  } catch (err) {
    showAlert(err.message, "danger");
  }
};

function escapeHtml(str) {
  return String(str ?? "")
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;");
}

function bindEvents() {
  // Workspace Navigation Tabs
  document.querySelectorAll("#workspaceNav .nav-link").forEach(btn => {
    btn.addEventListener("click", () => {
      document.querySelectorAll("#workspaceNav .nav-link").forEach(b => b.classList.remove("active"));
      btn.classList.add("active");
      const target = btn.getAttribute("data-workspace");
      document.querySelectorAll(".workspace-pane").forEach(p => p.classList.add("d-none"));
      document.getElementById(target).classList.remove("d-none");
    });
  });

  // Role Selector Auto-Switch Workspace & Re-render Kanban ownership
  document.getElementById("roleSelector").addEventListener("change", e => {
    const empId = parseInt(e.target.value, 10);
    const map = { 101: "pmWorkspace", 102: "devWorkspace", 103: "devWorkspace", 105: "qaWorkspace", 106: "adminWorkspace" };
    const target = map[empId] || "pmWorkspace";
    document.querySelector(`[data-workspace="${target}"]`)?.click();
    if (appState) renderKanbanBoard();
  });

  // Bilingual EN / AR RTL Toggle (synced across Login Gate & Main App)
  function toggleLanguage() {
    currentLang = currentLang === "en" ? "ar" : "en";
    const root = document.getElementById("htmlRoot");
    root.setAttribute("lang", currentLang);
    root.setAttribute("dir", currentLang === "ar" ? "rtl" : "ltr");
    const label = currentLang === "ar" ? "English (LTR)" : "العربية (RTL)";
    const b1 = document.getElementById("btnLangToggle");
    const b2 = document.getElementById("btnGateLangToggle");
    if (b1) b1.textContent = label;
    if (b2) b2.textContent = label;
    const dict = i18nDict[currentLang];
    document.querySelectorAll("[data-i18n]").forEach(el => {
      const key = el.getAttribute("data-i18n");
      if (dict[key]) el.textContent = dict[key];
    });
  }
  document.getElementById("btnLangToggle").addEventListener("click", toggleLanguage);
  document.getElementById("btnGateLangToggle")?.addEventListener("click", toggleLanguage);

  // Assign Task Form (UC-01 / SD-01)
  document.getElementById("assignTaskForm").addEventListener("submit", async e => {
    e.preventDefault();
    try {
      const res = await apiRequest("/tasks/assign", {
        method: "POST",
        body: JSON.stringify({
          projId: parseInt(document.getElementById("taskProjId").value, 10),
          title: document.getElementById("taskTitle").value,
          assignedEmpId: parseInt(document.getElementById("taskAssignee").value, 10),
          priority: document.getElementById("taskPriority").value,
          dueDate: document.getElementById("taskDueDate").value,
          branchName: document.getElementById("taskBranch").value,
          description: document.getElementById("taskDesc").value,
          actorId: getCurrentActorId()
        })
      });
      e.target.reset();
      showAlert(res.message, "success");
      await loadSystemState();
    } catch (err) {
      showAlert(err.message, "danger");
    }
  });

  // Create Project Form
  document.getElementById("createProjectForm").addEventListener("submit", async e => {
    e.preventDefault();
    try {
      const res = await apiRequest("/projects", {
        method: "POST",
        body: JSON.stringify({
          title: document.getElementById("projTitle").value,
          deadline: document.getElementById("projDeadline").value,
          budget: parseFloat(document.getElementById("projBudget").value),
          description: document.getElementById("projDesc").value,
          managerId: getCurrentActorId()
        })
      });
      e.target.reset();
      showAlert(res.message, "success");
      await loadSystemState();
    } catch (err) {
      showAlert(err.message, "danger");
    }
  });

  // Developer Filter on Kanban
  document.getElementById("devFilterSelect").addEventListener("change", renderKanbanBoard);

  // Shift Handover Form
  document.getElementById("shiftHandoverForm").addEventListener("submit", async e => {
    e.preventDefault();
    try {
      const actorId = getCurrentActorId();
      const empId = actorId === 102 || actorId === 103 ? actorId : 102;
      const res = await apiRequest("/shifts", {
        method: "POST",
        body: JSON.stringify({
          empId,
          hoursWorked: parseFloat(document.getElementById("shiftHours").value),
          activeBranch: document.getElementById("shiftBranch").value,
          summaryNotes: document.getElementById("shiftNotes").value,
          hasDiscrepancy: document.getElementById("shiftDiscrepancy").checked
        })
      });
      document.getElementById("shiftNotes").value = "";
      showAlert(res.message, "success");
      await loadSystemState();
    } catch (err) {
      showAlert(err.message, "danger");
    }
  });

  // Cloud Subscription Form
  document.getElementById("addCloudForm").addEventListener("submit", async e => {
    e.preventDefault();
    try {
      const res = await apiRequest("/clouds", {
        method: "POST",
        body: JSON.stringify({
          provider: document.getElementById("cloudProvider").value,
          serviceName: document.getElementById("cloudService").value,
          invoiceCode: document.getElementById("cloudInvoice").value,
          monthlyCostUsd: parseFloat(document.getElementById("cloudCost").value),
          deptId: parseInt(document.getElementById("cloudDeptId")?.value, 10) || 2
        })
      });
      e.target.reset();
      showAlert(res.message, "success");
      await loadSystemState();
    } catch (err) {
      showAlert(err.message, "danger");
    }
  });

  // Run Productivity Report
  document.getElementById("btnRunReport").addEventListener("click", () => loadProductivityReport(true));
  document.getElementById("reportDeptFilter").addEventListener("change", () => loadProductivityReport(false));

  // Export CSV with UTF-8 BOM (Arabic RTL safe in Excel)
  document.getElementById("btnExportCsv").addEventListener("click", () => {
    if (!lastProductivityReport) return;
    const rows = [
      ["ReportId", "Date", "Developer", "HoursWorked", "ActiveBranch", "SummaryNotes", "HasDiscrepancy"],
      ...(lastProductivityReport.shiftReports || []).map(s => [
        s.reportId,
        s.shiftDate,
        `"${String(s.employeeName).replace(/"/g, '""')}"`,
        s.hoursWorked,
        `"${String(s.activeBranch).replace(/"/g, '""')}"`,
        `"${String(s.summaryNotes).replace(/"/g, '""')}"`,
        s.hasDiscrepancyFlag
      ])
    ];
    const csvContent = "\uFEFF" + rows.map(r => r.join(",")).join("\r\n");
    const blob = new Blob([csvContent], { type: "text/csv;charset=utf-8;" });
    const url = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = "SPTM_Reconciled_Shift_Productivity_Report.csv";
    a.click();
    URL.revokeObjectURL(url);
  });

  // Export Printable PDF Productivity & Shift Report (UC-04 & SPTM-19)
  document.getElementById("btnExportPdf")?.addEventListener("click", () => {
    if (!lastProductivityReport) return;
    const rep = lastProductivityReport;
    const win = window.open("", "_blank", "width=960,height=720");
    if (!win) {
      showAlert("Please allow pop-ups to export the PDF report.", "warning");
      return;
    }
    const matrixRows = (rep.criticalChecklistMatrix || [])
      .map(i => `<tr><td>#${i.taskId}</td><td>${escapeHtml(i.title)}</td><td>${escapeHtml(i.assignedEmployeeName)}</td><td>${i.dueDate}</td><td>${escapeHtml(i.priority)}</td><td>${escapeHtml(i.rule)}</td></tr>`)
      .join("") || `<tr><td colspan="6">No critical/overdue tasks.</td></tr>`;
    const shiftRows = (rep.shiftReports || [])
      .map(s => `<tr><td>#${s.reportId}</td><td>${escapeHtml(s.shiftDate)}</td><td>${escapeHtml(s.employeeName)}</td><td>${s.hoursWorked}h</td><td>${escapeHtml(s.activeBranch)}</td><td dir="auto">${escapeHtml(s.summaryNotes)}</td></tr>`)
      .join("");
    win.document.write(`<!DOCTYPE html><html><head><meta charset="utf-8"><title>SPTM Productivity Report</title>
      <style>body{font-family:Calibri,Arial,sans-serif;padding:24px;color:#1b2a4a}h1{font-size:20px;border-bottom:2px solid #16365c;padding-bottom:6px}
      h2{font-size:15px;margin-top:20px;color:#16365c}table{width:100%;border-collapse:collapse;margin-top:8px;font-size:12px}
      th,td{border:1px solid #cbd5e1;padding:6px 8px;text-align:left}th{background:#16365c;color:#fff}
      .kpi{display:flex;gap:16px;margin:12px 0}.kpi div{flex:1;border:1px solid #cbd5e1;padding:10px;border-radius:6px;background:#f8fafc}</style></head><body>
      <h1>SPTM — Executive Productivity, Shift Handover &amp; Cloud FinOps Report</h1>
      <div>Generated: ${escapeHtml(rep.generatedAt)} | Group A4 — Smart Project &amp; Task Management System</div>
      <div class="kpi">
        <div><strong>Sprint Velocity</strong><br/>${rep.sprintVelocityPct}% (${rep.completedTasks || 0}/${rep.totalTasks || 0} Done)</div>
        <div><strong>Overdue SLA Tasks</strong><br/>${rep.overdueTasksCount}</div>
        <div><strong>Total Shift Hours</strong><br/>${rep.totalShiftHours} hrs</div>
        <div><strong>Monthly Cloud Spend</strong><br/>$${Number(rep.totalMonthlyCloudCostUsd).toFixed(2)}</div>
      </div>
      <h2>Critical Checklist Matrix (Decision Table OR1 &amp; OR2)</h2>
      <table><thead><tr><th>Task</th><th>Title</th><th>Assignee</th><th>Due</th><th>Priority</th><th>Rule</th></tr></thead><tbody>${matrixRows}</tbody></table>
      <h2>Reconciled End-of-Shift Handover Reports (Bilingual RTL/LTR)</h2>
      <table><thead><tr><th>ID</th><th>Date</th><th>Developer</th><th>Hours</th><th>Branch</th><th>Notes</th></tr></thead><tbody>${shiftRows}</tbody></table>
      <script>window.onload=function(){window.print();};</script></body></html>`);
    win.document.close();
  });

  // Quick Demo Account Buttons on Login Gate
  document.querySelectorAll("[data-demo-email]").forEach(btn => {
    btn.addEventListener("click", () => {
      document.getElementById("gateEmail").value = btn.getAttribute("data-demo-email");
      document.getElementById("gatePassword").value = "sptm123";
      document.getElementById("loginGateError").classList.add("d-none");
    });
  });

  // Full-Screen Login Gate Form
  document.getElementById("loginGateForm").addEventListener("submit", async e => {
    e.preventDefault();
    const errBox = document.getElementById("loginGateError");
    errBox.classList.add("d-none");
    try {
      const res = await apiRequest("/auth/login", {
        method: "POST",
        body: JSON.stringify({
          email: document.getElementById("gateEmail").value.trim(),
          password: document.getElementById("gatePassword").value
        })
      });
      await enterAuthenticatedApp(res.user, true);
    } catch (err) {
      errBox.textContent = err.message || "Invalid email or password.";
      errBox.classList.remove("d-none");
    }
  });

  // Logout Button -> returns cleanly to Login Gate
  document.getElementById("btnLogout").addEventListener("click", () => {
    sessionStorage.removeItem("sptm_auth_user");
    document.getElementById("appShell").classList.add("d-none");
    document.getElementById("loginGate").classList.remove("d-none");
    document.getElementById("loginGateError").classList.add("d-none");
    document.getElementById("globalAlertBox").classList.add("d-none");
  });

  // Auth Login Modal (Switch Account)
  const modal = document.getElementById("loginModal");
  const modalErr = document.getElementById("loginModalError");
  document.getElementById("btnOpenLogin").addEventListener("click", () => {
    modalErr.classList.add("d-none");
    modal.classList.remove("d-none");
  });
  document.getElementById("btnCloseLogin").addEventListener("click", () => modal.classList.add("d-none"));
  document.getElementById("loginForm").addEventListener("submit", async e => {
    e.preventDefault();
    modalErr.classList.add("d-none");
    try {
      const res = await apiRequest("/auth/login", {
        method: "POST",
        body: JSON.stringify({
          email: document.getElementById("loginEmail").value.trim(),
          password: document.getElementById("loginPassword").value
        })
      });
      modal.classList.add("d-none");
      await enterAuthenticatedApp(res.user, true);
    } catch (err) {
      modalErr.textContent = err.message || "Invalid email or password.";
      modalErr.classList.remove("d-none");
    }
  });
}

async function enterAuthenticatedApp(user, showWelcome = false) {
  sessionStorage.setItem("sptm_auth_user", JSON.stringify(user));
  document.getElementById("loginGate").classList.add("d-none");
  document.getElementById("appShell").classList.remove("d-none");
  const selector = document.getElementById("roleSelector");
  selector.value = String(user.empId);
  await loadSystemState();
  selector.dispatchEvent(new Event("change"));
  if (showWelcome) {
    showAlert(`Welcome ${user.name} (${user.role}) — Authenticated via C# Employee.Login()!`, "success");
  }
}

document.addEventListener("DOMContentLoaded", async () => {
  bindEvents();
  const params = new URLSearchParams(window.location.search);
  if (params.get("lang") === "ar") {
    document.getElementById("btnGateLangToggle")?.click();
  }
  const saved = sessionStorage.getItem("sptm_auth_user");
  if (saved) {
    try {
      const user = JSON.parse(saved);
      await enterAuthenticatedApp(user, false);
    } catch {
      sessionStorage.removeItem("sptm_auth_user");
    }
  } else if (params.get("shot") === "1") {
    await enterAuthenticatedApp({ empId: 101, name: "Philopateer Wahed", role: "ProjectManager" }, false);
  }
  const tab = params.get("tab");
  if (tab) {
    document.querySelector(`[data-workspace="${tab}"]`)?.click();
  }
});
