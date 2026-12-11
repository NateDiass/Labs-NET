using System.Collections.Generic;
using System.ServiceModel;

namespace ChatContracts
{
    [ServiceContract]
    public interface IChatService
    {
        [OperationContract]
        bool Connect(string nickname);

        [OperationContract]
        void Disconnect(string nickname);

        [OperationContract]
        List<string> GetOnlineUsers();

        [OperationContract]
        void SendGroupMessage(string sender, string text);

        [OperationContract]
        bool SendPrivateMessage(string sender, string recipient, string text);

        [OperationContract]
        List<ChatMessage> GetMessages(string nickname, long lastMessageId);
    }
}
