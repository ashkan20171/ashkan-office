# Ashkan Office

### Enterprise Document Management & Workflow Automation Platform

<p align="center">
  <strong>Modernize document operations. Automate approvals. Improve organizational transparency.</strong>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/React-Frontend-61DAFB?logo=react&logoColor=black" alt="React" />
  <img src="https://img.shields.io/badge/ASP.NET%20Core-Backend-512BD4?logo=dotnet&logoColor=white" alt="ASP.NET Core" />
  <img src="https://img.shields.io/badge/SQLite-Database-003B57?logo=sqlite&logoColor=white" alt="SQLite" />
  <img src="https://img.shields.io/badge/Architecture-API--Driven-blue" alt="API Driven" />
  <img src="https://img.shields.io/badge/Status-Active%20Development-orange" alt="Active Development" />
</p>

---

## Overview

**Ashkan Office** is an enterprise-oriented document management and office workflow automation platform designed to streamline organizational communication, document handling, approval processes and administrative operations.

Built with a modern web architecture, the platform combines a React-based frontend with an ASP.NET Core Web API backend and SQLite persistence.

The project focuses on maintainability, modular architecture, secure access management and configurable business workflows.

It is being developed with practical enterprise requirements in mind, including multi-stage approvals, organizational hierarchies, auditability and bilingual user experiences.

## Key Features

### Document & Correspondence Management
- Centralized document and correspondence management.
- Structured document workflows.
- Document attachments and related operations.
- Approval history and decision tracking.

### Advanced Workflow Automation
- Sequential and parallel approval stages.
- Configurable approval thresholds.
- Multi-stage workflow definitions.
- Reusable workflow templates.
- Workflow template editing and duplication.
- Template version history and restoration.
- Historical workflow comparison.

### Identity & Access Management
- Authentication and token-based access.
- Role-based access control (RBAC).
- Permission management.
- User-specific permissions.
- Department-based access restrictions.
- Multiple department memberships.
- Department-specific user roles.

### Auditability & Administration
- Audit trail capabilities.
- Administrative management interfaces.
- Database backup and integrity-related functionality.
- Centralized approval inbox.

### Internationalization
- Persian and English language support.
- Right-to-left (RTL) and left-to-right (LTR) layouts.
- Localization-oriented interface design.

## Technology Stack

| Layer | Technology |
|---|---|
| Frontend | React |
| Build Tool | Vite |
| Backend | ASP.NET Core Web API |
| Programming Languages | JavaScript, C# |
| Database | SQLite |
| Data Access | Entity Framework Core |
| API Architecture | RESTful Web API |
| Authentication | JWT-based authentication |
| Version Control | Git / GitHub |

## Architecture

Ashkan Office follows a frontend/backend separation approach.

```text
Ashkan Office
│
├── Frontend
│   ├── React
│   ├── Vite
│   ├── UI Components
│   ├── API Client
│   └── Localization
│
├── Backend
│   └── ASP.NET Core Web API
│       ├── Controllers
│       ├── Services
│       ├── Data Access
│       ├── Authentication
│       ├── Authorization
│       └── Workflow Engine
│
├── Database
│   └── SQLite
│
└── Documentation
```

## Engineering Principles

The project emphasizes:

- Clean Code and separation of concerns.
- Maintainable and modular application design.
- Secure API endpoints and authorization.
- Reusable components and services.
- Validation at application boundaries.
- Consistent error handling.
- Responsive and accessible user interfaces.
- Incremental development and quality assurance.

## Getting Started

### Prerequisites

Install the following tools:

- Node.js (LTS recommended)
- npm
- .NET SDK compatible with the backend target framework
- Git

### 1. Clone the Repository

```bash
git clone https://github.com/YOUR_USERNAME/ashkan-office.git

cd ashkan-office
```

### 2. Run the Frontend

Navigate to the frontend project directory containing `package.json`:

```bash
npm install
npm run dev
```

### 3. Run the Backend

From the repository root:

```bash
dotnet restore backend/src/Ashkan.Office.Api/Ashkan.Office.Api.csproj

dotnet run --project backend/src/Ashkan.Office.Api/Ashkan.Office.Api.csproj
```

Configure the backend connection string and other required settings according to the project's configuration and environment.

> Note: Development configuration, database initialization and required secrets should be reviewed before running the application in a new environment.

## Project Development Roadmap

Ashkan Office is being developed incrementally.

| Area | Development Focus |
|---|---|
| Core Platform | Authentication and document management |
| Organization Management | Departments, memberships and permissions |
| Approval Workflows | Sequential and parallel approvals |
| Workflow Designer | Visual multi-stage workflow configuration |
| Template Management | Reusable templates and version history |
| Workflow Intelligence | SLA, deadlines and escalation |
| Reporting | Operational and approval performance analytics |
| Quality Engineering | Automated testing and integration validation |

## Current Development Status

The current development line includes work on:

- Multi-stage approval workflows.
- Sequential and parallel approval processing.
- Reusable workflow templates.
- Workflow version history.
- Workflow comparison interfaces.
- Department-level authorization.
- Approval inbox and document history.

**Development status:** Active development. Some features and integrations are still evolving. Production readiness, complete automated test coverage and deployment hardening remain ongoing objectives.

## Quality & Testing

Quality assurance is an important part of the development process.

The intended validation strategy includes:

- Frontend build and component validation.
- Backend build and API validation.
- Integration testing.
- Authentication and authorization testing.
- Workflow state-transition testing.
- Database consistency checks.
- Regression testing.

Not every validation category has been executed against every development version. Refer to the latest release notes for verified results.

## Future Vision

The long-term goal is to evolve Ashkan Office into a flexible enterprise platform with:

- Advanced workflow orchestration.
- SLA monitoring and escalation management.
- Delegation and substitute approvers.
- Operational analytics and reporting.
- Improved audit and compliance capabilities.
- More comprehensive integration options.
- Enhanced usability and accessibility.

## Contributing

Contributions, suggestions and constructive feedback are welcome.

Before submitting changes:

1. Keep changes focused and maintainable.
2. Follow the existing project architecture.
3. Validate affected functionality.
4. Include appropriate documentation.
5. Avoid introducing breaking changes without documenting them.

## License

A license has not yet been specified. Usage, modification and distribution permissions should be defined before public adoption.

---

<p align="center">
  <strong>Ashkan Office</strong><br/>
  Enterprise Workflows. Smarter Document Management.
</p>
