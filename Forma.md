# Forma — Project Guide for AI Tools and Contributors

> **Purpose of this file.** A complete, code-verified description of the Forma backend so that any AI tool or new contributor can understand the whole project and safely work on one part of it.
> **Snapshot.** Written against commit `4144e96` (2026-08-04, "fixing some issues and adding WorkoutController").
> **Last updated.** After Jira work items FORMA-2, FORMA-3, FORMA-4, FORMA-6 and FORMA-7 (see "Resolved" in section 10).
> **Rule of precedence.** If this file and the code disagree, the code wins. Fix this file in the same change.
> **Secrets.** Real credentials live only in User Secrets or environment variables; `appsettings.json` holds empty placeholders (KI-01 is resolved). The old values remain in git history and have been rotated, so they are worthless. Never print, copy, or commit real values.

---

## 1. Quick facts

| Item               | Value                                                                                                                                              |
| ------------------ | -------------------------------------------------------------------------------------------------------------------------------------------------- |
| Name               | **Forma**                                                                                                                                          |
| What it is         | Backend REST API for a fitness-tracking mobile app (workouts, nutrition, hydration, user profile), with planned AI coaching                        |
| Client             | Flutter mobile app (separate repository, not part of this repo)                                                                                    |
| Language / runtime | C# on .NET 10 (`net10.0`), nullable reference types and implicit usings enabled in every project                                                   |
| Web framework      | ASP.NET Core Web API (controllers, not minimal APIs)                                                                                               |
| Database           | PostgreSQL via EF Core 10 + Npgsql                                                                                                                 |
| Auth               | JWT Bearer (HS256), BCrypt password hashes, OTP email verification before registration                                                             |
| Validation         | FluentValidation (auto-validation)                                                                                                                 |
| Email              | MailKit over Gmail SMTP (STARTTLS, port 587)                                                                                                       |
| File storage       | Local disk under `wwwroot/uploads`, behind `IFileStorageService`                                                                                   |
| API docs           | OpenAPI + Scalar UI (Development only)                                                                                                             |
| Architecture       | Clean Architecture, four projects                                                                                                                  |
| Solution file      | `Forma.slnx`                                                                                                                                       |
| Dev URLs           | `http://localhost:5106`, `https://localhost:7167` (see `Forma.Api/Properties/launchSettings.json`)                                                 |
| Author             | Ahmed Abdulrahman Amin                                                                                                                             |
| Maturity           | Early stage. Auth, profile picture, and workout _creation_ work. Nutrition and hydration are modeled but not exposed. No tests, Docker, or CI yet. |

---

## 2. Architecture

### 2.1 Projects and dependency rules

```
Forma.Api             Controllers, middleware, Program.cs (composition root)
Forma.Application     Services, DTOs, validators, interfaces, settings, exceptions
Forma.Domain          Entities, enums, repository interfaces, BaseEntity
Forma.Infrastructure  EF Core DbContext, migrations, repositories, security, email, storage
```

Project references (verified from the `.csproj` files):

```mermaid
flowchart TD
  Api[Forma.Api] --> Application[Forma.Application]
  Api --> Infrastructure[Forma.Infrastructure]
  Infrastructure --> Application
  Infrastructure --> Domain[Forma.Domain]
  Application --> Domain
```

Rules every change must respect:

1. `Domain` references nothing. No EF Core, no ASP.NET, no FluentValidation in `Domain`.
2. `Application` references only `Domain` (plus FluentValidation). It must not reference `Infrastructure` or contain EF Core code.
3. `Infrastructure` implements interfaces declared in `Domain` (repositories) and `Application` (security, email, storage).
4. `Api` references `Infrastructure` **only** so `Program.cs` can register implementations in DI. Controllers must depend on `Application` interfaces, never on repositories or `DbContext`.
5. Known impurity (accepted for now): `IProfileService` and `IFileStorageService` use `Microsoft.AspNetCore.Http.IFormFile` inside `Application`.

### 2.2 Where interfaces live

| Interface                                                      | Declared in              | Implemented in                                             |
| -------------------------------------------------------------- | ------------------------ | ---------------------------------------------------------- |
| `IUserRepository`, `IWorkoutRepository`, `IExerciseRepository` | `Domain/Interfaces`      | `Infrastructure/Repositories`                              |
| `IAuthService`, `IProfileService`, `IWorkoutService`           | `Application/Interfaces` | `Application/Services`                                     |
| `IPasswordHasher`                                              | `Application/Interfaces` | `Infrastructure/Security/BCryptPasswordHasher`             |
| `ITokenGenerator`                                              | `Application/Interfaces` | `Infrastructure/Security/JwtTokenGenerator`                |
| `IOtpService`                                                  | `Application/Interfaces` | `Infrastructure/Security/OtpService` (uses `IMemoryCache`) |
| `IEmailSender`                                                 | `Application/Interfaces` | `Infrastructure/Email/MailKitEmailSender`                  |
| `IFileStorageService`                                          | `Application/Interfaces` | `Infrastructure/Storage/LocalFileStorageService`           |

