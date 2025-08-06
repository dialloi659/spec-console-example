using Deploy.Models;

namespace Deploy.Interfaces;

public interface IUserInteractionService
{
    Task<DeployerOptions> GetInteractiveInputAsync(DeployerSettings defaultSettings);
    void DisplaySummary(DeployerOptions options);
    bool ConfirmContinueWithoutList(string listName);
}
