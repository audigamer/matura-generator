# MaturaGenerator

MaturaGenerator is a web application that helps students prepare for Bulgarian state exams (NVO / Matura) by procedurally generating unlimited variations of math problems from templates, running timed tests, and competing in real-time 1v1 duels.

This is my course project for the **ASP.NET Advanced** course at SoftUni (building on and expanding the core engine from my ASP.NET Fundamentals project).

---

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/)
- Microsoft SQL Server / LocalDB / SQLEXPRESS

### Setup

1. Clone the repository:
   ```bash
   git clone https://github.com/audigamer/matura-generator.git
   ```
2. Check `MaturaGenerator/appsettings.json` and adjust the `DefaultConnection` string to your local SQL Server if necessary.
3. Apply database migrations:
   ```bash
   dotnet ef database update --project MaturaGenerator
   ```
4. Run the application:
   ```bash
   dotnet run --project MaturaGenerator
   ```
5. *(Optional)* Run the unit tests:
   ```bash
   dotnet test MaturaGenerator.Tests/MaturaGenerator.Tests.csproj
   ```

On startup, `IdentitySeeder` automatically creates the `User` and `Administrator` roles and seeds an admin account (`admin` / `admin123`) so you can immediately access the Admin area.

---

## Key Features

### 1. Problem Templates & Procedural Generation
Problem generation is driven by reusable templates with mathematical expressions and constraints:
- **Statements**: Support multiple problem phrasings per template, with math blocks inside square brackets `[...]`, e.g. `Решете уравнението [@Ax + @B = @C]`.
- **Constants & Domains**: Placeholders like `@A`, `@B` are sampled from `IntDomain` or `FractionDomain` ranges.
- **Invariants (Rules)**: Expressions evaluated with NCalc (e.g., `A != 0`, `isinteger(C / A)`) ensure generated problems always have clean, valid numbers.
- **Answer Rules**: Supports both **Slider** (`CustomAnswerRule`) and **Multiple Choice** (`MultiChoiceAnswerRule`) inputs.

### 2. Practice Mode & Problem Groups
- Templates are organized into **Problem Groups** (`ProblemGroup`) by topic and target grade (1–12).
- Students can practice a specific template or pick a random problem from any group, with instant answer checking and a countdown timer.

### 3. Timed Tests & Result History
- Admins can compose **Test Templates** (`TestTemplate`) out of ordered `TestSlot` entries, each drawing a random problem from a `ProblemGroup`, with a configurable time limit.
- **Test Sessions** (`TestSession` & `TestSessionQuestion`) are persisted to SQL Server, including auto-saved answer drafts, individual problem checking, early submission, and a **Result History** (`Test/History`) with detailed post-test breakdowns.

### 4. Real-Time 1v1 Duels (SignalR)
- Students can enter the matchmaking **Lobby** and compete in real-time 1v1 duels in the **Arena** via **SignalR** (`MatchHub` at `/matchHub`), complete with live opponent progress updates, a grace period after one player finishes with 100%, and a bot opponent fallback if no human player joins in time.

### 5. Search, Filtering & Pagination
- All main list views (**Problem Templates**, **Problem Groups**, **Test Templates**, and **Result History**) support **search by name**, **grade range filtering** (`MinGrade`–`MaxGrade`), and **pagination** (20 entries per page).

### 6. Users, Roles & Admin Area
- Built with **ASP.NET Core Identity** (`ApplicationUser`) with two roles: `User` and `Administrator`.
- A fallback authorization policy requires authentication by default, while template management lives in a dedicated **`Admin` MVC Area** restricted to `Administrator`.

---

## Tech Stack