`HydrationService` is a concrete class in `Application/Services` with **no interface and no DI registration** (see KI-19).

### 2.3 Repository layout

```
Forma.slnx
README.md
Forma.Api/
  Program.cs
  appsettings.json                (placeholders only; real values in User Secrets)
  appsettings.Development.json    (logging only)
  Forma.Api.http                  (leftover weatherforecast template)
  Properties/launchSettings.json
  Controllers/ AuthController.cs  ProfileController.cs  WorkoutController.cs
  Middleware/  ExceptionHandlingMiddleware.cs
  wwwroot/uploads/profile-pictures/   (user uploads; ignored by git)
Forma.Application/
  DTOs/Auth/     AuthResponse, LoginRequest, RegisterRequest, SendOtpRequest, VerifyOtpRequest
  DTOs/Workout/  SyncWorkoutRequest, SyncExerciseRequest, SyncSetRequest,
                 WorkoutResponse, WorkoutExerciseResponse, SetResponse,
                 WorkoutListResponse, WorkoutSummaryResponse, SyncWorkoutResponse (unused)
  Exceptions/    ConflictException, ForbiddenException, NotFoundException, UnauthorizedException
  Interfaces/    (see table above)
  Services/      AuthService, ProfileService, WorkoutService, HydrationService
  Settings/      JwtSettings, EmailSettings
  Validators/Auth/     Login, Register, SendOtp, VerifyOtp request validators
  Validators/Workout/  SyncWorkoutRequest, SyncExerciseRequest, SyncSetRequest validators
Forma.Domain/
  Common/BaseEntity.cs
  Entities/  User, Workout, WorkoutExercise, Set, Exercise, ExerciseMuscleInvolvement,
             Meal, MealFoodItem, FoodItem, WaterIntake
  Enums/     Gender, Goal, MealType, Muscle, SetType
  Interfaces/ IUserRepository, IWorkoutRepository, IExerciseRepository
Forma.Infrastructure/
  Email/ MailKitEmailSender.cs
  Migrations/ 20260627152013_InitailMigration (+ Designer) and FormaDbContextModelSnapshot
  Persistence/ FormaDbContex.cs (class FormaDbContext), DataSeeder.cs, Converters/DateTimeUtcConverter.cs
  Repositories/ UserRepository, WorkoutRepository, ExerciseRepository
  Security/ BCryptPasswordHasher, JwtTokenGenerator, OtpService
  Storage/ LocalFileStorageService.cs
```

---

## 3. Getting started

### 3.1 Prerequisites

- .NET 10 SDK
- PostgreSQL (default expected at `localhost:5432`, database `forma_db`)
- `dotnet-ef` tool: `dotnet tool install --global dotnet-ef`
- A Gmail account with an **app password** if you want real OTP emails

### 3.2 Configuration keys

All values below are **placeholders**. Store real values in User Secrets or environment variables, never in `appsettings.json`.

| Key                                   | Meaning                     | Notes                                                                                                                       |
| ------------------------------------- | --------------------------- | --------------------------------------------------------------------------------------------------------------------------- |
| `ConnectionStrings:DefaultConnection` | Npgsql connection string    | Template: `Host=localhost;Port=5432;Database=forma_db;Username=postgres;Password=<password>`                                |
| `JwtSettings:Secret`                  | HMAC signing key            | Use a long random value (32+ characters)                                                                                    |
| `JwtSettings:Issuer`                  | Token issuer                | Currently `FormaApi`                                                                                                        |
| `JwtSettings:Audience`                | Token audience              | Currently `FormaClient`                                                                                                     |
| `JwtSettings:ExpiryMinutes`           | Token lifetime in minutes   | Set to `60` in `appsettings.json`. (Fixed in FORMA-3: the key used to be misnamed `ExpirationInMinutes`, which bound to 0.) |
| `EmailSettings:SmtpHost`              | SMTP host                   | Default `smtp.gmail.com`                                                                                                    |
| `EmailSettings:SmtpPort`              | SMTP port                   | Default `587` (STARTTLS)                                                                                                    |
| `EmailSettings:SenderEmail`           | From address and SMTP login |                                                                                                                             |
| `EmailSettings:SenderName`            | Display name                | Default `Forma`                                                                                                             |
| `EmailSettings:AppPassword`           | Gmail app password          | Secret                                                                                                                      |

Set secrets locally. `Forma.Api.csproj` already contains a `UserSecretsId`, so no `init` is needed. User Secrets only load when the environment is `Development` (the `https` launch profile does this). Use the exact key `ConnectionStrings` (with an **s**): a misspelled key silently gives an empty connection string.

