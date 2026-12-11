using Oust.Api.DataStructures;
using Oust.Api.Dtos;

namespace Oust.Api.Services;

/// <summary>
/// كاش ذاكرة لآخر 50 رسالة في كل روم شات، مبني على SinglyLinkedList.
/// الـChatController بيقرأ من الكاش الأول، ولو الروم مش موجود بيروح للداتابيز ويعمّر الكاش.
/// ليه Linked List؟ الإضافة في الآخر O(1) مع مؤشر tail، والحذف من الأول O(1) عشان نحافظ على 50.
///
/// التعقيد: Add O(1) · GetRecent O(50) = O(1) · Warm O(k) · المساحة O(rooms × 50)
/// </summary>
public class ChatHistoryCache
{
    public const int CapacityPerRoom = 50;

    private readonly Dictionary<int, SinglyLinkedList<ChatMessageDto>> _rooms = new();
    private readonly object _gate = new();

    public int RoomCount
    {
        get { lock (_gate) return _rooms.Count; }
    }

    /// <summary>إضافة رسالة جديدة للكاش — O(1) مع تقليم أقدم رسالة لو عدّينا 50.</summary>
    public void Add(ChatMessageDto message)
    {
        lock (_gate)
        {
            if (!_rooms.TryGetValue(message.RoomId, out var list))
            {
                list = new SinglyLinkedList<ChatMessageDto>();
                _rooms[message.RoomId] = list;
            }

            list.AddLast(message);

            while (list.Count > CapacityPerRoom)
            {
                list.RemoveFirst(out _);
            }
        }
    }

    /// <summary>آخر الرسائل بالترتيب الزمني — O(50).</summary>
    public IReadOnlyList<ChatMessageDto> GetRecent(int roomId)
    {
        lock (_gate)
        {
            return _rooms.TryGetValue(roomId, out var list)
                ? list.ToArray()
                : Array.Empty<ChatMessageDto>();
        }
    }

    public bool TryGetRecent(int roomId, out IReadOnlyList<ChatMessageDto> messages)
    {
        lock (_gate)
        {
            if (_rooms.TryGetValue(roomId, out var list) && list.Count > 0)
            {
                messages = list.ToArray();
                return true;
            }
        }
        messages = Array.Empty<ChatMessageDto>();
        return false;
    }

    /// <summary>تعمير الكاش من الداتابيز — O(k) حيث k = عدد الرسائل الممرّرة (بنسيب آخر 50).</summary>
    public void Warm(int roomId, IEnumerable<ChatMessageDto> messages)
    {
        lock (_gate)
        {
            var list = new SinglyLinkedList<ChatMessageDto>();
            foreach (var message in messages) list.AddLast(message);
            while (list.Count > CapacityPerRoom) list.RemoveFirst(out _);
            _rooms[roomId] = list;
        }
    }

    public void Invalidate(int roomId)
    {
        lock (_gate) _rooms.Remove(roomId);
    }
}
