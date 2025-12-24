namespace PaymentsService.Api.Http;

public static class UserIdHeader
{
    public const string Name = "X-User-Id";

    public static bool TryGetUserId(HttpRequest request, out long userId)
    {
        userId = 0;
        if (!request.Headers.TryGetValue(Name, out var values))
            return false;
        return long.TryParse(values.ToString(), out userId) && userId > 0;
    }
}