```bash
cd Forma.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=forma_db;Username=postgres;Password=<password>"
dotnet user-secrets set "JwtSettings:Secret" "<long-random-string>"
dotnet user-secrets set "JwtSettings:ExpiryMinutes" "60"
dotnet user-secrets set "EmailSettings:SenderEmail" "<gmail-address>"
dotnet user-secrets set "EmailSettings:AppPassword" "<gmail-app-password>"
```

### 3.3 Database

In **Development**, the app applies pending migrations automatically at startup, right before the seeder runs, so a fresh database works without extra steps. In any other environment migrations are **not** applied automatically; run the command below as a deliberate step.

```bash
dotnet ef database update --project Forma.Infrastructure --startup-project Forma.Api
```

Add a migration (never edit an existing one):

```bash
dotnet ef migrations add <PascalCaseName> --project Forma.Infrastructure --startup-project Forma.Api
dotnet ef migrations has-pending-model-changes --project Forma.Infrastructure --startup-project Forma.Api
```

### 3.4 Run

```bash
dotnet build
dotnet run --project Forma.Api --launch-profile https
```

In Development, OpenAPI is mapped at `/openapi/v1.json` and the Scalar UI at its default route (typically `/scalar/v1`).

---

## 4. Request pipeline and startup

`Program.cs` (a `partial class Program` with `Main`):

1. Registers services (section 4.1).
2. Configures JWT Bearer authentication (`ValidateIssuer`, `ValidateAudience`, `ValidateLifetime`, `ValidateIssuerSigningKey`, all `true`). The default 5-minute clock skew is **not** overridden.
3. Builds the app. In Development: `MapOpenApi()` and `MapScalarApiReference()`.
4. Middleware order: `UseHttpsRedirection` → `ExceptionHandlingMiddleware` → `UseStaticFiles` → `UseAuthentication` → `UseAuthorization` → `MapControllers`.
5. Creates a scope. In Development it applies pending EF Core migrations (`Database.MigrateAsync()`), then runs `DataSeeder.SeedAsync()`, then `app.Run()`.

Not configured: CORS (fine for native mobile, needed for Flutter Web), rate limiting, health checks, API versioning, response compression, refresh tokens, authorization policies or roles (only `[Authorize]`).

### 4.1 DI registrations (all `Scoped`)

`IUserRepository`, `IPasswordHasher`, `ITokenGenerator`, `IAuthService`, `IOtpService`, `IEmailSender`, `IFileStorageService`, `IProfileService`, `DataSeeder`, `IExerciseRepository`, `IWorkoutRepository`, `IWorkoutService`; `FormaDbContext` via `UseNpgsql`; `JwtSettings` and `EmailSettings` via `Configure<T>`; `AddMemoryCache()`; validators via `AddValidatorsFromAssemblyContaining<RegisterRequestValidator>()` plus `AddFluentValidationAutoValidation()`.

### 4.2 Error handling

There are **two different error shapes** (KI-12):

1. `ExceptionHandlingMiddleware` catches exceptions thrown by services and returns JSON `{ "statusCode": <int>, "message": "<text>" }`:

| Exception               | HTTP status                                                           |
| ----------------------- | --------------------------------------------------------------------- |
| `ConflictException`     | 409                                                                   |
| `UnauthorizedException` | 401                                                                   |
| `NotFoundException`     | 404                                                                   |
| `ArgumentException`     | 400                                                                   |
| `ForbiddenException`    | 403                                                                   |
| anything else           | 500, message `An unexpected error occurred.` (logged with `LogError`) |

2. FluentValidation auto-validation failures produce the standard ASP.NET Core `ValidationProblemDetails` 400 response, which has a different JSON shape.