- **Target Framework:** .NET 10 (ASP.NET Core MVC)
- **Database & ORM:** Microsoft SQL Server, Entity Framework Core 10 (Code-First Migrations)
- **Authentication & Authorization:** ASP.NET Core Identity
- **Real-Time Communication:** ASP.NET Core SignalR
- **Mathematical Evaluation:** [NCalc](https://github.com/ncalc/ncalc)
- **Frontend:** Razor Views (with sections & partial views), Bootstrap 5, Bootstrap Icons, [KaTeX](https://katex.org/), jQuery Validation
- **Testing:** xUnit, Moq, EF Core InMemory, Coverlet

---

## Software Design & Architecture

The solution is split into three projects:

- **`MaturaGenerator`**: ASP.NET Core MVC web app (`Areas/Admin`, `Controllers`, `Views`, `Hubs`, `Data`, `Models`, `Services`).
- **`MaturaGenerator.MathEngine`**: Standalone AST, lexer/parser, transforms, rule evaluation, and LaTeX rendering pipeline.
- **`MaturaGenerator.Tests`**: xUnit test suite covering `MathEngine` and `Services`.

### 1. Algebraic Data Types (ADTs)
Instead of having many nullable or potentially conflicting property states, I chose to make the code unable to encode impossible states by using ADTs and pattern matching:
- **`PracticeSessionViewModel`**: Either `Active` (session ID, problem, time limit) or `Error` (template and `ProblemGenerationError`).
- **`AnswerCheckResult`**: Closed hierarchy for `Correct`, `Incorrect`, `TimeExpired`, and `SessionNotFound`.
- **`GeneratedAnswerInput`**: Either `Slider(MinValue, MaxValue)` or `MultipleChoice(Choices)`.

### 2. Math Engine & Syntax Tree Pipeline (`MaturaGenerator.MathEngine`)
I chose to parse formulas inside `[...]` with an abstract syntax tree (AST) rather than regex string replacement, which makes simplification and LaTeX conversion much cleaner:
1. **`MathLexer` & `MathParser`**: Tokenize and parse expressions (including inequalities and implicit multiplication) into an AST.
2. **`ConstantSubstitutor`**: Swaps placeholders like `@A` with sampled `int` or `Fraction` values.
3. **`MathSimplifier`**: Cleans up artifacts (`1 * x` -> `x`, `0 * x` -> `0`, `a + 0` -> `a`, `a + (-b)` -> `a - b`, `-(-x)` -> `x`).
4. **`LatexRenderer`**: Converts the AST into LaTeX for KaTeX rendering in the browser.

### 3. Clean OOP, Layers & Services
- **Controllers -> Services -> `MaturaDbContext`**: Controllers stay thin and delegate business logic and EF Core queries to scoped/singleton service interfaces (`IProblemTemplateService`, `IProblemGroupService`, `IProblemGeneratorService`, `IPracticeService`, `ITestTemplateService`, `ITestService`, `IMatchService`).
- **Table-Per-Hierarchy (TPH) Inheritance**: `DomainConstraint` (`IntDomain`, `FractionDomain`) and `AnswerRule` (`CustomAnswerRule`, `MultiChoiceAnswerRule`).
- **Shared Pagination & Filtering**: `ListFilterQuery`, `PagedResult<T>` (`IPagedMetadata`), `QueryablePaginationExtensions.ToPagedResultAsync`, and shared `_FilterBarPartial` / `_PaginationPartial` views avoid duplicating paging/filtering logic.

---

## Validations, Security & Error Handling

- **Client-Side & Server-Side Validation**: DataAnnotations on ViewModels/Entities with localized Bulgarian error messages, jQuery Validation (`_ValidationScriptsPartial`), and explicit `ModelState` checks in controllers.
- **Database Constraints**: Precision (`HasPrecision(18, 4)`), required foreign keys, and `Restrict`/`Cascade` delete behaviors configured in `MaturaDbContext`.
- **Security**:
  - `[ValidateAntiForgeryToken]` on all state-changing `POST` endpoints.
  - Global fallback `RequireAuthenticatedUser` policy + `[Authorize(Roles = IdentitySeeder.AdminRole)]` on admin actions.
  - Per-user ownership checks in `TestService` and `MatchService` to prevent parameter tampering / unauthorized session access.
  - Default Razor HTML encoding to prevent XSS, plus a 500ms timeout guard in `ProblemGeneratorService` against expensive rule expressions.
- **Custom Error Pages**: `UseStatusCodePagesWithReExecute("/Error/{0}")` and `UseExceptionHandler("/Error/Error")` route to `ErrorController` with custom **404 Not Found** (`Views/Error/NotFound.cshtml`) and **500 Server Error** (`Views/Error/ServerError.cshtml`) views.

---

## Database Seeding

- **Identity Seeding (`IdentitySeeder`)**: Seeds the `User` and `Administrator` roles and the default `admin` user on application startup.
- **Problem Template Seeding**: Initial and Matura-style problem templates, domains, invariants, and answer rules are seeded via EF Core migrations (`SeedInitialProblemTemplates`, `SeedMaturaTemplatesAndStatements`).

---

## Unit Tests & Coverage

The `MaturaGenerator.Tests` project tests both `MaturaGenerator.MathEngine` (parsing, substitution, simplification, LaTeX rendering, NCalc evaluation) and all services (`ProblemGeneratorService`, `PracticeService`, `ProblemGroupService`, `ProblemTemplateService`, `TestTemplateService`, `TestService`, and `MatchService`) using **xUnit**, **Moq**, and **EF Core InMemory**.

- **43 / 43 tests passing**
- **Overall Services Line Coverage:** **85.3%** (exceeding the 65% requirement)
  - `ProblemGroupService`: 100%
  - `ProblemTemplateService`: 100%
  - `TestTemplateService`: 100%
  - `PracticeService`: 96.8%
  - `ProblemGeneratorService`: 80.4%
  - `TestService`: 80.0%
  - `MatchService`: 74.4%
