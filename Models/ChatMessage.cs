using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BedrockMvcApp.Models
{
    public class ChatMessage
    {
        public string UserMessage { get; set; }
        public string BotResponse { get; set; }
    }
}