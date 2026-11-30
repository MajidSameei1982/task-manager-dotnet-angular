using FluentValidation.TestHelper;
using TaskManager.Application.Auth;
using TaskManager.Application.Projects;
using TaskManager.Application.Tasks;
using TaskManager.Application.Validation;
using TaskManager.Domain.Enums;

namespace TaskManager.Tests;

public class ValidatorTests
{
    [Fact]
    public void Register_rejects_a_bad_email_a_weak_password_and_a_blank_name()
    {
        var validator = new RegisterRequestValidator();

        var result = validator.TestValidate(new RegisterRequest("not-an-email", "abcdefg", " "));

        result.ShouldHaveValidationErrorFor(request => request.Email);
        result.ShouldHaveValidationErrorFor(request => request.Password);
        result.ShouldHaveValidationErrorFor(request => request.DisplayName);
    }

    [Fact]
    public void Register_rejects_a_password_without_a_number()
    {
        var validator = new RegisterRequestValidator();

        var result = validator.TestValidate(new RegisterRequest("ada@example.com", "longpassword", "Ada"));

        result.ShouldHaveValidationErrorFor(request => request.Password);
    }

    [Fact]
    public void Project_and_task_requests_reject_empty_required_fields()
    {
        var projects = new ProjectRequestValidator();
        var tasks = new TaskRequestValidator();

        var project = projects.TestValidate(new ProjectRequest(" ", new string('a', 2001)));
        var task = tasks.TestValidate(new TaskRequest(Guid.Empty, "", null, TaskItemStatus.Todo, TaskPriority.Low, null));

        project.ShouldHaveValidationErrorFor(request => request.Name);
        project.ShouldHaveValidationErrorFor(request => request.Description);
        task.ShouldHaveValidationErrorFor(request => request.ProjectId);
        task.ShouldHaveValidationErrorFor(request => request.Title);
    }
}
