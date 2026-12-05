using AiAssistant.Api.DTOs;

namespace AiAssistant.Api.Services;

// Rules for checking a chat request and for setting the AI's role (system prompt).
// Pure functions (no network calls), so they are easy to unit test.
public static class ChatRules
{
    public const int MaxMessages = 20;          // keep only the last 20 messages to save tokens
    public const int MaxMessageLength = 1000;   // each user message is at most 1000 characters
    public const int MaxReplyLength = 8000;     // earlier AI replies sent back as history can be longer

    public static readonly string[] Modes = ["care", "fengshui"];

    // Returns an error message for the app to show, or null if the request is valid
    public static string? Validate(ChatRequest? req)
    {
        if (req is null) return "Request is empty.";
        if (!Modes.Contains(req.Mode)) return "Mode must be 'care' or 'fengshui'.";
        if (req.Messages is null || req.Messages.Count == 0) return "Send at least one message.";

        foreach (var m in req.Messages)
        {
            if (m.Role is not ("user" or "assistant")) return "Message role must be 'user' or 'assistant'.";
            if (string.IsNullOrWhiteSpace(m.Content)) return "Messages can't be empty.";
            if (m.Role == "user" && m.Content.Length > MaxMessageLength) return $"Each message can be at most {MaxMessageLength} characters.";
            if (m.Role == "assistant" && m.Content.Length > MaxReplyLength) return $"An earlier reply is longer than {MaxReplyLength} characters.";
        }

        if (req.Messages[^1].Role != "user") return "The last message must come from the user.";
        return null;
    }

    // Keep at most MaxMessages recent messages and make sure the first one is from "user" (the AI API requires it)
    public static List<ChatMessageDto> Trim(IReadOnlyList<ChatMessageDto> messages)
    {
        var tail = messages.Count > MaxMessages ? messages.Skip(messages.Count - MaxMessages).ToList() : messages.ToList();
        while (tail.Count > 0 && tail[0].Role != "user") tail.RemoveAt(0);
        return tail;
    }

    // Merge consecutive messages with the same role (the AI API requires user/assistant to alternate)
    public static List<ChatMessageDto> MergeSameRole(IEnumerable<ChatMessageDto> messages)
    {
        var result = new List<ChatMessageDto>();
        foreach (var m in messages)
        {
            if (result.Count > 0 && result[^1].Role == m.Role)
                result[^1] = result[^1] with { Content = result[^1].Content + "\n\n" + m.Content.Trim() };
            else
                result.Add(m with { Content = m.Content.Trim() });
        }
        return result;
    }

    public static string SystemPrompt(string mode, string? userName)
    {
        var who = string.IsNullOrWhiteSpace(userName) ? "the user" : userName.Trim();
        var common =
            "You are TreeO AI, the assistant inside the TreeO smart plant care app (a small desk garden with a soil " +
            "moisture sensor and an automatic water pump). Keep answers short and practical, in plain text without " +
            "markdown headings. Answer in the same language the user writes in (English or Vietnamese). " +
            "When the user describes a problem (yellow or brown leaves, drooping, spots, pests), list the 2-3 most " +
            "likely causes, starting with the common ones (over- or under-watering, light, drainage, root rot), and " +
            "give simple steps to check and fix each one, using the soil moisture reading when it helps. " +
            "Say these are likely causes, not a certain diagnosis. Only if the signs sound serious or spreading " +
            "(mould, rotting stems, many pests) suggest also showing the plant to a local nursery or an expert. " +
            "Stay on the topic of plants and plant care. " +
            $"The user's name is {who}.";

        return mode == "fengshui"
            ? common + " Mode: Feng Shui. Suggest which plant suits a space or goal and where to place it, " +
              "and say clearly that feng shui is a cultural tradition, not science."
            : common + " Mode: Care Plan. Build simple weekly care plans (watering checks, light, cleaning, " +
              "what to watch for). For watering, refer to soil moisture percent (the app's sensor target is about 30-70%) " +
              "instead of fixed schedules.";
    }
}
