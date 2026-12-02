# Running this project in Jenkins (Windows)

This guide explains how to run the test suite on a local Jenkins installation and
publish the results as an Allure report with the `Jenkinsfile` in this repository.

## What the pipeline does

| Stage | What happens |
| :-- | :-- |
| Checkout | Pulls the selected branch from Git. |
| Verify tools | Prints the `dotnet` and `git` versions. |
| Verify Juice Shop | Fails fast if the SUT is not reachable at `BASE_URL`. |
| Clean previous results | Removes old `TestResults` and `allure-results`. |
| Build | Runs `dotnet build -c Release`. |
| Test | Runs `dotnet test -c Release --no-build` with the selected NUnit category. |
| Post (always) | Archives the TRX file and raw Allure JSON, then generates the Allure report. |

Allure is enabled in code by:

- `Allure.NUnit` package reference in `SeniorCQCAssignment.Tests.csproj`
- `[AllureNUnit]` on `TestFixtureBase` (covers API, UI and E2E fixtures) and on the unit test fixtures
- `allureConfig.json`, copied to the test output directory
- Raw results are written to `SeniorCQCAssignment.Tests/bin/Release/net10.0/allure-results`

## Prerequisites

- Jenkins running locally (`http://localhost:8080`)
- .NET 10 SDK on the Jenkins machine
- Git on the Jenkins machine
- Google Chrome (for UI tests)
- OWASP Juice Shop running at `http://localhost:3000`:

```bash
docker run -d --name juice-shop -p 3000:3000 bkimminich/juice-shop:v17.1.1
```

## One-time Jenkins configuration

### 1. Add a JDK tool

The Allure command line needs Java.

1. Go to **Manage Jenkins → Tools**.
2. Find **JDK installations** and click **Add JDK**.
3. Name: `jdk21`
4. Uncheck **Install automatically**.
5. JAVA_HOME: `C:\Program Files\Eclipse Adoptium\jdk-21.0.13.10002-hotspot`
   (use the JDK folder on your machine)
6. Save.

### 2. Add the Allure command line

1. Go to **Manage Jenkins → Tools**.
2. Find **Allure Commandline installations** and click **Add Allure Commandline**.
3. Name: `allure`
4. Check **Install automatically**.
5. Choose an Allure 2.x version from the list, for example `2.32.0`.
6. Save.

> If the Allure section is not visible, install the **Allure** plugin from
> **Manage Jenkins → Plugins → Available plugins** and restart Jenkins.

### 3. Git executable

**Manage Jenkins → Tools → Git installations** should contain an installation
named `Default` with the path `git.exe` (or the full path to `git.exe`).

### 4. Fix Git "dubious ownership" (local repository only)

When Jenkins runs as a Windows service it uses the `LocalSystem` account. If the
repository is checked out by your user, Git may refuse to read it. Run this once
in an **Administrator** PowerShell:

```powershell
git config --system --add safe.directory D:/Git
```

If Jenkins clones the repository from GitHub instead, this step is not needed.

## Create the pipeline job

1. Open Jenkins and click **New Item**.
2. Name: `juice-shop-allure`, type: **Pipeline**, click **OK**.
3. Under **Build Triggers**, optionally enable **Build periodically** (`H 2 * * *`).
4. Under **Pipeline**:
   - Definition: **Pipeline script from SCM**
   - SCM: **Git**
   - Repository URL: `https://github.com/adnanakanda/Take-Home-Assignment-for-CQC.git`
     or `D:\Git` for the local clone
   - Credentials: only needed if the repository is private
   - Branch Specifier: `*/jenkins-practice`
   - Script Path: `Jenkinsfile`
5. Click **Save**.

> Jenkins builds what is committed. Commit and push the `Jenkinsfile` and the
> Allure changes before the first run.

## Run the pipeline

1. Click **Build with Parameters**.
2. Start with:
   - `SUITE` = `all`
   - `BASE_URL` = `http://localhost:3000`
   - `HEADLESS` = `true`
3. Click **Build**.
4. Watch the stages in **Console Output** / **Pipeline Steps**.

Suggested practice order:

1. `api` – fast feedback, no browser
2. `unit` – no SUT required
3. `ui` – Chrome + Juice Shop
4. `all` – full suite

## View the Allure report

After the build, open the build page and click **Allure Report** in the left
menu. It shows:

- Overview and pass/fail statistics
- Suites and test cases with logs
- Failure attachments (screenshots for UI tests, request/response bodies for API tests)
- History and trends across builds

The raw results and the NUnit TRX file are also archived under **Build Artifacts**.

## Troubleshooting

| Symptom | Fix |
| :-- | :-- |
| `'dotnet' is not recognized` | The Jenkins service started before the SDK was installed. Restart the Jenkins service or use the full path to `dotnet.exe`. |
| Git "dubious ownership" | Add the repository to `safe.directory` as shown above. |
| `No Allure installation found` | Add the Allure Commandline tool in **Manage Jenkins → Tools**. |
| Allure fails with a Java error | Add the `jdk21` JDK tool and keep `ALLURE_JDK = 'jdk21'` in the `Jenkinsfile`. |
| Juice Shop check fails | Start the container on port 3000 or update `BASE_URL`. |
| UI tests fail to start Chrome | Keep `HEADLESS=true`; Chrome already runs with `--no-sandbox`. |
| Allure report is empty | Check that tests have `[AllureNUnit]` and that the raw results path in the pipeline matches the output directory. |

## Useful build parameters

| Parameter | Default | Meaning |
| :-- | :-- | :-- |
| `SUITE` | `all` | NUnit category to run: `all`, `api`, `unit` or `ui`. |
| `BASE_URL` | `http://localhost:3000` | Juice Shop URL reachable from Jenkins. |
| `HEADLESS` | `true` | Run Chrome headless. |
