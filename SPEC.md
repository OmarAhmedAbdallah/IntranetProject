# Project Specification: Company Intranet Portal

## 1. Project Overview

This project is a centralized, production-ready Intranet Portal designed for companies. Its primary goal is to improve internal communication, help employees locate colleagues, and provide a secure repository for company documents. The system is built using standard Umbraco MVC to ensure rapid development, robust security, and a highly usable content management backoffice.

## 2. Technical Stack

- **CMS:** Umbraco CMS
- **Framework:** .NET 10 / C#
- **Database:** SQL Server (Database Name: `IntranetDB`)
- **Frontend:** Razor Views (HTML, CSS, standard JavaScript)
- **Tooling:** VS Code, .NET CLI, Umbraco Templates

## 3. Core Architecture

- **Rendering:** Standard Umbraco MVC routing. While the Delivery API is enabled, the primary frontend is built using standard Razor views and standard Umbraco helpers (`IPublishedContent`).
- **Models Mode:** `InMemoryAuto`. Models are generated automatically at runtime. No explicit build commands are required to generate models.
- **Search:** Umbraco Examine (Lucene) for high-performance querying.
- **Logging:** Serilog (structured log output to `/umbraco/Logs/` and async console in Development).

## 4. Project Structure (`IntranetProject/`)

| Path                           | Purpose                                                                                     |
| ------------------------------ | ------------------------------------------------------------------------------------------- |
| `Program.cs`                   | Entry point — wires up Umbraco builder with BackOffice, Website, DeliveryApi, and Composers |
| `appsettings.json`             | Production config: SQL Server connection string, Serilog, Umbraco globals                   |
| `appsettings.Development.json` | Dev overrides: unattended install, console logging, debug mode                              |
| `Views/`                       | Razor templates for Umbraco content rendering (e.g., `HomePage.cshtml`)                     |
| `Views/Partials/`              | Reusable Razor components, including Block Grid and Block List rendering files              |
| `wwwroot/`                     | Static assets (CSS, JS, images)                                                             |

## 5. Feature Backlog

### Phase 1: Core Minimum Viable Product (MVP)

These features represent the foundational layer of the intranet and must be built first.
