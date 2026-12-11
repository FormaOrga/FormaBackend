# Forma.IntegrationTests

Integration tests for the Forma API. They start the **real API** in memory, connect it to a **temporary PostgreSQL database**, and call it over HTTP the same way the mobile app does.

For tests of a single class with fake dependencies, see the unit tests in `tests/Forma.Tests`.

---

## What you need

- .NET 10 SDK
- **Docker Desktop**, open and showing "Engine running". The tests start a PostgreSQL container, so they fail without Docker.
- Internet access the first time, to download the `postgres:17-alpine` image. Later runs use the cached image.

You do **not** need your local PostgreSQL, User Secrets, or a Gmail account for these tests.

---

## How to run

**Visual Studio:** build the solution, open **Test Explorer**, and run the tests in `Forma.IntegrationTests`.

**Command line**, from the repository root:

```bash
dotnet test tests/Forma.IntegrationTests
```

Stop the API first if it is running, because a running app locks the DLLs and the build fails.

Expected result: **11 passed, 1 skipped, 0 failed**. The skipped test is explained below.

---

## How it works

All tests share one `ApiFactory` (a `WebApplicationFactory<Program>`). It does the following:

1. **Starts a throwaway PostgreSQL container** with Testcontainers. The container and its data are deleted when the test run ends.
2. **Overrides the configuration** with in-memory values: the container's connection string, a test-only JWT secret, and dummy email settings. These override `appsettings.json` and User Secrets, so your real database and credentials are never used.
3. **Replaces the email sender** with `FakeEmailSender`. No real email is sent, and the fake keeps the last message per address so tests can read the OTP code.
4. **Lets the real app migrate and seed the database**, the same code that runs in Development. The 12 seeded chest exercises are available to every test.

Tests that use the factory belong to one xUnit collection (`ApiCollection`), so they share the same container and database. Each test creates its own user with a random email, so tests do not interfere with each other.

---

## Files

| File                 | Purpose                                                                                                                                                  |
| -------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `ApiFactory.cs`      | Starts the API and the database container, overrides configuration, swaps in the fake email sender. Also contains `FakeEmailSender` and `ApiCollection`. |
| `AuthApi.cs`         | Helper that runs the full OTP flow (send OTP, verify, register) and returns a token.                                                                     |
| `AuthFlowTests.cs`   | Tests for registration, login, and OTP behavior.                                                                                                         |
| `WorkoutApiTests.cs` | Tests for `POST /api/workouts/sync` and the seeded exercise ids.                                                                                             |

---

## What is tested

**Auth (`AuthFlowTests`)**

- The factory uses the throwaway database, not a real one (safety check)
- Register, then login, returns a token
- Registering without a verified email returns 401
- Login with a wrong password returns 401
- Sending an OTP to an already registered email returns 409

**Workouts (`WorkoutApiTests`)**

- Sync without a token returns 401
- Sync with a valid workout returns 200 with the workout details
- Sync saves the workout in the database for the logged-in user
- Sync with an unknown exercise returns 404 and saves nothing
- Sync with zero reps returns 400
- The seeded exercises keep their fixed ids

### The skipped test

`GetById_ReturnsTheWorkout_ForItsOwner` is marked `Skip` because of a known bug (KI-05 in `Forma.md`): `GET /api/workouts/{id}` reads the id from the request body, so it cannot work. When the bug is fixed, delete the `Skip` argument, and the test becomes the proof of the fix.

---

## Safety check

These tests must never touch your real `forma_db`. The test `Factory_UsesTheThrowawayDatabase_NotTheRealOne` fails if the app is not using the container database.

To check by hand, count your real users before and after a test run. The number must not change:

```sql
SELECT COUNT(*) FROM "Users";
```

---

## Adding a test

1. Use `[Collection(ApiCollection.Name)]` on the test class and take `ApiFactory` in the constructor.
2. Create a client with a base address of `https://localhost`, otherwise `UseHttpsRedirection` redirects the requests.
3. Get a token with `AuthApi.RegisterAsync(...)` and send it as a `Bearer` header.
4. Prefer checking the database directly (`factory.Services.CreateScope()`) when the test is about what was saved.
5. Never use a fixed email address. Use `AuthApi.NewEmail()`.

---

## Troubleshooting

| Problem                                                             | Fix                                                                                                             |
| ------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------- |
| `Docker is either not running or misconfigured`                     | Start Docker Desktop and wait for "Engine running".                                                             |
| Build error: the file is locked by `Forma.Api`                      | Stop the running API, then build again.                                                                         |
| Build error `CS1705` about `Microsoft.EntityFrameworkCore` versions | Add a direct `PackageReference` to this project for the higher version named in the error.                      |
| A test fails with `Exercise ... not found` (404)                    | The seed data is missing or its ids changed. The exercise ids in `DataSeeder.cs` are fixed and must not change. |
| First run is slow                                                   | The PostgreSQL image is being downloaded. Later runs are much faster.                                           |
