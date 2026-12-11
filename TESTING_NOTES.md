# HelpDesk Automated Testing Notes - Comprehensive Guide

## 📋 Table of Contents
1. [Quick Start](#quick-start)
2. [Testing Overview](#testing-overview)
3. [Project Structure](#project-structure)
4. [Configuration & Setup](#configuration--setup)
5. [Base Test Infrastructure](#base-test-infrastructure)
6. [Test Classifications](#test-classifications)
7. [Running Tests](#running-tests)
8. [Debugging Failed Tests](#debugging-failed-tests)
9. [Best Practices](#best-practices)

---

## Quick Start

### Prerequisites
- Application running at `https://localhost:7297`
- Visual Studio 2026 Community Edition (18.10.3)
- .NET 10 SDK

### Three Ways to Run Tests

**1. Visual Studio Test Explorer (GUI)**
```
Ctrl + E, T  →  Build Solution  →  Run All Tests
```

**2. Command Line**
```powershell
dotnet test HelpDesk.Tests/HelpDesk.Tests.csproj
```

**3. Watch Mode (Auto-run on save)**
```powershell
dotnet watch --project HelpDesk.Tests/HelpDesk.Tests.csproj test
```

---

## Testing Overview

The HelpDesk project uses **end-to-end browser testing** via **NUnit + Playwright**.

| Aspect | Value |
|--------|-------|
| **Framework** | .NET 10.0 |
| **Test Framework** | NUnit 4.3.2 |
| **Browser Automation** | Microsoft.Playwright.NUnit 1.65.1 |
| **Test Project** | `HelpDesk.Tests` |
| **Target** | HTTPS application at `https://localhost:7297` |
| **Total Tests** | 20 tests (4 per feature × 5 features) |
| **Test Adapter** | NUnit3TestAdapter 5.0.0 |

### Key Dependencies
```xml
<!-- HelpDesk.Tests.csproj -->
<PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.0" />
<PackageReference Include="NUnit" Version="4.3.2" />
<PackageReference Include="NUnit3TestAdapter" Version="5.0.0" />
<PackageReference Include="Microsoft.Playwright.NUnit" Version="1.65.1" />
<PackageReference Include="coverlet.collector" Version="6.0.4" />
```

---

## Project Structure

```
HelpDesk.Tests/
├── E2E/
│   ├── GlobalUsings.cs                              # Global namespace imports
│   │
│   ├── Pages/                                       # Page Object Model (POM)
│   │   ├── BasePage.cs                              # Base class for all pages
│   │   ├── LoginPage.cs                             # /Account/Login
│   │   ├── RegisterPage.cs                          # /Account/Register
│   │   ├── ProfilePage.cs                           # /Account/Profile
│   │   ├── TicketCreatePage.cs                      # /Tickets/Create
│   │   ├── TicketDetailsPage.cs                     # /Tickets/Details/{id}
│   │   ├── TicketListPage.cs                        # /Tickets
│   │   ├── DashboardPage.cs                         # /Dashboard
│   │   ├── StaffTicketPage.cs                       # /Staff/Tickets/{id}
│   │   ├── AdminUsersPage.cs                        # /AdminUsers/*
│   │   ├── AdminTechniciansPage.cs                  # /AdminTechnicians/*
│   │   └── [Other page objects]
│   │
│   ├── Tests/
│   │   ├── BaseTest.cs                              # Shared base class for all tests
│   │   │                                            # - OneTimeSetUp: Site availability check
│   │   │                                            # - SetUp: Page object initialization
│   │   │                                            # - TearDown: Cleanup extra contexts
│   │   │                                            # - Helpers: Login, register, multi-window scenarios
│   │   │
│   │   └── TestPlan/                                # Feature-based test fixtures
│   │       ├── F01_AuthenticationTests.cs           # Tests TC-01 to TC-04
│   │       ├── F02_TicketSubmissionTests.cs         # Tests TC-05 to TC-08
│   │       ├── F03_RequesterTicketManagementTests.cs # Tests TC-09 to TC-12
│   │       ├── F04_TechnicianTicketHandlingTests.cs # Tests TC-13 to TC-16
│   │       └── F05_AdminUserManagementTests.cs      # Tests TC-17 to TC-20
│   │
│   └── Utils/
│       ├── TestConfig.cs                            # Configuration & constants
│       │                                            # - BaseUrl, timeouts
│       │                                            # - Pre-seeded user accounts
│       │                                            # - Password constants
│       │
│       └── TestData.cs                              # Utilities for unique test data
│                                                    # - Token() generator
│                                                    # - UniqueTitle(), UniqueEmail()
│
└── TestResults/                                     # Test execution reports
	├── testplan-results.trx
	├── testplan-results-20.trx
	├── testplan-results-20-final.trx
	├── testplan-results-repeat.trx
	└── [Other TRX result files]
```

---

## Configuration & Setup

### TestConfig.cs
Central configuration containing environment variables, URLs, timeouts, and pre-seeded accounts.

```csharp
public static class TestConfig
{
	// Base URL (https://localhost:7297 is default)
	// Override via environment variable: $env:BASE_URL = "https://new-url"
	public static string BaseUrl => 
		Environment.GetEnvironmentVariable("BASE_URL") ?? "https://localhost:7297";

	// Network timeout for all browser operations
	public static int DefaultTimeout => 30_000;   // 30 seconds

	// Password Constants
	public const string DemoPassword = "Demo@12345";      // For pre-seeded accounts
	public const string NewUserPassword = "Reg@12345!";   // For newly registered users
	public const string TempPassword = "Temp@12345";      // For newly created admin users

	// Pre-Seeded Test Accounts (must exist in test database)
	public const string EmployeeEmail = "employee@helpdesk.com";
	public const string Employee2Email = "emp2@helpdesk.local";
	public const string TechnicianEmail = "technician@helpdesk.com";
	public const string AdminEmail = "admin@helpdesk.com";
	public const string TechnicianName = "John Doe";
}
```

**How These Accounts Work:**
- Pre-seeded during database initialization (DbSeeder.cs)
- Use DemoPassword = "Demo@12345"
- Used for setup phases of tests (baseline scenarios)
- Multiple tests can use same account (stateless operations)

### TestData.cs
Utilities to generate unique test data (prevents collisions across test runs):

```csharp
public static class TestData
{
	// Generate 8-character random token from GUID
	public static string Token(int length = 8) => Guid.NewGuid().ToString("N")[..length];

	// Generate unique ticket titles
	// Example: UniqueTitle("Printer jam") → "Printer jam 3c8d5e1a"
	public static string UniqueTitle(string prefix) => $"{prefix} {Token()}";

	// Generate unique email addresses
	// Example: UniqueEmail("register") → "register.3c8d5e1a@helpdesk.local"
	public static string UniqueEmail(string prefix) => $"{prefix}.{Token()}@helpdesk.local";
}
```

---

## Base Test Infrastructure

### BaseTest.cs
Abstract base class inherited by all test fixtures. Extends Playwright's `PageTest`.

#### **Test Lifecycle**

```csharp
public abstract class BaseTest : PageTest
{
	// ============ LIFECYCLE METHODS ============

	[OneTimeSetUp]  // Runs ONCE per test fixture
	public async Task EnsureSiteIsRunning()
	{
		// Verify application is reachable at TestConfig.BaseUrl
		// Throws if site is unreachable (prevents entire test run)
	}

	[SetUp]         // Runs BEFORE each individual test
	public void InitPages()
	{
		// Create all Page Object instances
		LoginPage = new LoginPage(Page);
		RegisterPage = new RegisterPage(Page);
		TicketCreatePage = new TicketCreatePage(Page);
		TicketDetailsPage = new TicketDetailsPage(Page);
		TicketListPage = new TicketListPage(Page);
		DashboardPage = new DashboardPage(Page);
		StaffTicketPage = new StaffTicketPage(Page);
		// Each page has: SetDefaultTimeout(TestConfig.DefaultTimeout)
	}

	[TearDown]      // Runs AFTER each individual test
	public async Task CloseExtraContexts()
	{
		// Close any extra browser windows created during test
		// (multi-window scenarios: employee + technician + admin, etc.)
		foreach (var context in _extraContexts) 
			await context.CloseAsync();
		_extraContexts.Clear();
	}

	// Page is automatically created and closed by PageTest base class
}
```

**Flow Diagram:**
```
[OneTimeSetUp] EnsureSiteIsRunning()  ← Runs once
	↓
[SetUp] InitPages()  ← Runs before EACH test
	↓
Test Method Executes
	↓
[TearDown] CloseExtraContexts()  ← Runs after EACH test
	↓
[OneTimeTearDown]  ← Automatic cleanup (browser.CloseAsync)
```

#### **Page Object Properties**
```csharp
protected LoginPage LoginPage                   // /Account/Login page
protected RegisterPage RegisterPage             // /Account/Register page
protected TicketCreatePage TicketCreatePage     // /Tickets/Create page
protected TicketDetailsPage TicketDetailsPage   // /Tickets/Details/{id} page
protected TicketListPage TicketListPage         // /Tickets page
protected DashboardPage DashboardPage           // /Dashboard page
protected StaffTicketPage StaffTicketPage       // /Staff/Tickets/{id} page
```

#### **Multi-Window Testing Methods**

**1. Create new browser window (not logged in)**
```csharp
protected async Task<IPage> NewWindowAsync()
{
	var context = await Browser.NewContextAsync(new() { IgnoreHTTPSErrors = true });
	_extraContexts.Add(context);  // Track for cleanup
	return await context.NewPageAsync();
}

// Usage: Simulate second user
var emp2Window = await NewWindowAsync();
var emp2Login = new LoginPage(emp2Window);
await emp2Login.LoginAsync(TestConfig.Employee2Email, TestConfig.DemoPassword);
```

**2. Open new logged-in window and verify success**
```csharp
protected async Task<IPage> OpenLoggedInPageAsync(string email, string password = TestConfig.DemoPassword)
{
	var page = await NewWindowAsync();
	var login = new LoginPage(page);
	await login.NavigateAndLoginAsync(email, password);
	await Expect(login.LogoutButton).ToBeVisibleAsync();  // Verify success
	return page;
}

// Usage: Most common way to open multi-window tests
var techWindow = await OpenLoggedInPageAsync(TestConfig.TechnicianEmail);
var staff = new StaffTicketPage(techWindow);
await staff.NavigateAsync(ticketId);
await staff.ClaimAsync();
```

**3. Attempt login without expecting success**
```csharp
protected async Task<IPage> OpenLoginAttemptPageAsync(string email, string password)
{
	var page = await NewWindowAsync();
	await new LoginPage(page).NavigateAndLoginAsync(email, password);
	return page;  // May be on login error page or access denied
}

// Usage: Test deactivated accounts, lockouts
var page = await OpenLoginAttemptPageAsync("inactive@helpdesk.com", "password");
await Expect(page).ToHaveURLAsync(new Regex("/Account/Login"));
```

#### **Main Page Login Methods**

```csharp
// Method 1: Navigate and login (uses main Page)
protected Task LoginAsync(string email, string password = TestConfig.DemoPassword) =>
	LoginPage.NavigateAndLoginAsync(email, password);

// Method 2: Navigate, login, and wait for logout button
protected async Task LoginAndWaitAsync(string email, string password = TestConfig.DemoPassword)
{
	await LoginAsync(email, password);
	await Expect(LoginPage.LogoutButton).ToBeVisibleAsync();  // Confirms login succeeded
}

// Usage in test:
[Test]
public async Task MyTest()
{
	await LoginAndWaitAsync(TestConfig.EmployeeEmail);  // ← Recommended
	// Now you can proceed knowing login succeeded
	await TicketListPage.NavigateAsync();
}
```

#### **Common Test Helpers**

**Helper 1: Register New Employee**
```csharp
protected async Task<string> RegisterNewEmployeeAsync(IPage page)
{
	var register = new RegisterPage(page);
	var email = await register.RegisterNewAsync();  // Generates unique email

	// Verify redirect to login with success message
	await Assertions.Expect(page).ToHaveURLAsync(new Regex("/Account/Login"));

	// Log in with new account
	var login = new LoginPage(page);
	await login.LoginAsync(email, TestConfig.NewUserPassword);
	await Assertions.Expect(login.LogoutButton).ToBeVisibleAsync();

	return email;  // Return email for further use
}

// Usage:
var newEmail = await RegisterNewEmployeeAsync(Page);
// Now you can use newEmail for ticket submission, etc.
```

**Helper 2: Submit Ticket (Shorthand)**
```csharp
protected static Task<int> SubmitTicketAsync(
	IPage page, string title, string category = "Hardware", string priority = "Medium")
{
	return new TicketCreatePage(page).SubmitAsync(title, category, priority);
}

// Usage:
var ticketId = await SubmitTicketAsync(Page, "Printer jam", "Hardware", "Medium");
```

**Helper 3: Claim Ticket as Technician (Complete Flow)**
```csharp
protected async Task<IPage> ClaimTicketAsTechAsync(int ticketId)
{
	// Step 1: Technician opens new window and logs in
	var tech = await OpenLoggedInPageAsync(TestConfig.TechnicianEmail);

	// Step 2: Navigate to ticket
	var staff = new StaffTicketPage(tech);
	await staff.NavigateAsync(ticketId);

	// Step 3: Claim it
	await staff.ClaimAsync();

	// Step 4: Verify status changed
	await Expect(staff.Status).ToHaveTextAsync("In Progress");

	return tech;  // Return page ready for next actions
}

// Usage:
var techWindow = await ClaimTicketAsTechAsync(ticketId);
// Now technician window is ready to perform next action
```

**Helper 4: Resolve Ticket as Technician**
```csharp
protected async Task ResolveTicketAsTechAsync(
	IPage tech, 
	string description, 
	string? rootCause = null, 
	string? steps = null)
{
	var staff = new StaffTicketPage(tech);
	await staff.ResolveAsync(description, rootCause, steps);
	await Expect(staff.Status).ToHaveTextAsync("Resolved");
}

// Usage:
await ResolveTicketAsTechAsync(techWindow, "Updated drivers", "Outdated GPU drivers", "Downloaded latest drivers");
```

**Helper 5: Create User via Admin Form**
```csharp
protected async Task CreateUserAsync(
	IPage admin, 
	string email, 
	string role = "Employee",
	string department = "Sales", 
	string? fullName = null)
{
	var users = new AdminUsersPage(admin);
	await users.CreateAsync(email, role, department, fullName);
	await Expect(users.SuccessMessage).ToContainTextAsync("was created");
}

// Usage: (admin window must be pre-logged-in)
var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
await CreateUserAsync(admin, "newuser@helpdesk.local", "Employee", "IT");
```

#### **Utility Methods**

```csharp
// Generate unique test data
protected static string UniqueTitle(string prefix) => TestData.UniqueTitle(prefix);
protected static string UniqueEmail(string prefix) => TestData.UniqueEmail(prefix);

// Example outputs:
// UniqueTitle("Printer") → "Printer 3c8d5e1a"
// UniqueEmail("register") → "register.3c8d5e1a@helpdesk.local"
```

---

## Page Object Model (POM)

### BasePage.cs
Parent class for all page objects. Encapsulates IPage and common locators.

```csharp
public abstract class BasePage
{
	protected readonly IPage Page;

	protected BasePage(IPage page)
	{
		Page = page;
		Page.SetDefaultTimeout(TestConfig.DefaultTimeout);  // 30 seconds
	}

	// ===== Shared Locators (every page has these) =====
	public ILocator LogoutButton => 
		Page.GetByRole(AriaRole.Button, new() { Name = "Log out" });

	public ILocator SuccessMessage => Page.Locator("#status-success");
	public ILocator ErrorMessage => Page.Locator("#status-error");

	public string CurrentUrl => Page.Url;

	// ===== Shared Navigation Helper =====
	protected Task<IResponse?> GotoAsync(string path) =>
		Page.GotoAsync($"{TestConfig.BaseUrl}{path}");
}
```

**Key Design Principles:**
- Locators are PROPERTIES using `=>` (lazy evaluation - recreated each access)
- Timeout applies to ALL element interactions (30 seconds default)
- Relative paths automatically prepend BaseUrl

### LoginPage.cs Example
**URL**: `/Account/Login`

```csharp
public class LoginPage : BasePage
{
	public LoginPage(IPage page) : base(page) { }

	// ===== Private Locators (implementation details) =====
	private ILocator EmailInput => 
		Page.GetByLabel("Email Address", new() { Exact = true });

	private ILocator PasswordInput => 
		Page.GetByLabel("Password", new() { Exact = true });

	private ILocator LoginButton => 
		Page.GetByRole(AriaRole.Button, new() { Name = "Log in", Exact = true });

	// ===== Public Locators (for assertions) =====
	public ILocator ValidationSummary => Page.Locator(".validation-summary-errors");

	public ILocator FormHeading => 
		Page.GetByRole(AriaRole.Heading, new() { Name = "Log in to the Help Desk", Exact = true });

	public ILocator ShowPasswordButton => 
		Page.GetByRole(AriaRole.Button, new() { Name = "Show password" });

	public ILocator EmailError => 
		Page.GetByText("Email address is required.", new() { Exact = true });

	public ILocator PasswordError => 
		Page.GetByText("Password is required.", new() { Exact = true });

	public ILocator FailedLoginMessage => 
		Page.GetByText("Invalid email or password, or the account is inactive.", 
			new() { Exact = true });

	public ILocator LockoutMessage => 
		Page.GetByText("Too many failed attempts. Please try again in a few minutes.", 
			new() { Exact = true });

	// ===== Public Methods (actions) =====
	public Task NavigateAsync(string? returnUrl = null) =>
		GotoAsync(returnUrl is null ? "/Account/Login" : $"/Account/Login?ReturnUrl={returnUrl}");

	public async Task FillAsync(string email, string password)
	{
		await EmailInput.FillAsync(email);
		await PasswordInput.FillAsync(password);
	}

	public Task SubmitAsync() => LoginButton.ClickAsync();

	public async Task LoginAsync(string email, string password)
	{
		await FillAsync(email, password);
		await SubmitAsync();
	}

	public async Task NavigateAndLoginAsync(string email, string password)
	{
		await NavigateAsync();
		await LoginAsync(email, password);
	}
}
```

**Locator Method Legend:**
- `Page.GetByRole()` - Find by accessible role (button, heading, etc.)
- `Page.GetByLabel()` - Find form input by label text
- `Page.GetByText()` - Find element by visible text
- `Page.Locator()` - Find by CSS selector or XPath

---

## Test Classifications

### Feature-Based Organization

All 20 tests are grouped into 5 feature areas, each with 4 test cases.

#### **F01_AuthenticationTests.cs** (Category: F-01)

| Test ID | Test Name | Description |
|---------|-----------|-------------|
| TC-01 | TC01_Register_WithValidDetails_CreatesEmployeeAndSignsIn | User registration with valid details |
| TC-02 | TC02_Login_WithValidCredentials_ShowsEmployeeDashboard | Employee login success |
| TC-03 | TC03_Login_WithInvalidCredentials_ShowsGenericError | Invalid credentials rejection |
| TC-04 | TC04_Login_WithInactiveAccount_IsRejected | Inactive account rejection |

**Example: TC-01 Registration Test**
```csharp
[Test]
[Description("TC-01: Register with valid details and redirect to login.")]
public async Task TC01_Register_WithValidDetails_CreatesEmployeeAndSignsIn()
{
	// ===== SETUP: Generate Unique Data =====
	var token = TestData.Token();              // "3c8d5e1a"
	var fullName = $"QA Tester {token}";       // "QA Tester 3c8d5e1a"
	var email = $"reg.{token}@helpdesk.local"; // "reg.3c8d5e1a@helpdesk.local"

	// ===== STEP 1: Register =====
	await RegisterPage.NavigateAsync();        // Go to /Account/Register
	await RegisterPage.FillAsync(fullName, email, "Sales", "Abcd@123", "Abcd@123");
	await RegisterPage.SubmitAsync();

	// ===== STEP 2: Verify Redirect & Message =====
	await Expect(Page).ToHaveURLAsync(new Regex("/Account/Login"));
	await Expect(RegisterPage.LogoutButton).ToBeHiddenAsync();
	await Expect(Page.Locator("#status-success")).ToContainTextAsync(
		"Your account was created successfully. Please log in.");

	// ===== STEP 3: Login with New Account =====
	await LoginPage.LoginAsync(email, "Abcd@123");
	await Expect(LoginPage.LogoutButton).ToBeVisibleAsync();

	// ===== STEP 4: Verify Profile =====
	var profile = new ProfilePage(Page);
	await profile.NavigateAsync();
	await profile.AssertProfileAsync(fullName, email, "Sales");
}
```

**Key Assertions:**
- URL matches regex pattern
- Success message text
- Logout button visibility
- Profile data correctness

#### **F02_TicketSubmissionTests.cs** (Category: F-02)

| Test ID | Test Name | Description |
|---------|-----------|-------------|
| TC-05 | TC05_Submit_WithValidDetails_CreatesNewTicket | Submit valid ticket |
| TC-06 | TC06_Submit_WithoutTitle_IsRejected | Reject missing title |
| TC-07 | TC07_Submit_WithoutCategory_IsRejected | Reject missing category |
| TC-08 | TC08_Ticket_IsPrivateToItsRequester | Ticket privacy checks |

**Example: TC-05 Ticket Submission**
```csharp
[Test]
[Description("TC-05: Submit a ticket with valid details.")]
public async Task TC05_Submit_WithValidDetails_CreatesNewTicket()
{
	// ===== SETUP: Login =====
	await LoginAndWaitAsync(TestConfig.EmployeeEmail);
	var title = UniqueTitle("Printer jam");  // "Printer jam 3c8d5e1a"

	// ===== ACT: Create Ticket =====
	await TicketCreatePage.NavigateAsync();
	await TicketCreatePage.FillAsync(
		title, 
		"Hardware",         // Category
		"Medium",           // Priority
		"The printer on floor 2 jams on every page.");  // Description
	await TicketCreatePage.ClickSubmitAsync();

	// ===== ASSERT: Verify Success =====
	await Expect(Page).ToHaveURLAsync(new Regex(@"/Tickets/Details/\d+"));
	await Expect(TicketDetailsPage.Status).ToHaveTextAsync("New");
}
```

**Key Assertions:**
- Redirect to details page (URL matches pattern)
- Ticket status is "New"
- Ticket ID is extracted from URL (`\d+`)

**Example: TC-08 Ticket Privacy (Multi-Window)**
```csharp
[Test]
[Description("TC-08: Ticket is private to its requester.")]
public async Task TC08_Ticket_IsPrivateToItsRequester()
{
	// ===== SETUP: Employee 1 Creates Ticket =====
	await LoginAndWaitAsync(TestConfig.EmployeeEmail);
	var id = await TicketCreatePage.SubmitAsync(
		UniqueTitle("Private ticket"), 
		"Hardware", 
		"Medium");

	// ===== ACT: Employee 2 Tries to View =====
	var emp2 = await OpenLoggedInPageAsync(TestConfig.Employee2Email);
	await new TicketDetailsPage(emp2).NavigateAsync(id);

	// ===== ASSERT: Access Denied =====
	await Expect(emp2).ToHaveURLAsync(new Regex("/Account/AccessDenied"));
}
```

**Multi-Window Key Points:**
- `OpenLoggedInPageAsync()` creates new browser context
- Two simultaneous logins in one test
- Automatic cleanup in `[TearDown]`

#### **F03_RequesterTicketManagementTests.cs** (Category: F-03)

| Test ID | Test Name | Description |
|---------|-----------|-------------|
| TC-09 | TC09_Edit_NewTicket_SavesChanges | Edit and save ticket |
| TC-10 | TC10_Cancel_NewTicket_SetsStatusCancelled | Cancel new ticket |
| TC-11 | TC11_Comment_OnOpenTicket_AppearsInTimeline | Add comment |
| TC-12 | TC12_Comment_OnResolvedTicket_RejectedWithError | Cannot comment on resolved |

**Example: TC-09 Edit Ticket**
```csharp
[Test]
[Description("TC-09: Edit a new ticket and save the changes.")]
public async Task TC09_Edit_NewTicket_SavesChanges()
{
	// ===== SETUP: Create Ticket =====
	await LoginAndWaitAsync(TestConfig.EmployeeEmail);
	var originalTitle = UniqueTitle("Editable ticket");
	var id = await TicketCreatePage.SubmitAsync(
		originalTitle, "Hardware", "Medium", "Original description.");

	// ===== ACT: Edit =====
	await TicketDetailsPage.NavigateAsync(id);
	await TicketDetailsPage.OpenEditAsync(id);
	var newTitle = UniqueTitle("Updated title");
	await TicketDetailsPage.SaveEditAsync(newTitle, "Updated description.");

	// ===== ASSERT: Changes Persisted =====
	await Expect(TicketDetailsPage.Title).ToHaveTextAsync(newTitle);
	await Expect(TicketDetailsPage.Description).ToHaveTextAsync("Updated description.");
}
```

**State Transitions:**
- `New` → `Cancelled` (terminal)
- `New` → `Waiting for User`
- `New` → `In Progress`

#### **F04_TechnicianTicketHandlingTests.cs** (Category: F-04)

| Test ID | Test Name | Description |
|---------|-----------|-------------|
| TC-13 | TC13_Claim_NewTicket_SetsInProgressAndAssigns | Claim from queue |
| TC-14 | TC14_SetWaitingForUser_ShowsExplanationToRequester | Mark waiting + message |
| TC-15 | TC15_Resolve_WithValidDetails_SetsResolvedAndShowsResolution | Resolve ticket |
| TC-16 | TC16_UpdateResolution_WithNewDetails_SavesChanges | Edit resolution |

**Example: TC-13 Claim Ticket (Multi-Window: Employee + Technician)**
```csharp
[Test]
[Description("TC-13: Claim a new ticket and assign it to the technician.")]
public async Task TC13_Claim_NewTicket_SetsInProgressAndAssigns()
{
	// ===== SETUP: Employee Creates Ticket =====
	await LoginAndWaitAsync(TestConfig.EmployeeEmail);
	var title = UniqueTitle("Claim queue");
	var id = await SubmitTicketAsync(Page, title);

	// ===== ACT: Technician Claims in New Window =====
	var tech = await OpenLoggedInPageAsync(TestConfig.TechnicianEmail);
	var staff = new StaffTicketPage(tech);
	await staff.NavigateAsync(id);
	await staff.ClaimAsync();

	// ===== ASSERT: Status & Assignment =====
	await Expect(staff.Status).ToHaveTextAsync("In Progress");
	await Expect(staff.AssignedTo).ToHaveTextAsync(TestConfig.TechnicianName);
}
```

**State Transitions:**
- `New` → `In Progress` (assigned to technician)
- `In Progress` → `Waiting for User` (with explanation message)
- `In Progress` → `Resolved` (with description + root cause + steps)

#### **F05_AdminUserManagementTests.cs** (Category: F-05)

| Test ID | Test Name | Description |
|---------|-----------|-------------|
| TC-17 | TC17_CreateUser_WithValidDetails_CreatesAccountThatCanLogIn | Create employee user |
| TC-18 | TC18_DeactivateUser_EndsActiveSessionImmediately | Deactivate + force logoff |
| TC-19 | TC19_ResetPassword_NewPasswordWorks_OldPasswordFails | Reset password |
| TC-20 | TC20_EditUser_WithValidDetails_UpdatesProfile | Edit user details |

**Example: TC-17 Create User (Admin Window)**
```csharp
[Test]
[Description("TC-17: Create an employee account that can log in.")]
public async Task TC17_CreateUser_WithValidDetails_CreatesAccountThatCanLogIn()
{
	// ===== SETUP: Generate Unique Account Data =====
	var token = TestData.Token();
	var fullName = $"QA User {token}";
	var email = $"qa.{token}@helpdesk.local";

	// ===== ACT: Admin Creates User =====
	var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
	var users = new AdminUsersPage(admin);
	await users.CreateAsync(email, "Employee", "Sales", fullName);

	// ===== ASSERT: User Created =====
	await users.NavigateAsync(email);
	await users.AssertUserRowAsync(email, "Employee", "Active");

	// ===== VERIFY: Can Login =====
	var employee = await OpenLoggedInPageAsync(email, TestConfig.TempPassword);
	await Expect(new LoginPage(employee).LogoutButton).ToBeVisibleAsync();
}
```

**Admin Operations:**
- Create user (temp password)
- Edit user details
- Deactivate user (forces logout)
- Reset password

---

## Running Tests

### **Option 1: Visual Studio Test Explorer (GUI)**

**Steps:**
```
1. Ctrl + E, T             → Open Test Explorer
2. Build Solution (Ctrl+Shift+B)
3. Wait for test discovery → "20 tests found"
4. Right-click test → "Run"  (or Ctrl+R, L)
5. View results in Test Results window
```

**Filter by Category:**
```
Test Explorer → <search box> → Type: "category:F-01"
  Filters to show only F-01 tests
  Press Enter to run all filtered tests
```

**Debug a Test:**
```
Right-click test → "Debug Selected Tests" (or Ctrl+R, Ctrl+T)
  Sets breakpoints, steps through code
```

### **Option 2: Command Line (PowerShell)**

**Run all tests:**
```powershell
dotnet test HelpDesk.Tests/HelpDesk.Tests.csproj
```

**Run tests by category:**
```powershell
# Run all F-01 tests
dotnet test HelpDesk.Tests/HelpDesk.Tests.csproj --filter Category=F-01

# Run all F-02 tests
dotnet test HelpDesk.Tests/HelpDesk.Tests.csproj --filter Category=F-02
```

**Run specific test:**
```powershell
# Run TC-01 specifically
dotnet test HelpDesk.Tests/HelpDesk.Tests.csproj `
  --filter FullyQualifiedName~TC01_Register_WithValidDetails_CreatesEmployeeAndSignsIn
```

**Generate test results XML (TRX):**
```powershell
dotnet test HelpDesk.Tests/HelpDesk.Tests.csproj `
  --logger "trx;LogFileName=testplan-results-custom.trx"
```

**Run with verbose output:**
```powershell
dotnet test HelpDesk.Tests/HelpDesk.Tests.csproj --verbosity detailed
```

### **Option 3: Watch Mode (Auto-run on Code Changes)**

**Terminal 1: Watch and auto-run tests**
```powershell
dotnet watch --project HelpDesk.Tests/HelpDesk.Tests.csproj test
  Watches for file changes and automatically runs tests
  Press 's' to run specific test
  Press 'q' to quit
```

**Terminal 2: Continue editing code**
```powershell
# Edit test code or application code
# Save file → Terminal 1 automatically runs affected tests
```

### **Test Prerequisites**

Before running ANY tests:

**1. Start the Application**
```
Visual Studio → HelpDesk (set as startup project) → Ctrl+F5
  Waits for: "https://localhost:7297" to open in browser
		   OR Output window shows "listening on https://localhost:7297"

Application must be running BEFORE tests start!
```

**2. Verify Database Seeding**
```
HelpDesk.Data.DbSeeder runs on application startup and creates:
  - employee@helpdesk.com (Employee role) - password: Demo@12345
  - technician@helpdesk.com (Technician role) - password: Demo@12345
  - admin@helpdesk.com (Admin role) - password: Demo@12345
  - emp2@helpdesk.local (Employee role) - password: Demo@12345
```

**3. Override BASE_URL for Non-Local Environments**
```powershell
# Local (default)
dotnet test

# Staging
$env:BASE_URL = "https://helpdesk-staging.azurewebsites.net"
dotnet test

# Production (careful!)
$env:BASE_URL = "https://helpdesk-prod.azurewebsites.net"
dotnet test
```

---

## Debugging Failed Tests

### **Step 1: Identify the Failure**

**In Test Explorer:**
```
Right-click test → "Show Test Result Details"
  Shows: Test name, duration, error message, stack trace
```

**In Output Window:**
```
Test Output → Scroll to bottom for error message
  Example: "TimeoutException: Timeout while waiting for element"
```

### **Step 2: Run Test in Debug Mode**

```
Test Explorer → Right-click test → "Debug Selected Tests"
  → Sets breakpoint on test method entry
  → Press F10 (step over) or F11 (step into)
  → View variables in Locals/Watch windows
```

### **Step 3: Inspect Browser with Playwright Inspector**

```powershell
# Run test with Playwright debugging enabled
$env:PLAYWRIGHT_BROWSER_DEBUG="chromium"
dotnet test HelpDesk.Tests/HelpDesk.Tests.csproj `
  --filter FullyQualifiedName~TC05_Submit_WithValidDetails_CreatesNewTicket

# Browser launches with Inspector UI:
#   - Red outline shows element being inspected
#   - Console logs network/JS errors
#   - Step through Playwright actions
```

### **Common Issues & Solutions**

| Issue | Cause | Debug Approach |
|-------|-------|-----------------|
| **"Cannot reach the site"** | App not running | Start HelpDesk: Ctrl+F5; check listening port |
| **Element not found** (Timeout) | Wrong locator | Use Playwright Inspector; check HTML |
| **Validation error appears** | Form data invalid | Check TestConfig passwords; verify field formats |
| **Stale element** | DOM changed during test | Locators are lazy (OK); avoid storing refs |
| **Flaky test** (passes/fails randomly) | Race condition | Add explicit wait: `await Expect(...).ToBeVisibleAsync()` |
| **Multi-window chaos** | Context not cleaned up | Verify `[TearDown]` runs; check _extraContexts |

### **Step 4: Common Fixes**

**Fix 1: Increase Timeout for Slow Actions**
```csharp
// Use specific timeout for navigation
await Page.GotoAsync(url, new() { Timeout = 60_000 });  // 60 seconds

// Or set for specific element check
await Expect(element).ToBeVisibleAsync(new() { Timeout = 60_000 });
```

**Fix 2: Add Explicit Waits**
```csharp
// Wait for element before interacting
await Expect(element).ToBeVisibleAsync();
await element.ClickAsync();

// Add delay if needed (use sparingly)
await Task.Delay(1000);  // 1 second
```

**Fix 3:Fix Locator Issues**
```csharp
// ✅ Good: By accessible role (most reliable)
Page.GetByRole(AriaRole.Button, new() { Name = "Submit" })

// ✅ Good: By label (for form inputs)
Page.GetByLabel("Email", new() { Exact = true })

// ✅ OK: By text
Page.GetByText("Error message", new() { Exact = true })

// ❌ Avoid: Pure CSS/XPath (brittle)
Page.Locator("body > div.container > form > button")
```

**Fix 4: Handle Flaky Deactivation Tests**
```csharp
// Add delay for server-side effects to process
await Task.Delay(1000);

// Then attempt to access protected resource
await page.GotoAsync($"{TestConfig.BaseUrl}/Tickets");

// Verify redirect to login
await Expect(page).ToHaveURLAsync(new Regex("Account/Login"));
```

---

## Best Practices

### **1. Use Descriptive Test Names**
```csharp
// ✅ Good: Tells you what's being tested
public async Task TC01_Register_WithValidDetails_CreatesEmployeeAndSignsIn()

// ❌ Poor: Vague
public async Task TestUserRegistration()

// ❌ Poor: Too long
public async Task TestThatAUserCanRegisterWithValidDetailsAndThenLoginWithThoseDetailsAndViewTheirProfilePage()
```

Pattern: `TC##_Action_WithCondition_ExpectedResult`

### **2. Follow AAA (Arrange-Act-Assert)**
```csharp
[Test]
public async Task TC05_Submit_WithValidDetails_CreatesNewTicket()
{
	// ===== ARRANGE =====
	await LoginAndWaitAsync(TestConfig.EmployeeEmail);
	var title = UniqueTitle("Printer jam");

	// ===== ACT =====
	await TicketCreatePage.NavigateAsync();
	await TicketCreatePage.FillAsync(title, "Hardware", "Medium", "Description");
	await TicketCreatePage.ClickSubmitAsync();

	// ===== ASSERT =====
	await Expect(Page).ToHaveURLAsync(new Regex(@"/Tickets/Details/\d+"));
	await Expect(TicketDetailsPage.Status).ToHaveTextAsync("New");
}
```

### **3. Use Shared Helpers**
```csharp
// ✅ Leverages BaseTest helpers
var tech = await OpenLoggedInPageAsync(TestConfig.TechnicianEmail);

// ❌ Reinvents login logic
var techWindow = await Browser.NewContextAsync(...);
var techPage = await techWindow.NewPageAsync(...);
await new LoginPage(techPage).NavigateAndLoginAsync(...);
```

### **4. Generate Unique Data**
```csharp
// ✅ Passes every time
var email = UniqueEmail("register");

// ❌ Fails on second run (email already exists)
var email = "test@helpdesk.local";
```

### **5. Comment Complex Multi-Window Scenarios**
```csharp
// ===== SETUP: Employee Creates Ticket =====
await LoginAndWaitAsync(TestConfig.EmployeeEmail);
var id = await TicketCreatePage.SubmitAsync(...);

// ===== ACT: Technician Claims in New Window =====
var tech = await OpenLoggedInPageAsync(TestConfig.TechnicianEmail);
var staff = new StaffTicketPage(tech);
await staff.NavigateAsync(id);

// [Clear intent of multi-window coordination]
```

### **6. Use Exact Text Matching for Stability**
```csharp
// ✅ Exact (stable)
Page.GetByRole(AriaRole.Button, new() { Name = "Log in", Exact = true })

// ⚠️ Partial (matches " Log in " from other buttons)
Page.GetByRole(AriaRole.Button, new() { Name = "Log in" })
```

### **7. Test Independent Scenarios**
```csharp
// Each test should be runnable in isolation
// Don't rely on test execution order
// Use unique data to avoid cross-test collisions

[Test]
public async Task TC09_Edit_NewTicket_SavesChanges()
{
	// Create ticket in this test (don't assume TC-05 ran first)
	var id = await TicketCreatePage.SubmitAsync(...);

	// Then edit it
	await TicketDetailsPage.OpenEditAsync(id);
}
```

---

## Summary of Key Concepts

### **Test Inheritance Chain**
```
Microsoft.Playwright.NUnit.PlaywrightTest
	↓ (async browser setup)
Microsoft.Playwright.NUnit.PageTest
	↓ (async page per test)
HelpDesk.Tests.E2E.Tests.BaseTest
	↓ (site availability check, page objects)
F01_AuthenticationTests, F02_TicketSubmissionTests, ... (20 tests)
```

### **NUnit Attributes Used**
```csharp
[TestFixture]              // Marks class as test container
[Test]                     // Marks async method as test
[Description("...")]       // Test documentation
[Category("F-01")]         // For filtering (feature area)
[OneTimeSetUp]             // Runs once per fixture
[SetUp]                    // Runs before each test
[TearDown]                 // Runs after each test
[OneTimeTearDown]          // Runs once after fixture
```

### **Playwright Assertion Patterns**
```csharp
await Expect(element).ToBeVisibleAsync();      // Element exists and visible
await Expect(element).ToBeHiddenAsync();       // Element hidden or absent
await Expect(page).ToHaveURLAsync(...);        // URL matches pattern
await Expect(element).ToHaveTextAsync(...);    // Exact text
await Expect(element).ToContainTextAsync(...); // Contains substring
await Expect(element).ToHaveCountAsync(n);     // Count of elements
await Expect(element).ToHaveValueAsync(...);   // Form input value
```

### **Page Object Design**
```csharp
// Private locators: Implementation (how to find elements)
private ILocator EmailInput => Page.GetByLabel("Email", ...);

// Public methods: Behavior (what to do with elements)
public async Task LoginAsync(string email, string password)
{
	await EmailInput.FillAsync(email);
	...
}

// Public locators: For assertions (verify after actions)
public ILocator SuccessMessage => Page.Locator("...");
```

---

## Resources & External Documentation

- **NUnit Docs**: https://docs.nunit.org/
- **Playwright.NET API**: https://playwright.dev/dotnet/
- **Locators Guide**: https://playwright.dev/dotnet/docs/locators
- **Assertions**: https://playwright.dev/dotnet/docs/test-assertions

- Passed
- Failed
- Skipped
- Run duration
- Individual assertion/error details

## 10. Running from the Terminal

Build:

```powershell
dotnet build
```

Run all test projects:

```powershell
dotnet test HelpDesk.Tests\HelpDesk.Tests.csproj
```

Run without rebuilding:

```powershell
dotnet test HelpDesk.Tests\HelpDesk.Tests.csproj --no-build
```

NUnit/Test Explorer discovery should report exactly 20 test methods from the five TestPlan fixtures.

## 11. Running Tests Visibly and Slowly

The solution-wide runsettings file is:

```text
watch.runsettings
```

Its purpose is to make Playwright open a visible browser and slow down operations.

```xml
<?xml version="1.0" encoding="utf-8"?>
<RunSettings>
  <Playwright>
	<LaunchOptions>
	  <Headless>false</Headless>
	  <SlowMo>500</SlowMo>
	</LaunchOptions>
  </Playwright>
</RunSettings>
```

Explanation:

- `Headless=false` opens a visible browser window.
- `SlowMo=500` waits 500 milliseconds between Playwright actions.
- It is a local demonstration file and is ignored by Git with `watch.runsettings` in `.gitignore`.

To use it:

1. Start the application with `Ctrl+F5`.
2. Open `Test > Configure Run Settings`.
3. Select `Select Solution Wide runsettings File`.
4. Choose `watch.runsettings` from the solution folder.
5. Open Test Explorer.
6. Run one test, such as `TC05_Submit_WithValidDetails_CreatesNewTicket`.
7. Watch the browser perform its actions slowly.

To return to normal execution:

1. Open `Test > Configure Run Settings` again.
2. Remove or deselect the solution-wide runsettings file.
3. Rebuild/rerun the tests as normal.

A normal run is headless and fast.

## 12. TRX Test Results

TRX is a Visual Studio/NUnit test-result format.

The results folder is:

```text
C:\Users\lari\source\repos\HelpDesk\HelpDesk.Tests\TestResults
```

Example final files:

- `testplan-results-20-final.trx`
- `testplan-results-repeat-20-final.trx`

Generate a TRX with:

```powershell
dotnet test HelpDesk.Tests\HelpDesk.Tests.csproj --no-build --logger "trx;LogFileName=testplan-results-20-final.trx" --results-directory HelpDesk.Tests\TestResults
```

Generate a repeated run with:

```powershell
dotnet test HelpDesk.Tests\HelpDesk.Tests.csproj --no-build --logger "trx;LogFileName=testplan-results-repeat-20-final.trx" --results-directory HelpDesk.Tests\TestResults
```

A TRX contains:

- Test total
- Passed count
- Failed count
- Skipped count
- Test names
- Duration
- Error messages and stack traces
- Machine/run details

This is useful for documentation and for sending test evidence to a reviewer or AI tool.

## 13. Latest Registration Behavior

Successful employee self-registration now:

1. Creates the user account.
2. Assigns the Employee role.
3. Stores `TempData["Success"]`.
4. Redirects to `/Account/Login`.
5. Does not automatically sign the user in.

The account is then manually logged in from the Login page.

The test suite was updated for this flow:

- TC-01 verifies the redirect to Login.
- TC-01 verifies the success message.
- TC-01 verifies no logout button is present before login.
- TC-01 manually logs in and verifies the profile.

## 14. Example Feature Coverage

### F-01 Authentication

- Employee registration
- Valid login
- Invalid credential handling
- Logout and protected-page behavior

### F-02 Ticket Submission

- Valid ticket submission
- Missing title validation
- Missing category validation
- Ticket privacy between employees

### F-03 Requester Ticket Management

- Editing a new ticket
- Cancelling a new ticket
- Adding comments
- Replying to a Waiting for User ticket

### F-04 Technician Ticket Handling

- Claiming and assigning a ticket
- Marking a ticket Waiting for User
- Resolving a ticket
- Hiding internal notes while showing visible comments

### F-05 Admin User Management

- Creating an employee account
- Deactivating a logged-in user
- Resetting passwords
- Restricting user administration to administrators

## 15. Common Instructor Questions and Answers

### Why Playwright instead of unit testing alone?

Unit tests check individual methods or classes. Playwright tests interact with the real UI, HTTP routes, JavaScript, database, Identity authentication, and browser navigation, so they provide end-to-end verification.

### Why do you use the Page Object Pattern?

It separates selectors and reusable page actions from test scenarios. If a button or form field changes, the locator can be updated in one page class instead of every test.

### What is `[TestFixture]`?

It identifies a NUnit fixture or test class.

### What is `[Test]`?

It marks a method as a test that NUnit should discover and run.

### What is `[Description]`?

It gives a readable test-plan name and scenario description. It is useful in Test Explorer and reports.

### What is `[SetUp]`?

It is code NUnit executes before every test method. In this project it recreates the page-object variables for that test.

### What is `[OneTimeSetUp]`?

It is code NUnit executes once before a fixture/test class. Here it verifies the application is reachable.

### What is `[TearDown]`?

It executes after a test. Here it closes extra browser contexts used to represent multiple users.

### What is `IPage`?

An `IPage` represents one browser tab/page. The test creates another browser context and page when it needs to simulate a second user.

### What is `ILocator`?

An `ILocator` describes how Playwright finds an element. It is created from selectors such as accessible name, text, CSS, or role.

### What is the difference between headless and headed?

- Headless: browser runs in the background, faster and best for normal automation.
- Headed: browser window is visible, useful for demonstrations and debugging.

### Why is `IgnoreHTTPSErrors = true` used?

The local development server uses HTTPS and a development certificate. It prevents Playwright from rejecting the certificate during local testing.

### Why does the app need to run first?

Playwright opens the real HelpDesk application at `https://localhost:7297`. The test setup cannot log in or submit tickets without the web server, database, and application endpoints running.

### Why are unique test values used?

To prevent repeat runs from conflicting with existing accounts or ticket titles. This makes repeated test runs more reliable.

### What happened if a test was flaky?

A test could fail from timing, server availability, stale session state, database state, or incorrect locators. Playwright assertions and page waits are used to wait for UI state instead of arbitrary sleeps.

### What does the repeat run prove?

Repeating the suite verifies stability and helps show that the tests are repeatable, not dependent on a one-time successful state.

### Why only 20 tests?

The leader revision reduced the suite to 20 total cases, with exactly four tests for each of five features. This keeps the test plan focused while covering the main happy paths, validation, privacy, technician workflow, and administrator workflow.

## 16. How to Explain the Architecture in One Paragraph

The testing project uses NUnit to discover and run Playwright browser tests. `BaseTest` verifies the application is running and initializes page-object classes. Each test in the F-01 through F-05 fixtures logs in or creates data, navigates through real application screens, and uses Playwright locators and assertions to verify expected behavior. Shared page-object classes reduce selector duplication, and TRX files record the evidence of each run.

## 17. Quick Pre-Demo Checklist

- Application is running with `Ctrl+F5`.
- `https://localhost:7297` is reachable.
- Visual Studio solution builds successfully.
- Test Explorer discovers exactly 20 tests.
- `watch.runsettings` is selected only when a visible slow browser is needed.
- Normal runsettings are restored after the demo.
- TRX files are available in `HelpDesk.Tests/TestResults` if results are required.
- Database/seeded accounts are available for administrator, technician, and employee tests.
