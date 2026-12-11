using System;
using System.Runtime.Serialization;

namespace ChatContracts
{
    [DataContract]
    public class ChatMessage
    {
        [DataMember]
        public long Id { get; set; }

        [DataMember]
        public string Sender { get; set; } = "";

        [DataMember]
        public string? Recipient { get; set; }

        [DataMember]
        public string Text { get; set; } = "";

        [DataMember]
        public DateTime Timestamp { get; set; }

        [DataMember]
        public bool IsPrivate { get; set; }

        [DataMember]
        public bool IsSystem { get; set; }
    }
}