Note: `ProfileController` throws `UnauthorizedAccessException` (a BCL type, not the project's `UnauthorizedException`), which is not mapped and therefore becomes a 500.

### 4.3 Serialization and time

- JSON uses ASP.NET defaults: camelCase property names, **enums as integers** (no `JsonStringEnumConverter` is configured).
- All `DateTime` values are stored as UTC through global EF value converters (`DateTimeUtcConverter`, `NullableDateTimeUtcConverter`): `Unspecified` is labeled UTC, other kinds are converted to UTC on write, and values read back are labeled UTC.
- `WorkoutService` applies `DateTime.SpecifyKind(value, Utc)` to incoming `Date`, `StartTime`, `EndTime`. This **relabels** without converting, so clients must send UTC timestamps ending in `Z` (KI-14).
- Units are not enforced in code. `HydrationService` assumes weight in kilograms and volume in milliliters. Height is validated as `0 < height < 300` (centimeters assumed).

---

## 5. Domain model

All entities inherit `BaseEntity`: `Guid Id`, `DateTime CreatedAt = UtcNow`, `DateTime? UpdatedAt` (never set automatically, KI-15). Guid keys are generated by EF Core on add. Enums are stored as integers.

```mermaid
erDiagram
  USER ||--o{ WORKOUT : logs
  USER ||--o{ MEAL : logs
  USER ||--o{ WATER_INTAKE : logs
  WORKOUT ||--o{ WORKOUT_EXERCISE : contains
  EXERCISE ||--o{ WORKOUT_EXERCISE : used_in
  WORKOUT_EXERCISE ||--o{ SET : has
  EXERCISE ||--o{ EXERCISE_MUSCLE_INVOLVEMENT : targets
  MEAL ||--o{ MEAL_FOOD_ITEM : contains
  FOOD_ITEM ||--o{ MEAL_FOOD_ITEM : used_in
```

### 5.1 Entities

**User**

| Field              | Type       | Notes                                                                                                      |
| ------------------ | ---------- | ---------------------------------------------------------------------------------------------------------- |
| `FullName`         | string     | required, max 100 (validator)                                                                              |
| `Email`            | string     | trimmed and lowercased by `UserRepository`; **no unique index in the DB** (KI-08)                          |
| `PasswordHash`     | string     | BCrypt (library default work factor)                                                                       |
| `Phone`            | string?    | not validated                                                                                              |
| `Gender`           | `Gender?`  | `Male = 0`, `Female = 1`                                                                                   |
| `DateOfBirth`      | DateTime   | must be at least 13 years old                                                                              |
| `ProfilePicture`   | string?    | relative URL such as `/uploads/profile-pictures/<userId>.jpg`                                              |
| `Height`, `Weight` | double     | validated `0 < height < 300`, `0 < weight < 500`                                                           |
| `Goal`             | `Goal`     | see enums                                                                                                  |
| `TrainingSince`    | DateTime   | not validated; DTO default is `DateTime.Now`                                                               |
| `LastLogin`        | DateTime?  | **never updated** by `LoginAsync`                                                                          |
| `Workouts`         | collection | the only navigation collection on `User` (`Meals` and `WaterIntakes` have FKs but no collection on `User`) |

**Workout**: `UserId`, `Date`, `StartTime`, `EndTime?`, `Notes?`, `WorkoutExercises`. `DurationMinutes` is a computed property (`EndTime - StartTime` in minutes, or `null`), ignored by EF (`Ignore(w => w.DurationMinutes)`).

**WorkoutExercise**: `WorkoutId`, `ExerciseId`, `Order`, `Sets`. Join entity between a workout and an exercise, with the position in the session.

**Set**: `WorkoutExerciseId`, `SetNumber`, `Reps`, `Weight` (double), `RestSeconds?`, `Type` (`SetType`, default `Normal`), `RPE?` (double).

**Exercise**: `Name`, `Equipment` (free text), `Difficulty` (free text), `MuscleInvolvements`, `WorkoutExercises`.

**ExerciseMuscleInvolvement**: `ExerciseId`, `Muscle`, `PercentageContribution` (double). In the seed data the contributions of each exercise sum to 100. Intended use: weighted muscle-volume analysis (sets × contribution) for AI coaching. **No code uses it yet.**

**Meal**: `UserId`, `LoggedAt`, `Type` (`MealType`), `Notes?`, `MealFoodItems`.

**MealFoodItem**: `MealId`, `FoodItemId`, `QuantityGrams`.

**FoodItem** (all values per 100 g): `Name`, `Calories`, `Protein`, `Carbohydrates`, `Fats`, `Fiber`, `Sugar`, `Sodium`, `Cholesterol`, `Potassium`, `Calcium`, `Iron`, `Magnesium`, `Zinc`, `VitaminA`, `VitaminB6`, `VitaminB12`, `VitaminC`, `VitaminD`, `VitaminE`, `VitaminK`.

**WaterIntake**: `UserId`, `LoggedAt`, `AmountMl`.

### 5.2 Relationships and delete behavior (configured in `OnModelCreating`)

| Relationship                         | On delete                              |
| ------------------------------------ | -------------------------------------- |
| Workout → WorkoutExercise            | Cascade                                |
| WorkoutExercise → Set                | Cascade                                |
| Exercise → WorkoutExercise           | **Restrict** (workout history is kept) |
| Exercise → ExerciseMuscleInvolvement | Cascade                                |
| Meal → MealFoodItem                  | Cascade                                |
| FoodItem → MealFoodItem              | **Restrict**                           |

Indexes: only foreign-key indexes created by EF conventions. There are no unique indexes and no composite index such as `Workouts(UserId, Date)`.

### 5.3 Enums

- `Goal`: `LoseWeight 0`, `FatLoss 1`, `MaintainWeight 2`, `BuildMuscle 3`, `GainWeight 4`, `ImproveStrength 5`, `ImproveEndurance 6`, `BodyRecomposition 7`.
- `SetType`: `Normal 0`, `WarmUp 1`, `DropSet 2`, `SuperSet 3`, `FailureSet 4`, `Right 5`, `Left 6` (the last two are for single-limb sets).
- `MealType`: `Breakfast 0`, `Lunch 1`, `Dinner 2`, `Snack 3`.
- `Gender`: `Male 0`, `Female 1`.
- `Muscle` (49 values, 0–48), grouped: chest 0–1; shoulders 2–5; biceps 6–8; triceps 9–11; forearms 12–14; back 15–24; quadriceps 25–29; hamstrings 30–32; calves 33–34; glutes and hip muscles 35–41; abs and core 42–46; neck 47–48. Use the enum file for exact names.

### 5.4 Database

One migration exists, `20260627152013_InitailMigration` (typo in the name), creating 10 tables for the 10 entities. Verify nothing is pending with `has-pending-model-changes` before adding migrations.

---

## 6. Features in detail

### 6.1 Registration and login (`AuthController`, `AuthService`)

OTP "Pattern A": verify the email **before** the account exists.

1. `POST /api/auth/send-otp` — if the email is already registered, throws `ConflictException` (409). Otherwise generates a 6-digit OTP, stores it in `IMemoryCache` under `otp:{email-lowercase}` for 10 minutes, and emails it via `IEmailSender`.
2. `POST /api/auth/verify-otp` — compares the code. On success the OTP is deleted (single use) and a flag `otp-verified:{email-lowercase}` is stored for 15 minutes. On failure: `UnauthorizedException` (401), "Invalid or expired OTP."
3. `POST /api/auth/register` — requires the verified flag (else 401), re-checks the email is unused (else 409), hashes the password with BCrypt, saves the user, and returns a JWT.
4. `POST /api/auth/login` — loads the user by email, verifies the BCrypt hash, returns a JWT. The error is the generic "Invalid email or password." (401) for both unknown email and wrong password.

JWT contents: claims `sub` (user id), `email`, and `ClaimTypes.NameIdentifier` (user id); signed HS256; issuer/audience from settings; expiry `UtcNow + ExpiryMinutes`. Controllers read the user id from `ClaimTypes.NameIdentifier`.

Validation rules (FluentValidation):

- Register: full name required, max 100; valid email; password at least 8 chars with an uppercase letter, a lowercase letter, and a digit; date of birth required and at least 13 years old; height and weight ranges as above; `Goal` must be a defined enum value.
- Login: valid email, password not empty. SendOtp: valid email. VerifyOtp: exactly 6 digits.

### 6.2 Profile picture (`ProfileController`, `ProfileService`, `LocalFileStorageService`)

`POST /api/profile/upload-picture` (Bearer, multipart form field `file`). Allowed extensions `.jpg .jpeg .png .webp` (checked by extension only), max 5 MB. The file is written to `wwwroot/uploads/profile-pictures/{userId}{ext}`, overwriting a previous file with the same extension. The user's `ProfilePicture` is set to the **relative** URL, and the API returns `{ "profilePictureUrl": "/uploads/..." }`. Files are served by `UseStaticFiles()`. The `wwwroot/uploads/` folder is git-ignored, so uploaded files are never committed. (The README claims an absolute URL; the code returns a relative one.)

### 6.3 Workouts (`WorkoutController`, `WorkoutService`, `WorkoutRepository`)

**Create (`POST /workouts/sync`).** Flow:

1. JWT is validated, then FluentValidation runs on the body.
2. The controller reads the user id from the token.
3. `WorkoutService.SyncWorkoutAsync` checks each `exerciseId` exists (one query per exercise, KI-10); a missing one throws `NotFoundException` (404) and **nothing is saved**.
4. It builds the `Workout` → `WorkoutExercise` → `Set` graph (timestamps relabeled as UTC) and saves it.
5. It reloads the workout with exercises and sets and returns `WorkoutResponse`.

"Sync" currently means "create": every call inserts a new workout, so a client retry creates a duplicate (KI-07).

Request validation:

- Workout: `date` required and not in the future; `startTime` required; `endTime` required and after `startTime`; at least one exercise.
- Exercise: `exerciseId` not empty; `order` > 0; at least one set.
- Set: `setNumber` > 0; `reps` > 0; `weight` ≥ 0; `rpe` between 1 and 10 when present; `restSeconds` ≥ 0 when present; `setType` must be a defined enum value.
- Not validated: duplicate exercise ids, duplicate `order` or `setNumber` values, maximum counts, maximum weight or reps.

Example request:

```json
{
  "date": "2026-11-20T00:00:00Z",
  "startTime": "2026-11-20T16:00:00Z",
  "endTime": "2026-11-20T17:10:00Z",
  "notes": "Felt strong today",
  "exercises": [
    {
      "exerciseId": "<guid of an existing exercise>",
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

Response shape (`WorkoutResponse`): `id`, `date`, `startTime`, `endTime`, `durationMinutes`, `notes`, `exercises[]` ordered by `order`, each with `id`, `exerciseId`, `exerciseName`, `order`, and `sets[]` ordered by `setNumber` with `id`, `setNumber`, `reps`, `weight`, `type`, `rpe`, `restSeconds`.

**Read one (`GET /workouts/{id}`).** `WorkoutService.GetWorkoutByIdAsync` returns 404 if missing and 403 if the workout belongs to another user. **The controller action is currently broken** because it binds `id` with `[FromBody]` (KI-05).

**List.** `GetWorkoutsAsync(userId, page, pageSize)` returns `WorkoutListResponse` (`workouts[]` of `WorkoutSummaryResponse` with `totalExercises` and `totalSets`, plus `totalCount`, `page`, `pageSize`, `totalPages`), newest first by `Date`. **No controller endpoint exposes it** (KI-06).

### 6.4 Hydration (`HydrationService`)

`CalculateDailyTargetMl(User user, Workout? todaysWorkout)` = `user.Weight × 35` ml, plus `500 ml × workout hours` when today's workout has a duration. It is not registered in DI, has no interface, and has no controller.

### 6.5 Exercise seeding (`DataSeeder`)

Runs at every startup; skips if any exercise exists. Defines 12 chest exercises with muscle involvement percentages: Barbell Bench Press, Dumbbell Bench Press, Barbell Incline Bench Press, Incline Dumbbell Press, Decline Barbell Bench Press, Cable Chest Fly, Machine Chest Fly, Dumbbell Chest Fly, Low To High Cable Fly, High To Low Cable Fly, Chest Dips, Assisted Chest Dips. Exercise ids are fixed Guids, so they are the same in every database; the ids of the muscle-involvement rows are still random because no client uses them. On an empty database the seeder inserts 12 exercises and 43 muscle-involvement rows, and on later startups it does nothing. There is no endpoint for clients to fetch exercises yet (KI-04).

---

## 7. API reference

| Method | Path                          | Auth   | Body                           | Success                     | Errors                                  |
| ------ | ----------------------------- | ------ | ------------------------------ | --------------------------- | --------------------------------------- |
| POST   | `/api/auth/send-otp`          | none   | `{ email }`                    | 200 `{ message }`           | 400 validation, 409 already registered  |
| POST   | `/api/auth/verify-otp`        | none   | `{ email, otp }`               | 200 `{ message }`           | 400 validation, 401 invalid or expired  |
| POST   | `/api/auth/register`          | none   | `RegisterRequest`              | 200 `AuthResponse`          | 400, 401 email not verified, 409 exists |
| POST   | `/api/auth/login`             | none   | `{ email, password }`          | 200 `AuthResponse`          | 400, 401 invalid credentials            |
| POST   | `/api/profile/upload-picture` | Bearer | multipart `file`               | 200 `{ profilePictureUrl }` | 400 bad file, 401, 404 user             |
| POST   | `/workouts/sync`              | Bearer | `SyncWorkoutRequest`           | 200 `WorkoutResponse`       | 400, 401, 404 unknown exercise          |
| GET    | `/workouts/{id}`              | Bearer | none (broken: binds from body) | 200 `WorkoutResponse`       | 401, 403, 404                           |

`RegisterRequest`: `fullName`, `email`, `password`, `phone?`, `gender?`, `dateOfBirth`, `height`, `weight`, `goal`, `trainingSince`. `AuthResponse`: `userId`, `email`, `token`, `expiration`.

Route prefixes are inconsistent: `api/auth` and `api/profile` use `api/`, workouts do not (KI-13). Decide on one convention before adding more controllers.

---

## 8. Conventions observed in the code

Follow these so new code looks like existing code.

- **Style:** file-scoped namespaces; `async`/`await` with `Async` suffix; constructor injection stored in `private readonly _field`; most `.cs` files start with a UTF-8 BOM, so preserve file encoding to keep diffs small.
- **DTOs:** plain classes with `{ get; set; }` and initializers (`string.Empty`, `new()`), grouped by feature (`DTOs/<Feature>/`). Names: `<Action>Request`, `<Thing>Response`.
- **Validators:** `Validators/<Feature>/<RequestName>Validator.cs`, `AbstractValidator<T>`, every rule has `.WithMessage(...)`. Nested items use `RuleForEach(...).SetValidator(...)`.
- **Services:** interface in `Application/Interfaces`, implementation in `Application/Services`. They throw `NotFoundException`, `ConflictException`, `UnauthorizedException`, `ForbiddenException`, or `ArgumentException`, and never return HTTP results.
- **Repositories:** interface in `Domain/Interfaces`, implementation in `Infrastructure/Repositories`, injected `FormaDbContext`. Repositories expose `SaveChangesAsync()` and services call it (no unit-of-work abstraction). Reads that need children use `Include`/`ThenInclude`.
- **Controllers:** thin; `[ApiController]`, `[Authorize]` on protected controllers; user id from `ClaimTypes.NameIdentifier`; return `Ok(...)`. Ownership checks belong in the service.
- **Entities:** inherit `BaseEntity`; required reference navigations are `= null!`; collections are initialized to `new List<T>()`.
- **EF configuration:** fluent API inside `FormaDbContext.OnModelCreating` (no separate `IEntityTypeConfiguration` classes).
- **Settings:** classes in `Application/Settings`, bound with `Configure<T>(GetSection(...))`, consumed via `IOptions<T>`.
- **Existing file-name typos** (class names are mostly fine): `FormaDbContex.cs`, `IFileStoreageService.cs`, `IOtpSerivce.cs`, `UnauthroizedException.cs`, migration `InitailMigration`. Do not rename these as a side effect of another task.

---

## 9. Task recipes

### 9.1 Add a new endpoint end to end

1. **Domain:** add or change entities/enums; add repository methods to the interface in `Domain/Interfaces`.
2. **Infrastructure:** implement the repository methods; update `FormaDbContext` if the model changed; create a migration (section 3.3).
3. **Application:** add request/response DTOs in `DTOs/<Feature>/`, a validator in `Validators/<Feature>/`, the service interface and implementation.
4. **Api:** add a thin controller action; take the user id from the token; decide the route prefix (KI-13).
5. **Register** new services and repositories in `Program.cs`.
6. **Build** with `dotnet build`, then exercise the endpoint (Scalar UI or the `.http` file).
7. **Update** this file (sections 6 and 7), the README, and remove fixed items from the known issues.

### 9.2 Add configuration or a secret

Add a settings class in `Application/Settings`, bind it in `Program.cs`, put placeholder (empty) values in `appsettings.json`, and set real values with `dotnet user-secrets` or environment variables. Document the key in section 3.2.

### 9.3 Add seed data

Prefer fixed, hard-coded Guids so ids are stable across databases and clients can reference them. Keep each exercise's muscle contributions summing to 100.

---

## 10. Known issues

Ordered by priority. IDs are stable so commits and tasks can reference them.

### High

- **KI-04 No way to list exercises.** `IExerciseRepository.GetAllAsync` exists but no service or controller uses it, so the mobile app cannot discover exercise ids. _Fix:_ add `GET /exercises` (with muscle involvements), ideally filterable by muscle/equipment.
- **KI-05 `GET /workouts/{id}` is broken.** `[FromBody] Guid id` on a GET. _Fix:_ `GetWorkoutById(Guid id)` (route-bound, already constrained by `{id:guid}`).
- **KI-06 Missing `GET /workouts`.** Service and repository are ready. Add the endpoint with `page ≥ 1` and a capped `pageSize` (see KI-16).
- **KI-07 Sync is not idempotent.** Retries (likely on mobile) create duplicates. _Fix:_ accept a client-generated workout id (or idempotency key), and upsert on `(UserId, ClientId)` with a unique index.
- **KI-08 Email is not unique in the database.** Uniqueness is only checked in code, which races under concurrency. _Fix:_ unique index on `Users.Email` (emails are already lowercased by `UserRepository`).

### Medium

- **KI-10 N+1 and weak sync validation.** One query per exercise id; duplicates in the request are not detected; duplicate `order`/`setNumber` values are accepted. _Fix:_ one `WHERE Id IN (...)` query; add validator rules.
- **KI-11 OTP weaknesses.** `Random.Shared` is not cryptographically secure (use `RandomNumberGenerator.GetInt32(100000, 1000000)`; the current range also excludes 999999); no attempt limit or send throttling; the verified flag is not cleared after registration; `/send-otp` reveals whether an email is registered (login is deliberately generic); OTP state is in process memory, so it is lost on restart and not shared across instances (consider Redis).
- **KI-12 Two error shapes, one unmapped exception.** See section 4.2. Unify (e.g. `ProblemDetails` everywhere) and map `UnauthorizedAccessException` or use `UnauthorizedException`.
- **KI-13 Inconsistent route prefix** (`api/...` vs none).
- **KI-14 Time handling.** `SpecifyKind` relabels instead of converting; `TrainingSince` defaults to `DateTime.Now`; the age check uses `DayOfYear`, which is off by a day around leap years.
- **KI-15 Audit fields.** `User.LastLogin` and `BaseEntity.UpdatedAt` are never written. _Fix:_ set `LastLogin` on login; set `UpdatedAt` in a `SaveChanges` override or interceptor.
- **KI-16 List query cost and input checks.** `GetByUserIdAsync` loads all sets just to count them and does not validate `page`/`pageSize`. _Fix:_ project counts with `Select`; validate `page ≥ 1` and `1 ≤ pageSize ≤ 50`.
- **KI-17 Profile pictures.** Relative URL returned (README says absolute); validation is by extension only (also check content type or magic bytes); re-uploading with a different extension leaves an orphan file. _Done in FORMA-7:_ `wwwroot/uploads/` is git-ignored and the committed picture was untracked (it remains in git history).
- **KI-18 Existence leak.** Reading someone else's workout returns 403 rather than 404.

### Low

- **KI-19 Leftovers and dead code.** `Microsoft.EntityFrameworkCore.SqlServer` in `Forma.Infrastructure.csproj` (the app uses Npgsql); `Forma.Api.http` is the weatherforecast template; `SyncWorkoutResponse` is unused; an unused `Org.BouncyCastle` using in `WorkoutController`; `HydrationService` unregistered and unused; unused members in `IWorkoutRepository` (`GetByIdAsync`, `AddWorkoutExerciseAsync`, `GetWorkoutExerciseAsync`, `AddSetAsync`, `GetSetCountAsync`).
- **KI-20 Typos in file and migration names** (section 8).
- **KI-21 README is outdated.** It lists `WorkoutService`, FluentValidation, and API docs as planned (all exist), claims an absolute picture URL and User Secrets usage, and lists five set types (the code has seven).
- **KI-22 Missing project hygiene.** No tests, Dockerfile, CI, CORS policy (needed for Flutter Web), health checks, or rate limiting; `.gitignore` is minimal; `Gender` has only `Male`/`Female`; `FluentValidation.AspNetCore` auto-validation is deprecated upstream (it works, but consider manual validation or endpoint filters later).

### Resolved

- **KI-01 Secrets committed** (FORMA-2). The connection string, JWT secret, and Gmail app password moved to User Secrets; `appsettings.json` has empty placeholders and `Forma.Api.csproj` has a `UserSecretsId`. All three values were rotated. The old values remain in git history but no longer work.
- **KI-02 JWT lifetime misconfigured** (FORMA-3). The config key is now `ExpiryMinutes` (60), matching `JwtSettings`.
- **KI-03 Seeder is a no-op** (FORMA-4). `AddRangeAsync` now receives the exercises, and the 12 exercises use fixed Guids.
- **KI-09 Startup order** (FORMA-6). In Development the app applies pending migrations before seeding. Other environments still need `dotnet ef database update`.

---

## 11. Roadmap (suggested order)

1. **Hygiene:** KI-01, KI-02, KI-03, and KI-09 are done (see Resolved). Remaining: KI-19 cleanup and KI-21 README.
2. **Finish workouts:** `GET /exercises` (KI-04), fix `GET /workouts/{id}` (KI-05), add `GET /workouts` (KI-06), idempotent sync (KI-07); then update and delete workout, and seed the remaining muscle groups (back, legs, shoulders, arms, core).
3. **Hydration:** register `HydrationService` (extract an interface), then `POST /hydration` to log water, `GET /hydration/today` returning target vs consumed using `CalculateDailyTargetMl`.
4. **Nutrition:** food search (`GET /foods?query=`), `POST /meals` with `MealFoodItem`s, `GET /meals?date=`, and a daily macro/micro summary computed from per-100 g values × `QuantityGrams / 100`.
5. **Auth hardening:** refresh tokens, OTP fixes (KI-11), rate limiting, move OTP state to Redis, unique email index (KI-08).
6. **AI coaching (`IAIService`):** declare the interface in `Application`, implement the provider in `Infrastructure`. Inputs: recent workouts, weighted muscle volume (sets × `PercentageContribution`), nutrition and hydration summaries, the user's `Goal`. Guardrails: send no personal identifiers, cap cost per user, cache results, label output as general guidance rather than medical advice.
7. **Platform:** tests (xUnit + `WebApplicationFactory` + a Postgres test container), Dockerfile and `docker-compose` (API + Postgres), GitHub Actions CI (build + test), health checks, structured logging.

---

## 12. Rules for AI tools working on this repository

1. Read this file first, then open the specific files you will change. Verify claims against the code before relying on them.
2. **Work in small, focused steps.** One task per change, with a short explanation of each step. The maintainer prefers going through changes step by step rather than receiving many edits at once.
3. Respect the layering rules in section 2.1. Do not add EF Core or ASP.NET dependencies to `Domain`; do not let controllers touch repositories.
4. Never commit, print, or invent real secrets. Use placeholders and User Secrets.
5. Never edit an existing migration. Add a new one.
6. New request DTOs need a validator; new services need an interface and a DI registration.
7. Do not mass-rename, reformat, or reorder files unrelated to the task; preserve file encoding (UTF-8 with BOM).
8. Take the user id from the JWT, never from the request body, and enforce ownership in services.
9. Always build (`dotnet build`) before declaring a change done. There are no tests yet; if you add some, put them in a separate `tests/` project.
10. Update this file, the README, and the known-issues list when behavior changes.

---

## 13. Glossary

- **RPE:** rate of perceived exertion, 1 to 10 (10 = no repetitions left in reserve).
- **Warm-up set / drop set / superset / failure set:** standard weight-training set types; `Right` and `Left` mark single-limb sets.
- **Pattern A (OTP):** verify the email first, then create the account.
- **Clean Architecture:** dependencies point inward; business rules do not depend on frameworks, databases, or external services.
- **Muscle involvement:** the percentage each muscle contributes to an exercise; the basis for planned muscle-volume analysis.
