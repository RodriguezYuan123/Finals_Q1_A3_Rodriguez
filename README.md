# Finals_Q1 – TodoApi (Backend)

> **Rodriguez** · Phase 2 Finals · .NET 8 Web API

---

## Overview

**TodoApi** is a production-grade RESTful API built with **.NET 8 Web API (C#)** that serves as the backend for the integrated Todo Management System (Finals Q1 & Q2).

It stores todos in an **in-memory `List<Todo>`** (no database required) and implements a **Bonus Challenge B blockchain-style immutability ledger** using SHA-256 hashing.

---

## Architecture Patterns Used

| Pattern | Where |
|---|---|
| **Controller-based MVC** | `TodosController` with `[ApiController]` and `[Route]` attributes |
| **Data Transfer Objects (DTOs)** | `CreateTodoDto`, `UpdateTodoDto` – separate input from entity model |
| **Service Layer** | `BlockchainService` – static utility for hashing & chain verification |
| **Immutable Updates** | PUT and DELETE re-calculate hashes for all downstream blocks |
| **Thread Safety** | `lock (_lock)` on all writes to the shared `_todos` list |
| **CORS Policy** | Named policy `"ReactDevServer"` — allows `http://localhost:5173` |
| **Swagger / OpenAPI** | Auto-generated docs served at `http://localhost:5000` (root) |

---

## API Endpoints

| Method | Route | Status Codes | Description |
|--------|-------|--------------|-------------|
| `GET` | `/api/todos` | 200 | Returns all todos |
| `GET` | `/api/todos/{id}` | 200, 404 | Returns a single todo by GUID |
| `POST` | `/api/todos` | 201, 400 | Creates a new todo |
| `PUT` | `/api/todos/{id}` | 200, 400, 404 | Updates an existing todo |
| `DELETE` | `/api/todos/{id}` | 204, 404 | Removes a todo |
| `GET` | `/api/todos/verify` | 200, 409 | *(Bonus B)* Verifies blockchain chain integrity |

### Request Bodies

**POST /api/todos**
```json
{ "title": "Buy groceries", "completed": false }
```

**PUT /api/todos/{id}**
```json
{ "title": "Buy groceries (updated)", "completed": true }
```

### Validation
- `title` must not be empty or whitespace → `400 Bad Request`

---

## Bonus Challenge B – Blockchain Ledger

Every todo acts as a **block** in a linked chain:

- **`PreviousHash`** – SHA-256 hash of the preceding block (`"0"` for genesis)
- **`Hash`** – SHA-256 of `Id + Title + Completed + CreatedAt + PreviousHash`
- `PUT` and `DELETE` **re-hash** all downstream blocks so the chain stays valid
- `GET /api/todos/verify` traverses the chain and returns:
  - `200 OK` → `{ "status": "Chain Valid" }`
  - `409 Conflict` → `{ "status": "Chain Tampered" }`

---

## Setup & Execution

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### Run the API

```bash
dotnet run
```

The API starts at **`http://localhost:5000`**  
Swagger UI is available at **`http://localhost:5000`** (root `/`)

### Build

```bash
dotnet build
```

### Run Tests (if added)

```bash
dotnet test
```

---

## Project Structure

```
Finals_Q1_A3_Rodriguez/
├── Controllers/
│   └── TodosController.cs      # All CRUD + verify endpoints
├── Models/
│   ├── Todo.cs                 # Entity with blockchain fields
│   ├── CreateTodoDto.cs        # POST input shape
│   └── UpdateTodoDto.cs        # PUT input shape
├── Services/
│   └── BlockchainService.cs    # SHA-256 hashing & chain verification
├── Program.cs                  # App bootstrap, CORS, Swagger
├── appsettings.json            # Configured to port 5000
└── TodoApi.csproj
```

---

## Technical Debt Fixes (Finals_Q2 Reference)

The following bugs from the Technical Audit are **documented here** and fixed in the Finals_Q2 frontend:

| # | Bug | Fix |
|---|-----|-----|
| 1 | `prev.filter(t => t.title !== id)` — filters by title instead of id | `prev.filter(t => t.id !== id)` |
| 2 | `.filter()` used instead of `.map()` for updates | `todos.map(t => t.id === id ? { ...t, ...updates } : t)` |
| 3 | `key={index}` used on list items — breaks reconciliation | `key={t.id}` — use stable GUID as key |

---

## CORS Configuration

The API is configured to accept cross-origin requests from:

```
http://localhost:5173   ← Vite / React dev server (Finals_Q2)
```

---

*Rodriguez · Finals Q1 · Phase 2 Todo Management System*
