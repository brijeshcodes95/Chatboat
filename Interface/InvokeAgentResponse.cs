using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TheAutoBots.Models;

namespace TheAutoBots.Interface
{
    public interface InvokeAgentResponse
    {
        public IAsyncEnumerable<PayloadPart> Completion { get; set; }
    }
}