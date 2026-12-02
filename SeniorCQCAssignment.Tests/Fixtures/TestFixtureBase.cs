using Allure.NUnit;
using NUnit.Framework.Interfaces;
using OpenQA.Selenium;
using SeniorCQCAssignment.Automation.Models.Api.Requests;
using SeniorCQCAssignment.Automation.Models.Api.Responses;
using SeniorCQCAssignment.Automation.Models.Domain;
using SeniorCQCAssignment.Framework.Configuration;
using SeniorCQCAssignment.Framework.HTTP;
using SeniorCQCAssignment.Framework.Logging;

namespace SeniorCQCAssignment.Tests.Fixtures;

[AllureNUnit]
public abstract class TestFixtureBase
{
    protected TestConfiguration Configuration { get; private set; } = null!;

    protected ILogger Logger { get; private set; } = null!;

    protected ApiTestContext Api { get; private set; } = null!;

    [SetUp]
    public void SetUpTestContext()
    {
        Logger = LoggerFactory.Create();

        Configuration = ConfigurationProvider.Load();

        Api = new ApiTestContext(Configuration, Logger);
    }

    [TearDown]
    public void TearDownTestContext()
    {
        try
        {
            if (TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed)
            {
                AttachApiFailureDetails();
            }
        }
        finally
        {
            Api.Dispose();
        }
    }

    protected async Task<ApiResponse<RegisterUserResponse>> RegisterUserAsync(
        User user,
        CancellationToken cancellationToken = default)
    {
        var response = await Api.UserSteps.RegisterUserAsync(user, cancellationToken);

        LogCreatedUser(response, user.Email);

        return response;
    }

    protected async Task<ApiResponse<RegisterUserResponse>> RegisterUserAsync(
        RegisterUserRequest request,
        CancellationToken cancellationToken = default)
    {
        Logger.Information($"Registering a hand built request for '{request.Email}' over the API.");

        var response = await Api.UsersClient.RegisterAsync(request, cancellationToken);

        Logger.Information($"The API answered registration for '{request.Email}' with HTTP {(int)response.StatusCode}.");

        LogCreatedUser(response, request.Email);

        return response;
    }

    protected async Task<string> LoginUserAsync(
        User user,
        CancellationToken cancellationToken = default)
        => await Api.UserSteps.LoginUserAsync(user, cancellationToken);

    private void LogCreatedUser(ApiResponse<RegisterUserResponse> response, string email)
    {
        if (response.Data?.Data is { } createdUser)
        {
            Logger.Information($"Created test user '{email}' (id {createdUser.Id}).");
        }
    }

    private void AttachApiFailureDetails()
    {
        var lastResponse = Api.LastResponse;

        if (lastResponse is null)
        {
            return;
        }

        if (!string.IsNullOrEmpty(lastResponse.RequestBody))
        {
            TestContext.AddTestAttachment(lastResponse.RequestBody, "api-request-body.txt");
        }

        TestContext.AddTestAttachment(lastResponse.ResponseBody, $"api-response-{(int)lastResponse.StatusCode}.txt");
    }

    protected static void AttachScreenshot(IWebDriver driver)
    {
        if (driver is not ITakesScreenshot screenshotTaker)
        {
            return;
        }

        var image = screenshotTaker.GetScreenshot();
        var path = Path.Combine(Path.GetTempPath(), $"failure-{Guid.NewGuid():N}.png");
        image.SaveAsFile(path);

        TestContext.AddTestAttachment(path, "screenshot.png");
    }
}
