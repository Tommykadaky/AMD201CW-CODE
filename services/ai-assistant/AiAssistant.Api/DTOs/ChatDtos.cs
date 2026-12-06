using System.ComponentModel.DataAnnotations;

namespace AiAssistant.Api.DTOs;

// One message in the conversation. Role is only "user" or "assistant".
public record ChatMessageDto([Required] string Role, [Required] string Content);

// Data sent by the app.
//   Mode      "care" (care plan) or "fengshui" (feng shui)
//   Messages  chat history, the last message must be from "user" (the app sends the whole history because the service stores nothing)
public record ChatRequest([Required] string Mode, [Required] List<ChatMessageDto> Messages);

public record ChatResponse(string Reply);

// App doc loi tu truong "message" (giong Identity va Forum)
public record ErrorResponse(string Message);
