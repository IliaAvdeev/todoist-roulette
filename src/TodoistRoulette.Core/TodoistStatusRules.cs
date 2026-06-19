namespace TodoistRoulette.Core;

public static class TodoistStatusRules
{
    public const string NeedsToken = "Нужен токен";
    public const string Syncing = "Синхронизация";
    public const string NoTasks = "Нет задач";
    public const string CheckToken = "Проверьте токен";
    public const string Unavailable = "Todoist недоступен";
    public const string BadResponse = "Формат Todoist изменился";

    public static string EmptyCacheStatus(bool hasToken, bool hasLoadedSnapshot)
    {
        if (!hasToken)
        {
            return NeedsToken;
        }

        return hasLoadedSnapshot ? NoTasks : Syncing;
    }

    public static bool ShouldRefreshWhenEmptyCache(bool hasToken, bool hasLoadedSnapshot)
    {
        return hasToken && !hasLoadedSnapshot;
    }

    public static string FromRefreshException(Exception exception)
    {
        return exception switch
        {
            TodoistApiException { Kind: TodoistApiFailureKind.Authentication } => CheckToken,
            TodoistApiException { Kind: TodoistApiFailureKind.BadResponse } => BadResponse,
            TodoistApiException { Kind: TodoistApiFailureKind.Unavailable } => Unavailable,
            HttpRequestException => Unavailable,
            TaskCanceledException => Unavailable,
            _ => Unavailable
        };
    }
}
