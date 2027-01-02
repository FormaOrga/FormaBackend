# 🧠 Forma — AI-Assisted Fitness Backend API

[![CI](https://github.com/FormaOrga/FormaBackend/actions/workflows/ci.yml/badge.svg)](https://github.com/FormaOrga/FormaBackend/actions/workflows/ci.yml)

Forma is an ASP.NET Core Web API backend for a fitness tracking mobile app (Flutter frontend), built with Clean Architecture. It manages workouts, nutrition, hydration, and user profiles, with planned AI-driven coaching features that reason over a user's training and nutrition history.

> **Status:** early stage. Authentication, profile pictures, the exercise list, workouts, water intake logging, food search, meal logging/listing, and daily nutrition totals work. 135 common foods are seeded with nutrition values. For a detailed, code-verified description of the project and its known issues, see [Forma.md](Forma.md).

---

## 🏗️ Architecture

The solution follows **Clean Architecture**, split into four projects:

```
Forma.Api             → Controllers, Middleware, Health checks, Program.cs (Presentation Layer)
Forma.Application     → Services, DTOs, Validators, Interfaces, Business Logic
Forma.Domain          → Entities, Enums, Repository Interfaces, Core Business Rules
Forma.Infrastructure  → EF Core, Repositories, Security, Email, File Storage
```

Dependencies point inward: `Domain` references nothing, `Application` references only `Domain`, and `Infrastructure` implements the interfaces declared in `Application` and `Domain`. `Api` references `Application` and `Infrastructure` (only so `Program.cs` can register the implementations). This keeps business logic decoupled from frameworks, databases, and external services.

---

## ⚙️ Tech Stack

- **Framework:** ASP.NET Core Web API (.NET 10, controllers)
- **Database:** PostgreSQL + Entity Framework Core (Npgsql)
- **Authentication:** JWT Bearer tokens
- **Password Hashing:** BCrypt
- **Validation:** FluentValidation
- **Errors:** ProblemDetails (`application/problem+json`) for every error response
- **Email:** MailKit (Gmail SMTP) for OTP delivery
- **File Storage:** Local static file storage (`wwwroot/uploads`), abstracted behind an interface for future cloud storage support
- **Caching:** `IMemoryCache` for transient OTP storage
- **API Docs:** OpenAPI + Scalar UI (Development only)
- **Containers:** Docker (`Dockerfile` + `docker-compose.yml`)
- **Testing:** xUnit, NSubstitute, `WebApplicationFactory`, Testcontainers (PostgreSQL)
- **CI:** GitHub Actions (build and test on every push and pull request)

---

## 🚀 Getting Started

### Prerequisites

- .NET 10 SDK
- PostgreSQL (expected at `localhost:5432`, database `forma_db`), or Docker Desktop to run everything in containers (see [Run with Docker](#run-with-docker))
- A Gmail account with an **app password**, if you want real OTP emails

### 1. Clone

```bash
git clone https://github.com/FormaOrga/FormaBackend.git
cd FormaBackend
```

### 2. Configure secrets

Real values are never stored in `appsettings.json` (it contains empty placeholders). Set them with .NET User Secrets, from the `Forma.Api` folder. The project already has a `UserSecretsId`, so no `init` is needed:

```bash
cd Forma.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=forma_db;Username=postgres;Password=<your-db-password>"
dotnet user-secrets set "JwtSettings:Secret" "<long-random-string, 32+ characters>"
dotnet user-secrets set "EmailSettings:SenderEmail" "<your-gmail-address>"
dotnet user-secrets set "EmailSettings:AppPassword" "<your-gmail-app-password>"
```

Notes:

- The key is `ConnectionStrings` (with an **s**). A misspelled key silently gives an empty connection string.
- User Secrets are only loaded in the **Development** environment. The `https` launch profile sets it for you.

### 3. Run

```bash
dotnet build
dotnet run --project Forma.Api --launch-profile https
```

In Development, the app applies pending database migrations automatically at startup and seeds the exercises (62) and food items (135, with nutrition values per 100 g) from embedded JSON files using fixed GUIDs. Re-running the seeder only inserts missing rows, so restarts never duplicate data. In other environments, apply migrations yourself:

```bash
dotnet ef database update --project Forma.Infrastructure --startup-project Forma.Api
```

The API listens on `https://localhost:7167` and `http://localhost:5106`. The Scalar API reference is available in Development at `https://localhost:7167/scalar/v1`.

### 4. CORS (only for web clients)

Mobile apps are not affected by CORS. If a browser-based client (for example Flutter Web) needs to call the API, list its address in `appsettings.json`:

```json
"Cors": {
  "AllowedOrigins": [ "http://localhost:3000" ]
}
```

By default the list is empty, so no browser origin is allowed. As an environment variable, use `Cors__AllowedOrigins__0=http://localhost:3000`. With Docker Compose, add that variable to the `api` service's `environment` section in `docker-compose.yml`.

### Run with Docker

Docker Desktop must be running ("Engine running"). From the repository root:

```bash
cp .env.example .env
# edit .env and set POSTGRES_PASSWORD and JWT_SECRET
docker compose up --build
```

On Windows PowerShell, use `copy .env.example .env` instead of `cp`.

The values in `.env`:

- `POSTGRES_PASSWORD`: letters and numbers only, at least 12 characters.
- `JWT_SECRET`: at least 32 random characters.
- `EMAIL_SENDER` and `EMAIL_APP_PASSWORD`: optional. Leave them empty unless you want real OTP emails.

The API listens on `http://localhost:8080`, the Scalar docs are at `http://localhost:8080/scalar/v1`, and the health check is at `http://localhost:8080/health`. Notes:

- `.env` is git-ignored. Never commit it. `.env.example` is the template and contains no real values.
- Compose starts PostgreSQL and the API together, and the API waits until the database is healthy. The database is not published to your machine, so it does not clash with a local PostgreSQL on port 5432.
- Database data and uploaded files are kept in Docker volumes. `docker compose down` stops everything and keeps the data, and `docker compose down -v` deletes it.
- If you change `POSTGRES_PASSWORD` after the first run, run `docker compose down -v` once, because PostgreSQL stores the password in its volume when it first starts.
- Compose runs the API in the Development environment, so it migrates and seeds the database at startup. A real deployment should use Production and apply migrations as a deliberate step.

### Run the tests

```bash
dotnet test
```

- `tests/Forma.Tests` contains unit tests (xUnit and NSubstitute). They need no database.
- `tests/Forma.IntegrationTests` starts the real API against a temporary PostgreSQL container, so **Docker Desktop must be running**. See the README in that folder.

Stop the running API before running the tests, otherwise the build fails because the running app locks its files. GitHub Actions runs the same build and tests on every push and pull request.

---

## ✅ Current Features

### Authentication & Email Verification

- OTP-based email verification flow (Pattern A — verify before account creation):
  1. `POST /api/auth/send-otp` — sends a 6-digit cryptographically random OTP to a **new** email; answers with the same generic `200` for already-registered emails (no account enumeration, no code sent to an existing account). Requests for the same email are throttled to one code per 60 s (`429` + `Retry-After`)
  2. `POST /api/auth/verify-otp` — verifies the OTP (single-use, 10-minute expiry); 5 wrong guesses burn the code, so brute force is blocked and a new code is required
  3. `POST /api/auth/register` — creates the account only if the email was verified; the verified flag is cleared immediately after registration, so it cannot be reused
  4. `POST /api/auth/login` — authenticates and returns a JWT
- OTPs are generated with `RandomNumberGenerator` (range `100000`–`999999`, inclusive) and compared in constant time
- Passwords hashed with **BCrypt**, never stored or returned in plain text
- JWT generation with configurable issuer, audience, secret, and expiry (`JwtSettings:ExpiryMinutes`, default 60)
- Request validation with **FluentValidation** (registration, login, OTP, and workout requests)

### Error Responses

Every error from every endpoint uses the same ProblemDetails JSON shape. The message is in the `detail` field:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Not Found",
  "status": 404,
  "detail": "Exercise with ID '...' not found.",
  "traceId": "00-..."
}
```

- Validation errors (400) use the same shape plus an `errors` object that lists the invalid fields
- Custom exceptions (`ConflictException` 409, `UnauthorizedException` 401, `NotFoundException` 404, `ForbiddenException` 403, `ArgumentException` 400) are mapped by a global middleware; `UnauthorizedAccessException` maps to 401
- Errors with no body of their own, such as a missing token (401) or an unknown URL (404), also get a ProblemDetails body
- Unexpected errors return 500 with a generic message. The real exception is only logged

### User Profile

- `POST /api/profile/upload-picture` _(authenticated)_ — uploads a profile picture, stores it on disk, and saves the relative URL on the `User` record
- Returns the picture's **relative** URL in the response (for example `/uploads/profile-pictures/<userId>.jpg`); the file is served as a static file by the API
- File validation: allowed extensions (`.jpg`, `.jpeg`, `.png`, `.webp`), 5MB max size
- Re-uploading overwrites the previous picture (filename keyed by `UserId`)
- Uploaded files are git-ignored (`wwwroot/uploads/`)

### Exercises

- `GET /api/exercises` _(authenticated)_ — returns every exercise with its equipment, difficulty, and the muscles it works (muscle number, muscle name, and percentage contribution). Exercises are sorted by name and each exercise's muscles by contribution. The mobile app uses it to get the exercise ids that `POST /api/workouts/sync` needs
- Optional filter: `GET /api/exercises?muscle=ClavicularHead` (a muscle name or number) keeps only the exercises that work that muscle, and still returns all of their muscles. An unknown muscle returns a 400 ProblemDetails

```json
[
  {
    "id": "e283a456-dd15-479d-a680-28edc98e168c",
    "name": "Barbell Bench Press",
    "equipment": "Barbell",
    "difficulty": "Intermediate",
    "muscles": [
      {
        "muscle": 1,
        "muscleName": "SternocostalHead",
        "percentageContribution": 60
      },
      {
        "muscle": 2,
        "muscleName": "AnteriorDelts",
        "percentageContribution": 15
      },
      {
        "muscle": 0,
        "muscleName": "ClavicularHead",
        "percentageContribution": 15
      },
      {
        "muscle": 10,
        "muscleName": "LateralHeadTriceps",
        "percentageContribution": 10
      }
    ]
  }
]
```

The example shows one of the 62 seeded exercises.

### Workouts

- `POST /api/workouts/sync` _(authenticated)_ — creates a workout with its exercises and sets in one request. Every call creates a new workout; it is not idempotent yet
- Set types: Normal, WarmUp, DropSet, SuperSet, FailureSet, Right, Left (the last two are for single-limb sets), plus optional RPE and rest time per set
- 62 exercises are seeded with fixed ids, each mapped to muscles with percentage contributions
- `GET /api/workouts/{id}` _(authenticated)_ — returns one workout with its exercises and sets. An unknown id returns 404. Another user's workout currently returns 403 (see [Forma.md](Forma.md), KI-18)
- `GET /api/workouts?page=1&pageSize=20` _(authenticated)_ — lists the current user's workouts, newest first, with the number of exercises and sets in each, plus `totalCount`, `page`, `pageSize`, and `totalPages`. `page` must be at least 1 and `pageSize` between 1 and 50 (defaults: 1 and 20), otherwise the response is a 400 ProblemDetails. The counts are calculated by the database, so the sets are never loaded just to count them

```json
{
  "workouts": [
    {
      "id": "3f2b8c1e-5a64-4d0b-9c7e-1b2a3c4d5e6f",
      "date": "2026-11-20T00:00:00Z",
      "startTime": "2026-11-20T16:00:00Z",
      "endTime": "2026-11-20T17:10:00Z",
      "durationMinutes": 70,
      "notes": "Felt strong today",
      "totalExercises": 1,
      "totalSets": 2
    }
  ],
  "totalCount": 11,
  "page": 2,
  "pageSize": 10,
  "totalPages": 2
}
```

### Hydration

- `POST /api/hydration` _(authenticated)_ — logs one water intake (`{ "amountMl": 250, "loggedAt": "2026-11-20T16:30:00Z" }`) for the logged-in user; the user id always comes from the JWT, never from the request body
- `amountMl` must be greater than 0 and at most 2000 ml; `loggedAt` is required and cannot be in the future. Invalid requests return a 400 ProblemDetails
- Returns `200 OK` with the saved intake: `id`, `userId`, `amountMl`, `loggedAt`
- `GET /api/hydration/today` _(authenticated)_ — returns `targetMl`, `consumedMl`, and `remainingMl` (clamped to 0) for the current UTC day. The target is `weight × 35` ml plus `500 ml × workout hours` for today's workout, and only the logged-in user's entries from today are summed

### Foods

- `GET /api/foods?query=&page=1&pageSize=20` _(authenticated)_ — searches the seeded foods by name with a case-insensitive partial match (`?query=chick` finds `Chicken breast, raw`, `Chicken liver`, `Chicken thigh, raw`, and `Chickpeas, cooked`). `%` and `_` are treated as literal characters
- Returns `foods[]` with `id`, `name`, and all nutrition values per 100 g, plus `totalCount`, `page`, `pageSize`, and `totalPages`; results are sorted by name
- `page` must be 1–1,000,000 and `pageSize` 1–50 (defaults: 1 and 20). Invalid paging returns a 400 ProblemDetails

### Meals

- `POST /api/meals` _(authenticated)_ — saves one meal for the logged-in user with its food items in a single database save. The user id always comes from the JWT
- Request body: `{ "type": 1, "loggedAt": "2026-11-20T12:30:00Z", "notes": "optional", "foods": [ { "foodItemId": "...", "quantityGrams": 200 } ] }`. `type` is the `MealType` number: `0` Breakfast, `1` Lunch, `2` Dinner, `3` Snack
- `foods` must contain 1–50 items; each needs a real `foodItemId` and `quantityGrams` between 0 (exclusive) and 5000. `loggedAt` is required and cannot be in the future; `notes` max 2000 characters. Invalid bodies return 400 ProblemDetails
- An unknown `foodItemId` returns **404** and saves nothing (the meal and all items are checked before the single save)
- Returns `200 OK` with the saved meal: `id`, `userId`, `type`, `loggedAt`, `notes`, and `foods[]` (`id`, `foodItemId`, `foodName`, `quantityGrams`)
- `GET /api/meals?date=2026-11-20` _(authenticated)_ — returns the logged-in user's meals for that UTC calendar day (each with its food items), ordered by time then type. Omit `date` for today; an unparseable date returns 400. Only the token user's meals are ever returned
- `GET /api/meals/summary?date=2026-11-20` _(authenticated)_ — daily totals for that UTC day: `date`, `mealCount`, `foodItemCount`, and all 20 calories/macro/micro fields. Each item contributes `foodValuePer100g × quantityGrams / 100`; totals are rounded to 2 decimals. Omit `date` for today; only the token user's meals are counted

### Platform

- `GET /health` — returns `200 Healthy` when the API can reach the database, and `503 Unhealthy` when it cannot. It is not under `api/` because it is meant for Docker and hosting services, not for the app
- All controller routes start with `api/`. A test fails if a new controller breaks this rule
- CORS is configurable and denies every browser origin by default (see [CORS](#4-cors-only-for-web-clients))

### Domain Model

- **User** — profile data, training goal (`Goal` enum), gender, physical stats
- **Workout / WorkoutExercise / Set** — full workout logging structure
- **Exercise / ExerciseMuscleInvolvement** — exercises mapped to muscles with percentage contribution, designed for future AI-driven muscle activation analysis
- **Meal / FoodItem / MealFoodItem** — nutrition logging model; 135 common foods are seeded from `Persistence/SeedData/foods.json` with fixed ids and nutrition values per 100 g (calories in kcal, macros and fiber/sugar in g, minerals and cholesterol in mg, vitamins A/B12/D/K in µg, vitamins B6/C/E in mg). Food search, meal logging (`POST /api/meals`), meal listing by date (`GET /api/meals?date=`), and daily nutrition totals (`GET /api/meals/summary?date=`) are available
- **WaterIntake** — hydration logging model exposed through `POST /api/hydration`
- **HydrationService** — calculates a user's daily water target from body weight and workout duration, and logs water intake

---

## 🔐 Security Notes

- The JWT secret, database password, and email credentials are kept out of source control via **.NET User Secrets** (local development) or the git-ignored `.env` file (Docker); `appsettings.json` contains only empty placeholders
- Login and OTP-send responses are intentionally generic to avoid leaking which accounts exist; `send-otp` returns the same `200` for registered and new emails
- `Users.Email` has a unique database index, so two concurrent registrations with the same email cannot both succeed — the losing request gets a `409` even if both pass the code-level check
- OTPs are cryptographically random, single-use, stored only in memory (no DB persistence), expire after 10 minutes, allow 5 wrong guesses before the code is burned, and are rate-limited to one send per email per 60 seconds; the short-lived "verified" flag is deleted as soon as registration succeeds
- Unexpected errors never return exception details to the client
- CORS allows no browser origin unless one is configured
- Known security gaps are tracked in [Forma.md](Forma.md) (for example moving OTP state to Redis, refresh tokens, and broader rate limiting)

---

## 🚧 In Progress / Planned

- [ ] Finish workouts: idempotent sync, update and delete
- [x] Daily macro/micro summary for a date — `GET /api/meals/summary?date=` (meal logging, listing, and food search are done)
- [x] OTP hardening (KI-11): secure RNG, attempt lockout, send throttle, one-time verified flag, non-revealing send
- [ ] Refresh token support
- [ ] `IAIService` — AI-generated coaching advice based on user training/nutrition data
- [ ] More automated tests (unit and integration tests exist; coverage is still small)
- [ ] Rate limiting, and a branch rule that requires the CI check before merging

---

## 🗂️ Project Structure

```
Forma/
├── Forma.Api/
│   ├── Controllers/
│   │   ├── AuthController.cs
│   │   ├── ExerciseController.cs
│   │   ├── ProfileController.cs
│   │   └── WorkoutController.cs
│   ├── Health/
│   │   └── DatabaseHealthCheck.cs
│   ├── Middleware/
│   │   └── ExceptionHandlingMiddleware.cs
│   └── Program.cs
│
├── Forma.Application/
│   ├── DTOs/ (Auth, Exercise, Workout)
│   ├── Exceptions/
│   ├── Interfaces/
│   ├── Services/
│   ├── Settings/
│   └── Validators/ (Auth, Workout)
│
├── Forma.Domain/
│   ├── Common/ (BaseEntity)
│   ├── Entities/
│   ├── Enums/
│   ├── Interfaces/ (repository interfaces)
│   └── Models/ (WorkoutSummary)
│
├── Forma.Infrastructure/
│   ├── Email/
│   ├── Persistence/ (DbContext, Migrations, DataSeeder)
│   ├── Repositories/
│   ├── Security/ (BCryptPasswordHasher, JwtTokenGenerator, OtpService)
│   └── Storage/ (LocalFileStorageService)
│
├── tests/
│   ├── Forma.Tests/ (unit tests)
│   └── Forma.IntegrationTests/ (API tests with a temporary PostgreSQL container)
│
├── .github/workflows/ci.yml
├── Dockerfile
├── docker-compose.yml
├── .dockerignore
└── .env.example
```

---

## 🧪 Testing the API

A typical end-to-end flow using Scalar, Postman, or similar:

```http
POST /api/auth/send-otp
{ "email": "user@example.com" }

POST /api/auth/verify-otp
{ "email": "user@example.com", "otp": "123456" }

POST /api/auth/register
{ "fullName": "...", "email": "user@example.com", "password": "...", ... }

POST /api/auth/login
{ "email": "user@example.com", "password": "..." }

POST /api/profile/upload-picture   (Authorization: Bearer <token>, form-data: file)

GET  /api/exercises                (Authorization: Bearer <token>)
GET  /api/exercises?muscle=ClavicularHead

POST /api/workouts/sync            (Authorization: Bearer <token>)
GET  /api/workouts/{id}            (Authorization: Bearer <token>)
GET  /api/workouts?page=1&pageSize=20

GET  /health
```

Example `POST /api/workouts/sync` body, using the seeded "Barbell Bench Press" exercise (take exercise ids from `GET /api/exercises`):

```json
{
  "date": "2026-11-20T00:00:00Z",
  "startTime": "2026-11-20T16:00:00Z",
  "endTime": "2026-11-20T17:10:00Z",
  "notes": "Felt strong today",
  "exercises": [
    {
      "exerciseId": "e283a456-dd15-479d-a680-28edc98e168c",
      "order": 1,
      "sets": [
        {
          "setNumber": 1,
          "reps": 12,
          "weight": 40,
          "setType": 1,
          "rpe": 6,
          "restSeconds": 60
        },
        {
          "setNumber": 2,
          "reps": 8,
          "weight": 80,
          "setType": 0,
          "rpe": 8.5,
          "restSeconds": 120
        }
      ]
    }
  ]
}
```

Send timestamps in UTC, ending in `Z`.

---

## 👤 Author

**Ahmed Abdulrahman Amin**
Backend Developer | ASP.NET Core Enthusiast
[LinkedIn](https://www.linkedin.com/in/ahmed-abdulrahman-amin)
