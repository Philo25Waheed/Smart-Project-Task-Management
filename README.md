# Smart Project Task Management (SPTM)

A full-stack **Smart Project Task Management** system combining an **ASP.NET Core** backend API, web frontend, complete **UML design artifacts** (ArgoUML), Jira tracking screenshots, and comprehensive project documentation.

---

## ✨ What's Included

- **`Backend/`** — ASP.NET Core backend (`SptmBackend.csproj`) organized with Controllers, Data, Models, and Services.
- **`Frontend/`** — Web user interface for managing projects and tasks.
- **`argouml/`** — Complete UML diagrams (`.zargo` + `.png`):
  - Use Case Diagram
  - Class Diagram
  - Activity Diagram
  - Sequence Diagrams (`SD01_Assign_Task`, `SD02_Overdue_Alert`)
- **`Final_Report_ArgoUML/`** & **`jira_screenshots/`** — Project workflow tracking and design assets.
- **Reports & Guides**: `Final Report.pdf` and `SPTM_Project_Complete_Guide_AR.pdf`.
- **`run_sptm.bat`** — Quick launch script for local development.

---

## 🛠️ Tech Stack

- **Backend**: C# / ASP.NET Core
- **Frontend**: HTML5, CSS3, JavaScript
- **Design & Modeling**: UML (ArgoUML), Jira

---

## 🚀 Running Locally

1. Clone the repository:
   ```bash
   git clone https://github.com/Philo25Waheed/Smart-Project-Task-Management.git
   cd Smart-Project-Task-Management
   ```
2. Run the backend:
   ```bash
   cd Backend
   dotnet restore
   dotnet run
   ```
3. Or use `run_sptm.bat` on Windows to launch the full system.
