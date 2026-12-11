namespace Oust.Api.Dtos;

public class ChatRoomDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int MessageCount { get; set; }
    public LastMessageDto LastMessage { get; set; }
}

public class LastMessageDto
{
    public string Body { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
}

public class ChatMessageDto
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public int SenderId { get; set; }
    public string SenderName { get; set; } = string.Empty;
    public string SenderRole { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public bool Mine { get; set; }
}

public class SendMessageRequest
{
    public string Body { get; set; } = string.Empty;
}
