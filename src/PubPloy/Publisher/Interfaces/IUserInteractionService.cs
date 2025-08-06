using Publisher.Models;

namespace Publisher.Interfaces;

public interface IUserInteractionService
{
    Task<PublisherOptions> GetInteractiveInputAsync(PublisherSettings defaultSettings);
    void DisplaySummary(PublisherOptions options);
    bool ConfirmContinueWithoutList(string listName);
}